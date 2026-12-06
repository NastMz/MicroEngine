// The content-addressed demo pipeline: keys, publishing to a store, verified fetching (scripts/demos.mjs).
import { test } from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import http from 'node:http';
import { execFileSync } from 'node:child_process';
import {
  registry, demoKey, publish, plan, fetchDemos, openStore, noticeFiles, playDir, cacheDir, createRelease, verifyRelease,
  versionTag, nextVersion, candidatePackages, releaseRecord, prune, nativeKey, nativeTargets, sha256File,
} from '../scripts/demos.mjs';

const git = (root, ...args) => execFileSync('git', args, { cwd: root, encoding: 'utf8' });
const write = (root, file, text) => {
  fs.mkdirSync(path.dirname(path.join(root, file)), { recursive: true });
  fs.writeFileSync(path.join(root, file), text);
};

// A repository with the same layout as MicroEngine and two games (games/<Id>/<Id>.csproj): the games reference a
// desktop project, which references the engine; the tool that builds web packages (src/MicroEngine.Cli) references the
// engine and holds the browser and phone hosts; a 3D project no game references; build settings, a targets file
// imported from outside every project, and the native packaging and phone platform folders.
function fixtureRepo() {
  const root = fs.mkdtempSync(path.join(os.tmpdir(), 'demo-repo-'));
  write(root, 'web/toolchain.env', 'DOTNET_SDK_VERSION=10.0.403   # pinned\nEMSCRIPTEN_VERSION=3.1.56\n');
  write(root, 'web/build.sh', 'build');
  write(root, 'web/serve.mjs', 'serve');
  write(root, 'Directory.Build.props', '<Project />');
  write(root, 'src/Directory.Build.props', '<Project><Import Project="../Directory.Build.props" /></Project>');
  write(root, 'src/Engine/Engine.csproj', '<Project />');
  write(root, 'src/Engine/Engine.cs', 'class Engine {}');
  write(root, 'src/Desktop/Desktop.csproj', '<Project><ItemGroup><ProjectReference Include="../Engine/Engine.csproj" /></ItemGroup></Project>');
  write(root, 'src/Desktop/Window.cs', 'class Window {}');
  write(root, 'src/Graphics3D/Graphics3D.csproj', '<Project><ItemGroup><ProjectReference Include="../Engine/Engine.csproj" /></ItemGroup></Project>');
  write(root, 'src/Graphics3D/Mesh.cs', 'class Mesh {}');
  write(root, 'src/MicroEngine.Cli/MicroEngine.Cli.csproj', '<Project><ItemGroup><ProjectReference Include="../Engine/Engine.csproj" /><Content Include="../../LICENSE" /></ItemGroup></Project>');
  write(root, 'src/MicroEngine.Cli/Packaging.cs', 'class Packaging {}');
  write(root, 'src/MicroEngine.Cli/Hosts/web/Host.csproj', '<Project><ItemGroup><ProjectReference Include="$(GameProject)" /></ItemGroup></Project>');
  write(root, 'src/MicroEngine.Cli/Hosts/web/main.js', 'page');
  write(root, 'src/MicroEngine.Cli/Hosts/android/GameActivity.cs', 'android');
  write(root, 'src/MicroEngine.Cli/Hosts/ios/AppDelegate.cs', 'ios');
  write(root, 'build/Shared.targets', '<Project />');
  write(root, 'games/Directory.Build.targets', '<Project><Import Project="../build/Shared.targets" /></Project>');
  write(root, 'packaging/package.mjs', 'native packages');
  write(root, 'platforms/android/run.mjs', 'emulator');
  write(root, 'tests/Engine.Tests/EngineTests.cs', 'tests');
  write(root, 'LICENSE', 'MIT');
  write(root, 'games/LICENSE', 'all rights reserved');
  write(root, 'THIRD-PARTY-NOTICES.md', '# notices');
  for (const id of ['Alpha', 'Beta']) {
    write(root, `games/${id}/${id}.csproj`, `<Project><PropertyGroup><ApplicationTitle>${id}</ApplicationTitle></PropertyGroup><ItemGroup><ProjectReference Include="../../src/Desktop/Desktop.csproj" /></ItemGroup></Project>`);
    write(root, `games/${id}/Game.cs`, `class ${id} {}`);
    write(root, `games/${id}/README.md`, `# ${id}`);
    write(root, `games/${id}/screenshots/01.png`, 'png');
    write(root, `games/${id}/scripts/run.script`, 'wait 1');
  }
  git(root, 'init', '-q');
  git(root, 'add', '-A');
  return root;
}

const change = (root, file, text) => { write(root, file, text); git(root, 'add', '-A'); };

// Release packages for the fixture's games, shaped like web/build.sh output.
function builtPackages(root, ids = ['Alpha', 'Beta']) {
  const from = path.join(root, 'dist', 'web');
  for (const id of ids) {
    const files = {
      'index.html': '<!doctype html>', 'main.js': '', 'host.css': '', 'game.json': JSON.stringify({ id, title: id, dev: false }),
      '_framework/dotnet.js': '', '_framework/game.abcdefghij.wasm': `wasm ${id}`, '_framework/game.abcdefghij.wasm.br': 'br',
      ...Object.fromEntries(noticeFiles.map(file => [file, 'notice'])),
    };
    for (const [file, text] of Object.entries(files)) write(from, `${id}/${file}`, text);
  }
  return from;
}

