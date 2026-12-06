// Tests for check evidence: node --test .github/scripts/*.test.mjs
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { execFileSync } from 'node:child_process';
import { checkKey, isInput, findEvidence, artifactName } from './evidence.mjs';

const git = (root, ...args) => execFileSync('git', args, { cwd: root, encoding: 'utf8' }).trim();
function repo() {
  const root = fs.mkdtempSync(path.join(os.tmpdir(), 'evidence-repo-'));
  git(root, 'init', '-q');
  git(root, 'config', 'user.email', 'ci@example.com');
  git(root, 'config', 'user.name', 'ci');
  for (const [file, text] of Object.entries({
    'src/Engine.cs': 'engine', 'games/Alpha/Game.cs': 'game', 'games/Alpha/README.md': '# a',
    'games/Alpha/Content/notes.md': 'shipped', 'games/Alpha/screenshots/01.png': 'png', 'docs/guide.md': '# g',
    'site/src/page.astro': 'page', 'src/MicroEngine.Cli/Hosts/web/wwwroot/main.js': 'host', 'web/tests/desktop.mjs': 'captures',
    '.github/workflows/ci.yml': 'on: push', 'platforms/android/A.cs': 'android', 'odd/tasks/x.md': 'log',
  })) write(root, file, text);
  commit(root);
  return root;
}
const write = (root, file, text) => { fs.mkdirSync(path.dirname(path.join(root, file)), { recursive: true }); fs.writeFileSync(path.join(root, file), text); };
const commit = root => { git(root, 'add', '-A'); git(root, 'commit', '-qm', 'c'); return git(root, 'rev-parse', 'HEAD'); };
const keyAfter = (root, check, file, text, extra) => { write(root, file, text); commit(root); return checkKey(check, { root, extra }); };

test('inputs: each check reads its own part of the tree, conservatively', () => {
  assert.equal(isInput('dotnet', 'docs/guide.md'), false);
  assert.equal(isInput('dotnet', 'games/Alpha/README.md'), false);
  assert.equal(isInput('dotnet', 'games/Alpha/Content/notes.md'), true, 'files a game ships count, Markdown or not');
  assert.equal(isInput('dotnet', 'newfolder/tool.cs'), true, 'an unknown folder is an input');
  assert.equal(isInput('dotnet', '.github/workflows/ci.yml'), true, 'CI changes invalidate every evidence');
  assert.equal(isInput('dotnet', 'web/tests/desktop.mjs'), false);
  assert.equal(isInput('native', 'web/tests/desktop.mjs'), true);
  assert.equal(isInput('native', 'src/MicroEngine.Cli/Hosts/web/wwwroot/main.js'), false);
  assert.equal(isInput('site', 'games/Alpha/Game.cs'), false, 'game code reaches the site through its package key');
  assert.equal(isInput('site', 'games/Alpha/screenshots/01.png'), true);
  assert.equal(isInput('site', 'src/Engine.cs'), false);
  assert.equal(isInput('site', 'docs/guide.md'), true);
  for (const check of ['dotnet', 'windows', 'native', 'site', 'macos']) assert.equal(isInput(check, 'odd/tasks/x.md'), false);
  // Films are rendered by hand: their sources are no check's input, but the site shows their catalog.
  for (const check of ['dotnet', 'windows', 'native', 'site', 'macos']) assert.equal(isInput(check, 'media/seated/audio/Program.cs'), false);
  assert.equal(isInput('site', 'media/films.json'), true);
});

test('inputs: the informative macOS tests read exactly what the .NET tests read', () => {
  for (const file of ['src/Engine.cs', 'games/Alpha/Game.cs', 'games/Alpha/Content/notes.md', 'tests/Alpha.Tests/A.cs', 'samples/Hello/Program.cs',
    'Directory.Build.props', '.github/workflows/checks.yml', 'newfolder/tool.cs', 'docs/guide.md', 'site/src/page.astro', 'web/tests/desktop.mjs',
    'platforms/android/A.cs', 'src/MicroEngine.Cli/Hosts/web/wwwroot/main.js', 'odd/tasks/x.md'])
    assert.equal(isInput('macos', file), isInput('dotnet', file), file);
});