// fetchDemos writes the site's real public/play folder: keep and restore what was there.
function keepPlayDir(t) {
  const backup = fs.existsSync(playDir) ? fs.mkdtempSync(path.join(os.tmpdir(), 'play-backup-')) : null;
  if (backup) fs.cpSync(playDir, backup, { recursive: true });
  t.after(() => {
    fs.rmSync(playDir, { recursive: true, force: true });
    if (backup) fs.cpSync(backup, playDir, { recursive: true });
  });
}

test('registry: games come from their projects, with their folder', () => {
  const root = fixtureRepo();
  assert.deepEqual(registry(root).map(g => [g.id, g.title, g.dir]), [['Alpha', 'Alpha', 'games/Alpha'], ['Beta', 'Beta', 'games/Beta']]);
  assert.deepEqual(registry().map(g => g.id), ['MeadowRun', 'CourtyardKey', 'TrailDuel', 'NeonRift']);
});

test('keys: stable, per game, and only changed by what a web package is built from', () => {
  const root = fixtureRepo();
  const key = id => demoKey(id, { root }).key;
  const [alpha, beta] = [key('Alpha'), key('Beta')];
  assert.match(alpha, /^[0-9a-f]{16}$/);
  assert.notEqual(alpha, beta);
  assert.equal(key('Alpha'), alpha, 'same inputs, same key');

  change(root, 'games/Alpha/README.md', '# Alpha, new docs');
  change(root, 'games/Alpha/screenshots/01.png', 'new png');
  change(root, 'games/Alpha/scripts/run.script', 'wait 2');
  change(root, 'docs/guide.md', '# docs');
  change(root, 'site/src/page.astro', 'landing');
  assert.equal(key('Alpha'), alpha, 'docs, screenshots, input scripts and the site are not inputs');

  change(root, 'games/Beta/Game.cs', 'class Beta { int x; }');
  assert.equal(key('Alpha'), alpha, 'another game does not change this key');
  assert.notEqual(key('Beta'), beta);

  change(root, 'games/Alpha/Alpha.csproj', fs.readFileSync(path.join(root, 'games/Alpha/Alpha.csproj'), 'utf8').replace('<ApplicationTitle>Alpha</ApplicationTitle>', '<ApplicationTitle>Alpha</ApplicationTitle><Version>2.0.0</Version>'));
  assert.notEqual(key('Alpha'), alpha, "the game's project (its identity) is an input");
  const afterEntry = key('Alpha');
  change(root, 'src/Engine/Engine.cs', 'class Engine { int y; }');
  assert.notEqual(key('Alpha'), afterEntry, 'the engine is an input of every game');
  const afterEngine = key('Alpha');
  change(root, 'THIRD-PARTY-NOTICES.md', '# notices, updated');
  assert.notEqual(key('Alpha'), afterEngine, 'the notices ship in every package');
});

test('keys: a game depends on its project graph, the tool that packages it and the build settings, nothing else', () => {
  const root = fixtureRepo();
  const keys = () => ({ Alpha: demoKey('Alpha', { root }).key, Beta: demoKey('Beta', { root }).key });
  let before = keys();
  for (const [file, text] of [['src/Graphics3D/Mesh.cs', 'class Mesh { int v; }'], ['src/MicroEngine.Cli/Hosts/android/GameActivity.cs', 'android 2'],
    ['src/MicroEngine.Cli/Hosts/ios/AppDelegate.cs', 'ios 2'], ['packaging/package.mjs', 'native packages 2'], ['platforms/android/run.mjs', 'emulator 2'],
    ['tests/Engine.Tests/EngineTests.cs', 'tests 2'], ['web/serve.mjs', 'serve 2'], ['newfolder/tool.mjs', 'unrelated']]) {
    change(root, file, text);
    assert.deepEqual(keys(), before, `${file} never reaches a web package`);
  }
  // Every file of a project in a game's graph, of the packaging tool and of the build settings, and every pinned tool.
  for (const [file, text] of [['src/Desktop/Window.cs', 'class Window { int w; }'], ['src/Engine/Engine.csproj', '<Project><PropertyGroup /></Project>'],
    ['src/MicroEngine.Cli/Packaging.cs', 'class Packaging { int p; }'], ['src/MicroEngine.Cli/Hosts/web/main.js', 'page 2'],
    ['Directory.Build.props', '<Project><PropertyGroup /></Project>'], ['src/Directory.Build.props', '<Project><Import Project="../Directory.Build.props" /><PropertyGroup /></Project>'],
    ['games/Directory.Build.targets', '<Project><Import Project="../build/Shared.targets" /><PropertyGroup /></Project>'], ['build/Shared.targets', '<Project><PropertyGroup /></Project>'],
    ['web/toolchain.env', 'DOTNET_SDK_VERSION=10.0.404\nEMSCRIPTEN_VERSION=3.1.56\n'], ['web/build.sh', 'build 2'], ['LICENSE', 'MIT 2'], ['games/LICENSE', 'reserved 2']]) {
    change(root, file, text);
    const after = keys();
    assert.notEqual(after.Alpha, before.Alpha, `${file} changes Alpha's package`);
    assert.notEqual(after.Beta, before.Beta, `${file} changes Beta's package`);
    before = after;
  }
  // A project only one game references changes only that game's key, until the other references it too.
  change(root, 'src/AlphaOnly/AlphaOnly.csproj', '<Project />');
  change(root, 'src/AlphaOnly/Boss.cs', 'class Boss {}');
  change(root, 'games/Alpha/Alpha.csproj', fs.readFileSync(path.join(root, 'games/Alpha/Alpha.csproj'), 'utf8').replace('</ItemGroup>', '<ProjectReference Include="../../src/AlphaOnly/AlphaOnly.csproj" /></ItemGroup>'));
  before = keys();
  change(root, 'src/AlphaOnly/Boss.cs', 'class Boss { int hp; }');
  assert.notEqual(keys().Alpha, before.Alpha);
  assert.equal(keys().Beta, before.Beta, 'a project Beta does not reference');
  assert.ok(demoKey('Alpha', { root }).inputs.includes('src/AlphaOnly/Boss.cs'));
  assert.ok(!demoKey('Beta', { root }).inputs.some(file => file.startsWith('src/AlphaOnly/') || file.startsWith('games/Alpha/')));
});

test('keys: line endings in the working copy do not matter', () => {
  const root = fixtureRepo();
  const before = demoKey('Alpha', { root }).key;
  write(root, 'src/Engine/Engine.cs', 'class Engine {}\r\n');
  write(root, 'src/Desktop/Desktop.csproj', '<Project>\r\n<ItemGroup><ProjectReference Include="..\\Engine\\Engine.csproj" /></ItemGroup></Project>');
  assert.equal(demoKey('Alpha', { root }).key, before, 'only staged blobs count, the project graph included');
});

test('keys: the real demos depend on the engine, the browser host and what the demos share to build, never on the 3D or Box2D projects or the phone hosts', () => {
  for (const id of ['MeadowRun', 'NeonRift']) {
    const { inputs } = demoKey(id);
    for (const file of ['src/MicroEngine.Desktop/MicroEngine.Desktop.csproj', 'src/MicroEngine.Kernel/MicroEngine.Kernel.csproj',
      'natives/sdl/native.json', 'natives/sdl/bindings/MicroEngine.Native.SDL3.csproj', 'src/MicroEngine.Cli/Hosts/web/Host.csproj', 'src/MicroEngine/build/MicroEngine.targets',
      'Directory.Build.props', 'src/Directory.Build.props', 'games/Directory.Build.targets', 'web/toolchain.env', 'global.json', `games/${id}/${id}.csproj`])
      assert.ok(inputs.includes(file), `${id}: ${file}`);
    assert.ok(!inputs.some(file => /^src\/MicroEngine\.(Graphics3D|Physics\.Box2D)\//.test(file) || /^src\/MicroEngine\.Cli\/Hosts\/(android|ios|mobile)\//.test(file)
      || /^(packaging|platforms|tests|samples|sdk|templates|site|docs)\//.test(file)), `${id}: nothing outside its web build`);
    assert.ok(!inputs.some(file => file.startsWith('games/') && !file.startsWith(`games/${id}/`) && !/^games\/(LICENSE|Directory\.Build\.targets)$/.test(file)), `${id}: no other game`);
  }
});

test('publish and fetch: built once, reused, and installed only after verification', async t => {
  keepPlayDir(t);
  const root = fixtureRepo();
  const from = builtPackages(root);
  const store = openStore({ DEMOS_STORE: `dir:${fs.mkdtempSync(path.join(os.tmpdir(), 'store-'))}` });

  assert.deepEqual((await plan(store, { root })).map(g => g.stored), [false, false]);
  const first = await publish(['Alpha', 'Beta'], store, { from, root });
  assert.deepEqual(first.map(r => r.stored), [true, true]);
  assert.deepEqual((await publish(['Alpha'], store, { from, root })).map(r => r.stored), [false], 'an existing artifact is never replaced');
  assert.deepEqual((await plan(store, { root })).map(g => g.stored), [true, true]);

  const record = await fetchDemos({}, { store, root });
  assert.equal(record.games.Alpha.key, demoKey('Alpha', { root }).key);
  assert.equal(fs.readFileSync(path.join(playDir, 'Alpha', '_framework', 'game.abcdefghij.wasm'), 'utf8'), 'wasm Alpha');
  assert.ok(!fs.existsSync(path.join(playDir, 'Alpha', '_framework', 'game.abcdefghij.wasm.br')), 'no .br/.gz copies');

  // A docs-only change keeps every key: the stored artifacts are reused, nothing to build.
  change(root, 'games/Beta/README.md', '# Beta docs');
  assert.deepEqual((await plan(store, { root })).filter(g => !g.stored), []);
  // An input change needs a new artifact: the site build refuses to go on without it.
  change(root, 'games/Beta/Game.cs', 'class Beta { int z; }');
  assert.deepEqual((await plan(store, { root })).filter(g => !g.stored).map(g => g.id), ['Beta']);
  await assert.rejects(fetchDemos({}, { store, root }), /no web package of Beta for key [0-9a-f]{16}/);
});

test('fetch: a tampered archive or file is refused', async t => {
  keepPlayDir(t);
  const root = fixtureRepo();
  const from = builtPackages(root);
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'store-'));
  const store = openStore({ DEMOS_STORE: `dir:${dir}` });
  await publish(['Alpha', 'Beta'], store, { from, root });
  const { key } = demoKey('Alpha', { root });
  const manifestFile = path.join(dir, `Alpha-${key}.json`);
  const manifest = JSON.parse(fs.readFileSync(manifestFile, 'utf8'));
  const archiveFile = path.join(dir, manifest.archive);
  const original = fs.readFileSync(archiveFile);
  // Archives verified earlier are reused from the local cache by SHA-256; start without it.
  fs.rmSync(path.join(cacheDir, `${manifest.sha256}.tar.gz`), { force: true });

  fs.writeFileSync(archiveFile, Buffer.concat([original, Buffer.from('x')]));
  await assert.rejects(fetchDemos({}, { store, root }), /Alpha-[0-9a-f]+.tar.gz: SHA-256 is .*its manifest says/);

  fs.writeFileSync(archiveFile, original);
  fs.writeFileSync(manifestFile, JSON.stringify({ ...manifest, files: { ...manifest.files, 'main.js': '0'.repeat(64) } }));
  await assert.rejects(fetchDemos({}, { store, root }), /Alpha: main.js does not match its manifest's SHA-256/);
});

test('fetch: development packages are refused, production refuses a build without demos', async () => {
  const root = fixtureRepo();
  const from = builtPackages(root);
  write(from, 'Alpha/game.json', JSON.stringify({ id: 'Alpha', title: 'Alpha', dev: true }));
  const store = openStore({ DEMOS_STORE: `dir:${fs.mkdtempSync(path.join(os.tmpdir(), 'store-'))}` });
  await assert.rejects(publish(['Alpha'], store, { from, root }), /development package/);
  await assert.rejects(fetchDemos({ SITE_DEMOS: 'none', VERCEL_ENV: 'production' }), /not allowed for a production/);
});

// A stand-in for the GitHub API of a private repository: every call needs the token, the release is created on
// first upload, and asset downloads redirect to "storage" on another origin, which must never receive the token.
// `limit` stands for GitHub's cap on assets per release; `seed` lists assets already there ({ name, created_at }).
async function fakeGitHub(token, { limit = Infinity, seed = [] } = {}) {
  const seen = { storageAuth: [], created: 0, deleted: [] };
  let nextId = 100;
  const assets = new Map(seed.map(a => [a.name, { id: nextId++, data: Buffer.from(''), ...a }]));
  let release = seed.length ? { id: 7, tag_name: 'demo-artifacts' } : null;
  const storage = http.createServer((req, res) => {
    seen.storageAuth.push(req.headers.authorization ?? null);
    const asset = assets.get(decodeURIComponent(new URL(req.url, 'http://x').pathname.slice(1)));
    res.writeHead(asset ? 200 : 404);
    res.end(asset?.data);
  });
  await new Promise(resolve => storage.listen(0, '127.0.0.1', resolve));
  const api = http.createServer(async (req, res) => {
    const base = `http://127.0.0.1:${api.address().port}`;
    const body = await new Promise(resolve => { const chunks = []; req.on('data', c => chunks.push(c)); req.on('end', () => resolve(Buffer.concat(chunks))); });
    const json = (status, value) => { res.writeHead(status, { 'Content-Type': 'application/json' }); res.end(JSON.stringify(value)); };
    if (req.headers.authorization !== `Bearer ${token}`) return json(404, { message: 'Not Found' });
    const url = new URL(req.url, base);
    if (req.method === 'GET' && url.pathname === '/repos/owner/repo/releases/tags/demo-artifacts') return release ? json(200, release) : json(404, {});
    if (req.method === 'POST' && url.pathname === '/repos/owner/repo/releases') { seen.created++; release = { id: 7, ...JSON.parse(body) }; return json(201, release); }
    if (req.method === 'GET' && url.pathname === '/repos/owner/repo/releases/7/assets') {
      const page = Number(url.searchParams.get('page'));
      return json(200, page === 1 ? [...assets.values()].map(a => ({ id: a.id, name: a.name, created_at: a.created_at, url: `${base}/assets/${a.name}` })) : []);
    }
    if (req.method === 'POST' && url.pathname === '/repos/owner/repo/releases/7/assets') {
      const name = url.searchParams.get('name');
      if (assets.has(name)) return json(422, { errors: [{ code: 'already_exists' }] });
      if (assets.size >= limit) return json(422, { message: 'Validation Failed', errors: [{ resource: 'ReleaseAsset', code: 'custom', message: 'too many assets' }] });
      const asset = { id: nextId++, name, data: body, created_at: new Date().toISOString() };
      assets.set(name, asset);
      return json(201, { id: asset.id, name, created_at: asset.created_at, url: `${base}/assets/${name}` });
    }
    const removed = /^\/repos\/owner\/repo\/releases\/assets\/(\d+)$/.exec(url.pathname);
    if (req.method === 'DELETE' && removed) {
      const asset = [...assets.values()].find(a => a.id === Number(removed[1]));
      if (!asset) return json(404, {});
      assets.delete(asset.name);
      seen.deleted.push(asset.name);
      res.writeHead(204);
      return res.end();
    }
    if (req.method === 'GET' && url.pathname.startsWith('/assets/') && req.headers.accept === 'application/octet-stream') {
      res.writeHead(302, { Location: `http://127.0.0.1:${storage.address().port}/${url.pathname.slice(8)}?sig=abc` });
      return res.end();
    }
    json(404, {});
  });
  await new Promise(resolve => api.listen(0, '127.0.0.1', resolve));
  return { seen, assets, apiBase: `http://127.0.0.1:${api.address().port}`, close: () => { api.close(); storage.close(); } };
}

test('GitHub store: artifacts go to the demo-artifacts prerelease; the token never leaves the API', async t => {
  keepPlayDir(t);
  const root = fixtureRepo();
  const from = builtPackages(root);
  const token = 'test-token-value';
  const github = await fakeGitHub(token);
  t.after(() => github.close());
  const env = { DEMOS_STORE: 'github', DEMOS_REPOSITORY: 'owner/repo', GITHUB_TOKEN: token, GITHUB_API_URL: github.apiBase };

  assert.throws(() => openStore({ ...env, GITHUB_TOKEN: undefined }), /needs GITHUB_TOKEN/);
  await assert.rejects(plan(openStore({ ...env, GITHUB_TOKEN: 'wrong' }), { root }).then(() => publish(['Alpha'], openStore({ ...env, GITHUB_TOKEN: 'wrong' }), { from, root })),
    error => /HTTP 404/.test(error.message) && !error.message.includes('wrong'));

  await publish(['Alpha', 'Beta'], openStore(env), { from, root });
  assert.equal(github.seen.created, 1, 'the release is created once');
  assert.deepEqual((await plan(openStore(env), { root })).map(g => g.stored), [true, true]);
  const record = await fetchDemos({}, { store: openStore(env), root });
  assert.equal(record.games.Beta.key, demoKey('Beta', { root }).key);
  assert.ok(github.seen.storageAuth.length > 0 && github.seen.storageAuth.every(a => a === null), 'the storage host received no Authorization header');
});

test('GitHub store: an upload refused because the release is full fails, it is never reported as stored', async t => {
  const root = fixtureRepo();
  const from = builtPackages(root);
  const token = 'test-token-value';
  const github = await fakeGitHub(token, { limit: 2 });
  t.after(() => github.close());
  const env = { DEMOS_STORE: 'github', DEMOS_REPOSITORY: 'owner/repo', GITHUB_TOKEN: token, GITHUB_API_URL: github.apiBase };
  await publish(['Alpha'], openStore(env), { from, root });
  await assert.rejects(publish(['Beta'], openStore(env), { from, root }),
    error => /Beta-[0-9a-f]{16}\.tar\.gz/.test(error.message) && /HTTP 422/.test(error.message) && /1000 assets/.test(error.message) && /prune/.test(error.message));
  assert.deepEqual((await plan(openStore(env), { root })).map(g => g.stored), [true, false]);
});

// Native package names of a fixture game for every target, at the current keys.
const nativeNames = (root, id) => nativeTargets.map(t => `${id}-${t.id}-${nativeKey(id, t.id, { root }).key}`);

test('store: a newly stored package replaces the earlier versions of its game, never another game\'s', async () => {
  const root = fixtureRepo();
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'store-'));
  const store = openStore({ DEMOS_STORE: `dir:${dir}` });
  const from = builtPackages(root);
  await publish(['Alpha', 'Beta'], store, { from, root });
  const before = { Alpha: demoKey('Alpha', { root }).key, Beta: demoKey('Beta', { root }).key };
  fs.writeFileSync(path.join(dir, 'Alpha-linux-x64-1111111111111111.zip'), 'x'); // a native package: another series

  change(root, 'games/Alpha/Game.cs', 'class Alpha { int changed; }');
  const [result] = await publish(['Alpha'], store, { from, root });
  assert.equal(result.stored, true);
  assert.deepEqual(result.superseded.sort(), [`Alpha-${before.Alpha}.json`, `Alpha-${before.Alpha}.tar.gz`]);
  assert.deepEqual(fs.readdirSync(dir).sort(), [`Alpha-${result.key}.json`, `Alpha-${result.key}.tar.gz`,
    'Alpha-linux-x64-1111111111111111.zip', `Beta-${before.Beta}.json`, `Beta-${before.Beta}.tar.gz`].sort());

  // Storing the same content again stores and removes nothing.
  const [again] = await publish(['Alpha'], store, { from, root });
  assert.equal(again.stored, false);
  assert.equal(fs.readdirSync(dir).length, 5);
});