test('inputs: the SDK check reads what the packages and the external project test read', () => {
  for (const file of ['src/Engine.cs', 'src/MicroEngine.Cli/Hosts/web/wwwroot/main.js', 'templates/Game/README.md', 'sdk/tests/external.mjs',
    'web/toolchain.env', 'web/tests/package.json', 'THIRD-PARTY-NOTICES.md', 'LICENSE', 'Directory.Build.props', '.github/workflows/sdk.yml', 'newfolder/tool.cs',
    'samples/AssetGallery/GalleryScene.cs', 'samples/AssetGallery/scripts/tour.script', 'samples/AssetGallery/CREDITS.md',
    'samples/PhysicsSubstitution/Program.cs', 'samples/PhysicsSubstitution/PhysicsSubstitution.csproj', 'natives/box2d/native.json'])
    assert.equal(isInput('sdk', file), true, file);
  for (const file of ['games/Alpha/Game.cs', 'tests/Alpha.Tests/A.cs', 'samples/Hello/Program.cs', 'docs/guide.md', 'site/src/page.astro',
    'platforms/android/A.cs', 'README.md', 'odd/tasks/x.md'])
    assert.equal(isInput('sdk', file), false, file);
});

test('inputs: the Box2D check reads its natives, the physics it implements, its tests and the web toolchain', () => {
  for (const file of ['natives/box2d/companion/me_box2d.c', 'natives/box2d/native.json', 'natives/toolchains.json', 'natives/MicroEngine.Natives/Builder.cs',
    'src/MicroEngine.Physics.Box2D/Box2DPhysicsWorld2D.cs',
    'src/MicroEngine.Physics/IPhysicsWorld2D.cs', 'src/MicroEngine.Physics.Tiles/TileSweep.cs', 'src/MicroEngine.Scene/SceneWorld.cs',
    'src/MicroEngine.Kernel/Engine.cs', 'tests/MicroEngine.Physics.Box2D.Tests/A.cs', 'tests/Shared/Physics/PhysicsConformance.cs',
    'samples/PhysicsSubstitution/Program.cs', 'web/toolchain.env', 'web/setup.sh', 'Directory.Build.props', '.github/workflows/box2d.yml', 'newfolder/tool.cs'])
    assert.equal(isInput('box2d', file), true, file);
  for (const file of ['src/Engine.cs', 'src/MicroEngine/Core/GameLoop.cs', 'src/MicroEngine.Sdl/A.cs', 'games/Alpha/Game.cs', 'tests/Alpha.Tests/A.cs',
    'samples/Hello/Program.cs', 'web/build.sh', 'docs/guide.md', 'site/src/page.astro', 'odd/tasks/x.md', 'src/MicroEngine.Physics.Box2D/README.md',
    'natives/sdl/native.json', 'natives/README.md'])
    assert.equal(isInput('box2d', file), false, file);
});

test('inputs: the natives check reads the manifests, the driver, the web toolchain and the build settings', () => {
  for (const file of ['natives/sdl/native.json', 'natives/toolchains.json', 'natives/MicroEngine.Natives/Program.cs', 'web/toolchain.env',
    'web/setup.sh', 'Directory.Build.props', 'global.json', '.github/workflows/natives.yml', 'newfolder/tool.cs', 'natives/sdl/bindings/coverage.md'])
    assert.equal(isInput('natives', file), true, file);
  for (const file of ['natives/README.md', 'src/MicroEngine.Sdl/A.cs', 'tests/MicroEngine.Natives.Tests/A.cs', 'games/Alpha/Game.cs',
    'web/build.sh', 'docs/guide.md', 'site/src/page.astro', 'odd/tasks/x.md'])
    assert.equal(isInput('natives', file), false, file);
});

test('inputs: the browser engine suites read what a development web package and the suites read', () => {
  for (const file of ['src/Engine.cs', 'src/MicroEngine.Raylib/A.cs', 'src/MicroEngine.Cli/Hosts/web/wwwroot/main.js', 'games/Alpha/Game.cs',
    'games/Alpha/Content/notes.md', 'games/Alpha/scripts/smoke.script', 'web/build.sh', 'web/tests/run.mjs', 'web/tests/reference/linux-x64.json',
    'Directory.Build.props', '.github/workflows/checks.yml', 'newfolder/tool.cs', 'src/MicroEngine.Sdl/SdlPlatform.cs',
    'src/MicroEngine.Sdl/native/build.sh', 'web/tests/mobile.mjs', '.github/workflows/sdl-web.yml'])
    assert.equal(isInput('web', file), true, file);
  for (const file of ['docs/guide.md', 'games/Alpha/README.md', 'site/src/page.astro', 'platforms/android/A.cs', 'tests/Alpha.Tests/A.cs',
    'samples/Hello/Program.cs', 'sdk/tests/external.mjs', 'src/MicroEngine.Cli/Hosts/android/MainActivity.cs', 'odd/tasks/x.md'])
    assert.equal(isInput('web', file), false, file);
});