test('prune: keeps only the newest and the current package of each game and target; a dry run removes nothing', async () => {
  const root = fixtureRepo();
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'store-'));
  const store = openStore({ DEMOS_STORE: `dir:${dir}` });
  await publish(['Alpha', 'Beta'], store, { from: builtPackages(root), root });
  const current = fs.readdirSync(dir);
  const native = nativeNames(root, 'Alpha')[0];
  const at = (name, days) => { const time = new Date(Date.now() - days * 86400000); fs.writeFileSync(path.join(dir, name), 'x'); fs.utimesSync(path.join(dir, name), time, time); };
  for (const name of current) { const time = new Date(Date.now() - 5 * 86400000); fs.utimesSync(path.join(dir, name), time, time); }
  at('Alpha-0000000000000000.json', 9); at('Alpha-0000000000000000.tar.gz', 9); // older than the current Alpha
  at('Beta-aaaaaaaaaaaaaaaa.json', 1); // newer than the current Beta: both stay
  at(`${native}.json`, 8); at(`${native}.zip`, 8); // the current native package, older than its rival: it stays
  const rival = native.replace(/[0-9a-f]{16}$/, '2222222222222222');
  at(`${rival}.json`, 3); at(`${rival}.zip`, 3);
  at('Beta-linux-x64-1111111111111111.json', 7); at('Beta-linux-x64-1111111111111111.tar.gz', 7);
  at('Beta-linux-x64-3333333333333333.json', 2); // only the newest stays
  at('Beta-windows-x64-4444444444444444.zip', 1); // an archive without its manifest: abandoned, even as the newest
  at('Beta-windows-x64-5555555555555555.zip', 0); // ...unless its upload may still be running (younger than an hour)
  at('notes.txt', 30); // not a package: never touched

  const expected = ['Alpha-0000000000000000.json', 'Alpha-0000000000000000.tar.gz', 'Beta-linux-x64-1111111111111111.json',
    'Beta-linux-x64-1111111111111111.tar.gz', 'Beta-windows-x64-4444444444444444.zip'];
  const files = fs.readdirSync(dir).length;
  assert.deepEqual((await prune(store, { root, dryRun: true })).removed, expected);
  assert.equal(fs.readdirSync(dir).length, files, 'a dry run removes nothing');
  const result = await prune(store, { root });
  assert.deepEqual(result.removed, expected);
  assert.equal(result.kept, files - expected.length);
  assert.deepEqual((await plan(store, { root })).map(g => g.stored), [true, true], 'the current packages stay stored');
});

test('prune: the GitHub store deletes the assets through the API and frees room for new packages', async t => {
  const root = fixtureRepo();
  const from = builtPackages(root);
  const token = 'test-token-value';
  const old = new Date(Date.now() - 10 * 86400000).toISOString();
  const recent = new Date(Date.now() - 86400000).toISOString();
  const github = await fakeGitHub(token, { limit: 2, seed: [{ name: 'Alpha-0000000000000000.json', created_at: old }, { name: 'Alpha-1111111111111111.json', created_at: recent }] });
  t.after(() => github.close());
  const env = { DEMOS_STORE: 'github', DEMOS_REPOSITORY: 'owner/repo', GITHUB_TOKEN: token, GITHUB_API_URL: github.apiBase };
  await assert.rejects(publish(['Alpha'], openStore(env), { from, root }), /1000 assets/);
  const result = await prune(openStore(env), { root });
  assert.deepEqual(result.removed, ['Alpha-0000000000000000.json']);
  assert.deepEqual(github.seen.deleted, result.removed);
  github.assets.delete('Alpha-1111111111111111.json'); // room for both files of the new package
  await publish(['Alpha'], openStore(env), { from, root });
  assert.deepEqual((await plan(openStore(env), { root })).map(g => g.stored), [true, false]);
});