test('keys: same content, same key; a change to an input changes it, other changes do not', () => {
  const root = repo();
  const dotnet = checkKey('dotnet', { root });
  assert.match(dotnet, /^[0-9a-f]{20}$/);
  assert.equal(checkKey('dotnet', { root }), dotnet);
  assert.notEqual(checkKey('windows', { root }), dotnet, 'each check has its own key');
  assert.notEqual(checkKey('macos', { root }), dotnet, 'macOS evidence is never taken for Linux evidence');
  assert.notEqual(checkKey('macos', { root, extra: 'tests=all' }), checkKey('macos', { root, extra: 'tests=tests/Alpha.Tests/Alpha.Tests.csproj' }),
    'evidence of a narrower macOS run is never taken for a wider one');
  assert.equal(keyAfter(root, 'dotnet', 'docs/guide.md', '# new'), dotnet, 'documentation is not a .NET input');
  assert.equal(keyAfter(root, 'dotnet', 'odd/tasks/x.md', 'more'), dotnet);
  assert.notEqual(keyAfter(root, 'dotnet', 'games/Alpha/Game.cs', 'changed'), dotnet);
});

test('site keys include the demo packages the build uses', () => {
  const root = repo();
  const site = checkKey('site', { root, extra: 'Alpha=1111 suites=layout' });
  assert.notEqual(checkKey('site', { root, extra: 'Alpha=2222 suites=layout' }), site);
  assert.equal(keyAfter(root, 'site', 'games/Alpha/Game.cs', 'changed', 'Alpha=1111 suites=layout'), site);
  assert.notEqual(keyAfter(root, 'site', 'docs/guide.md', '# docs', 'Alpha=1111 suites=layout'), site);
});

test('evidence: accepted only when unexpired, produced by this repository and with the same workflows', async () => {
  const root = repo();
  const produced = git(root, 'rev-parse', 'HEAD');
  write(root, 'docs/guide.md', '# later docs');
  const later = commit(root);
  write(root, '.github/workflows/ci.yml', 'on: [push, pull_request]');
  const otherWorkflows = commit(root);
  git(root, 'checkout', '-q', later);
  const key = checkKey('dotnet', { root });
  const listing = artifacts => async url => {
    assert.ok(url.includes(`name=${artifactName('dotnet', key)}`));
    return { artifacts };
  };
  const artifact = (sha, expired = false, headRepository = 7) => ({ expired, workflow_run: { id: 42, head_sha: sha, repository_id: 7, head_repository_id: headRepository } });

  assert.deepEqual(await findEvidence('dotnet', key, { root, api: listing([artifact(produced)]) }), { run: 42, commit: produced });
  assert.equal(await findEvidence('dotnet', key, { root, api: listing([artifact(produced, true)]) }), null, 'expired');
  assert.equal(await findEvidence('dotnet', key, { root, api: listing([artifact(otherWorkflows)]) }), null, 'another workflow version');
  assert.equal(await findEvidence('dotnet', key, { root, api: listing([artifact('0'.repeat(40))]) }), null, 'unknown commit');
  assert.equal(await findEvidence('dotnet', key, { root, api: listing([artifact(produced, false, 99)]) }), null, 'a run of a fork pull request');
  assert.equal(await findEvidence('dotnet', key, { root, api: listing([{ expired: false, workflow_run: { id: 42, head_sha: produced } }]) }), null, 'a run whose repository is unknown');
  assert.equal(await findEvidence('dotnet', key, { root, api: listing([]) }), null);
  assert.equal(await findEvidence('dotnet', key, { root, api: async () => { throw new Error('HTTP 500'); } }), null, 'an API failure runs the check');
});

test('inputs agree with the planner: a file whose rule needs a check is an input of that check', async () => {
  const { planChecks } = await import('./changes.mjs');
  const files = ['src/MicroEngine/Core/A.cs', 'src/MicroEngine.Cli/Commands/A.cs', 'templates/Game/Program.cs', 'sdk/version.json',
    'sdk/version.mjs', 'sdk/tests/docs.mjs', 'sdk/tests/external.mjs', 'games/Alpha/Game.cs', 'tests/Alpha.Tests/A.cs',
    'samples/Hello/Program.cs', 'web/toolchain.env', 'web/tests/package.json', 'web/tests/desktop.mjs', 'THIRD-PARTY-NOTICES.md', 'LICENSE',
    'web/tests/run.mjs', 'web/tests/scenarios.json', 'web/build.sh', 'web/serve.mjs', 'src/MicroEngine.Raylib/A.cs', 'src/MicroEngine.Cli/Hosts/web/main.js',
    'src/MicroEngine.Sdl/SdlPlatform.cs', 'src/MicroEngine.Sdl/native/build.sh', 'web/tests/mobile.mjs', 'web/tests/measure.mjs'];
  for (const file of files) {
    const checks = planChecks([file]);
    for (const check of ['dotnet', 'windows', 'native', 'sdk', 'web', 'macos']) {
      if (checks[check] === true) assert.equal(isInput(check, file), true, `${file} runs ${check}, so it must change its key`);
    }
  }
});