// Releases (docs/ci.md, "Releases"): what production serves, separate from the integration store daily CI fills.
const dirStoreEnv = () => ({ DEMOS_STORE: `dir:${fs.mkdtempSync(path.join(os.tmpdir(), 'store-'))}` });

test('release: a draft of the stored packages, published only on request, then served as the latest', async t => {
  keepPlayDir(t);
  const root = fixtureRepo();
  const store = openStore(dirStoreEnv());
  await publish(['Alpha', 'Beta'], store, { from: builtPackages(root), root });

  const record = await createRelease(store, versionTag('1.0.0'), { root, commit: 'c0ffee' });
  assert.equal(record.tag, 'v1.0.0');
  assert.deepEqual(Object.keys(record.games), ['Alpha', 'Beta']);
  assert.equal(record.games.Alpha.key, demoKey('Alpha', { root }).key);
  assert.equal((await store.releases.get('v1.0.0')).draft, true);
  assert.equal(await store.releases.latest(), null, 'a draft is not what production serves');
  await assert.rejects(fetchDemos({ DEMOS_SOURCE: 'release' }, { store, root }), /no published demo release/);

  // The release workflow tests the draft's own packages before publishing it.
  const draft = await fetchDemos({ DEMOS_SOURCE: 'release:v1.0.0' }, { store, root });
  assert.equal(draft.release, 'v1.0.0');
  await verifyRelease(store, 'v1.0.0', playDir);

  await store.releases.publish('v1.0.0');
  const served = await fetchDemos({ DEMOS_SOURCE: 'release', VERCEL_ENV: 'production' }, { store, root });
  assert.equal(served.games.Beta.from, 'release v1.0.0');
  assert.equal(served.games.Beta.sha256, record.games.Beta.sha256);
  await assert.rejects(createRelease(store, 'v1.0.0', { root }), /already published; choose a new version/);
});

test('release: a failed release leaves no draft and the public version unchanged', async t => {
  keepPlayDir(t);
  const root = fixtureRepo();
  const env = dirStoreEnv();
  const store = openStore(env);
  await publish(['Alpha', 'Beta'], store, { from: builtPackages(root), root });
  await createRelease(store, 'v1.0.0', { root });
  await store.releases.publish('v1.0.0');

  change(root, 'games/Beta/Game.cs', 'class Beta { int unbuilt; }');
  await assert.rejects(createRelease(store, 'v1.1.0', { root }), /Beta: no package for key [0-9a-f]{16}/);
  assert.equal(await store.releases.get('v1.1.0'), null, 'no draft left behind');
  assert.equal((await store.releases.latest()).tag, 'v1.0.0');

  // An altered archive in the integration store is refused before anything is copied.
  await publish(['Beta'], store, { from: builtPackages(root, ['Beta']), root });
  const dir = env.DEMOS_STORE.slice(4);
  const manifest = JSON.parse(fs.readFileSync(path.join(dir, `Beta-${demoKey('Beta', { root }).key}.json`), 'utf8'));
  fs.appendFileSync(path.join(dir, manifest.archive), 'x');
  await assert.rejects(createRelease(store, 'v1.1.0', { root }), /SHA-256 is .*its manifest says/);
  assert.equal(await store.releases.get('v1.1.0'), null);

  // A deployed file that differs from the release is caught before publishing.
  await fetchDemos({ DEMOS_SOURCE: 'release' }, { store, root });
  fs.appendFileSync(path.join(playDir, 'Alpha', 'main.js'), '// changed');
  await assert.rejects(verifyRelease(store, 'latest', playDir), /Alpha: main.js does not match/);
});

test('sources: candidates use a stored current package, else the released one; production refuses them', async t => {
  keepPlayDir(t);
  const root = fixtureRepo();
  const store = openStore(dirStoreEnv());
  await publish(['Alpha', 'Beta'], store, { from: builtPackages(root), root });
  await createRelease(store, 'v1.0.0', { root });
  await store.releases.publish('v1.0.0');

  change(root, 'games/Beta/Game.cs', 'class Beta { int next; }');
  let record = await fetchDemos({ DEMOS_SOURCE: 'candidates' }, { store, root });
  assert.equal(record.games.Alpha.from, 'candidate', 'same key as released: the stored package');
  assert.equal(record.games.Beta.from, 'release v1.0.0', 'not built yet: the approved package, under its own key');
  assert.notEqual(record.games.Beta.key, demoKey('Beta', { root }).key);

  await publish(['Beta'], store, { from: builtPackages(root, ['Beta']), root });
  record = await fetchDemos({ DEMOS_SOURCE: 'candidates' }, { store, root });
  assert.equal(record.games.Beta.from, 'candidate');
  assert.equal(record.games.Beta.key, demoKey('Beta', { root }).key);

  for (const DEMOS_SOURCE of ['keys', 'candidates']) {
    await assert.rejects(fetchDemos({ DEMOS_SOURCE, VERCEL_ENV: 'production' }, { store, root }), /production serves released demo packages only/);
  }
  await assert.rejects(fetchDemos({ DEMOS_SOURCE: 'nightly' }, { store, root }), /DEMOS_SOURCE must be/);
});

test('plan: a release builds exactly the packages its keys miss; daily CI and validation (none) build nothing', async () => {
  const root = fixtureRepo();
  const env = dirStoreEnv();
  const store = openStore(env);
  const builds = async policy => (await plan(store, { root, policy })).filter(g => g.build).map(g => g.id);
  const stored = () => fs.readdirSync(env.DEMOS_STORE.slice(4)).filter(name => name !== 'releases').sort();

  assert.deepEqual(await builds('all'), ['Alpha', 'Beta'], 'nothing stored yet: a release builds both');
  assert.deepEqual(await builds('none'), [], 'daily CI never builds a release package');
  await publish(['Alpha', 'Beta'], store, { from: builtPackages(root), root });
  await createRelease(store, 'v1.0.0', { root });
  await store.releases.publish('v1.0.0');
  assert.deepEqual(await builds('all'), [], 'every key stored: each package is reused, not rebuilt');

  const before = demoKey('Alpha', { root }).key;
  change(root, 'games/Alpha/Game.cs', 'class Alpha { int x; }');
  assert.deepEqual(await builds('all'), ['Alpha'], 'only the game whose inputs changed');
  assert.deepEqual(await builds('none'), []);
  assert.deepEqual(candidatePackages(await plan(store, { root, policy: 'none' })),
    { Alpha: `release:${before}`, Beta: `candidate:${demoKey('Beta', { root }).key}` }, 'the site uses the released Alpha until a release rebuilds it');

  const beta = stored().filter(name => name.startsWith('Beta-'));
  await publish(['Alpha'], store, { from: builtPackages(root, ['Alpha']), root });
  const alpha = demoKey('Alpha', { root }).key;
  assert.deepEqual(stored(), [`Alpha-${alpha}.json`, `Alpha-${alpha}.tar.gz`, ...beta], 'the rebuilt package replaced the earlier one; Beta kept its own');
  assert.deepEqual(await builds('all'), []);

  change(root, 'src/Engine/Engine.cs', 'class Engine { int y; }');
  assert.deepEqual(await builds('all'), ['Alpha', 'Beta'], 'a shared input rebuilds every game that depends on it');
  await assert.rejects(plan(store, { root, policy: 'ci' }), /policy must be all or none/);
});

test('store: an archive left without its manifest is replaced, never taken for the package being stored', async () => {
  const root = fixtureRepo();
  const env = dirStoreEnv();
  const store = openStore(env);
  const dir = env.DEMOS_STORE.slice(4);
  const name = `Alpha-${demoKey('Alpha', { root }).key}`;
  fs.mkdirSync(dir, { recursive: true });
  fs.writeFileSync(path.join(dir, `${name}.tar.gz`), 'an interrupted upload of another build');
  const [result] = await publish(['Alpha'], store, { from: builtPackages(root, ['Alpha']), root });
  assert.equal(result.stored, true);
  const manifest = JSON.parse(fs.readFileSync(path.join(dir, `${name}.json`), 'utf8'));
  assert.equal(sha256File(path.join(dir, `${name}.tar.gz`)), manifest.sha256, 'the stored archive is the one its manifest describes');
});

test('next version: the minor after the newest demo release; SDK tags and pre-releases never count', () => {
  assert.equal(nextVersion([]), '0.1.0');
  assert.equal(nextVersion(['v0.3.0', 'sdk-v0.4.0-alpha.2', 'v0.4.0', 'demo-artifacts', 'v0.10.0-rc.1', 'v0.2.0']), '0.5.0');
  assert.equal(nextVersion(['v0.9.0', 'v0.10.0', 'v1.0.2']), '1.1.0', 'numeric order, not text order');
});

test('versions: 1.2.0, v1.2.0 and pre-releases are accepted, anything else refused', () => {
  assert.equal(versionTag('1.2.0'), 'v1.2.0');
  assert.equal(versionTag(' v1.2.0 '), 'v1.2.0');
  assert.equal(versionTag('1.2.0-rc.1'), 'v1.2.0-rc.1');
  for (const bad of ['1.2', 'latest', 'v1.2.0;rm', '', undefined]) assert.throws(() => versionTag(bad), /is not a version/);
});

test('overlay: packages built locally are played without writing to the shared store', async t => {
  keepPlayDir(t);
  const root = fixtureRepo();
  const shared = dirStoreEnv().DEMOS_STORE;
  await publish(['Alpha', 'Beta'], openStore({ DEMOS_STORE: shared }), { from: builtPackages(root), root });

  change(root, 'games/Beta/Game.cs', 'class Beta { int forked; }');
  const overlay = fs.mkdtempSync(path.join(os.tmpdir(), 'overlay-'));
  await publish(['Beta'], openStore({ DEMOS_STORE: `dir:${overlay}` }), { from: builtPackages(root, ['Beta']), root });

  const store = openStore({ DEMOS_STORE: shared, DEMOS_OVERLAY: overlay });
  assert.match(store.describe, /over/);
  const record = await fetchDemos({ DEMOS_SOURCE: 'keys' }, { store, root });
  assert.equal(record.games.Beta.key, demoKey('Beta', { root }).key, 'the fork build, from the overlay');
  assert.equal(record.games.Alpha.key, demoKey('Alpha', { root }).key, 'unchanged games, from the shared store');
  const sharedDir = shared.slice(4);
  assert.equal(fs.readdirSync(sharedDir).some(name => name.includes(demoKey('Beta', { root }).key)), false, 'the shared store is untouched');
  change(root, 'games/Beta/Game.cs', 'class Beta { int again; }');
  await assert.rejects(publish(['Beta'], store, { from: builtPackages(root, ['Beta']), root }), /read-only/);
});
