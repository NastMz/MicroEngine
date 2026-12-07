#!/usr/bin/env node
// Checks the SDK packages themselves (docs/guide/sdk.md, "How the SDK is checked"), before anything installs them:
// one version, MIT metadata, a README, the dependencies each package must (and must not) have, the files that make
// it work, and no build-machine path or demo file inside.
//
//   node sdk/tests/packages.mjs <feed folder>
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import zlib from 'node:zlib';
import { fileURLToPath } from 'node:url';

const repo = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..');
const feed = path.resolve(process.argv[2] ?? path.join(repo, 'dist', 'sdk-feed'));
const version = fs.readFileSync(path.join(repo, 'Directory.Build.props'), 'utf8').match(/<MicroEngineVersion>([^<]+)</)[1];

let failed = 0;
const check = (name, ok, detail = '') => {
  console.log(`${ok ? 'PASS' : 'FAIL'} ${name}${detail ? `: ${detail}` : ''}`);
  if (!ok) failed++;
};

/** The entries of a ZIP file (a .nupkg) as { name, data }, read with zlib only. */
function unzip(file) {
  const buf = fs.readFileSync(file);
  let end = buf.length - 22;
  while (end >= 0 && buf.readUInt32LE(end) !== 0x06054b50) end--;
  const count = buf.readUInt16LE(end + 10);
  let at = buf.readUInt32LE(end + 16);
  const entries = [];
  for (let i = 0; i < count; i++) {
    const method = buf.readUInt16LE(at + 10), size = buf.readUInt32LE(at + 20), nameLength = buf.readUInt16LE(at + 28);
    const extra = buf.readUInt16LE(at + 30), comment = buf.readUInt16LE(at + 32), local = buf.readUInt32LE(at + 42);
    const name = buf.toString('utf8', at + 46, at + 46 + nameLength);
    const start = local + 30 + buf.readUInt16LE(local + 26) + buf.readUInt16LE(local + 28);
    const raw = buf.subarray(start, start + size);
    entries.push({ name, data: method === 8 ? zlib.inflateRawSync(raw) : raw });
    at += 46 + nameLength + extra + comment;
  }
  return entries;
}

const expected = {
  // The kernel, the platform and graphics contracts and hosting are assemblies of their own but not packages: MicroEngine carries them and
  // their documentation.
  MicroEngine: { deps: ['StbImageSharp', 'FontStashSharp', 'NVorbis', 'NLayer'], files: ['lib/net10.0/MicroEngine.dll', 'lib/net10.0/MicroEngine.Kernel.dll', 'lib/net10.0/MicroEngine.Kernel.xml', 'lib/net10.0/MicroEngine.Definitions.dll', 'lib/net10.0/MicroEngine.Definitions.xml', 'lib/net10.0/MicroEngine.Shaders.dll', 'lib/net10.0/MicroEngine.Shaders.xml', 'lib/net10.0/MicroEngine.Platform.dll', 'lib/net10.0/MicroEngine.Platform.xml', 'lib/net10.0/MicroEngine.Graphics.dll', 'lib/net10.0/MicroEngine.Graphics.xml', 'lib/net10.0/MicroEngine.Graphics2D.dll', 'lib/net10.0/MicroEngine.Graphics2D.xml', 'lib/net10.0/MicroEngine.Input.dll', 'lib/net10.0/MicroEngine.Input.xml', 'lib/net10.0/MicroEngine.Input.Touch.dll', 'lib/net10.0/MicroEngine.Input.Touch.xml', 'lib/net10.0/MicroEngine.Hosting.dll', 'lib/net10.0/MicroEngine.Hosting.xml', 'lib/net10.0/MicroEngine.Content.dll', 'lib/net10.0/MicroEngine.Content.xml', 'lib/net10.0/MicroEngine.Audio.dll', 'lib/net10.0/MicroEngine.Audio.xml', 'lib/net10.0/MicroEngine.Scene.dll', 'lib/net10.0/MicroEngine.Scene.xml', 'lib/net10.0/MicroEngine.Physics.dll', 'lib/net10.0/MicroEngine.Physics.xml', 'lib/net10.0/MicroEngine.Physics.Tiles.dll', 'lib/net10.0/MicroEngine.Physics.Tiles.xml', 'lib/net10.0/MicroEngine.Saves.dll', 'lib/net10.0/MicroEngine.Saves.xml', 'lib/net10.0/MicroEngine.Achievements.dll', 'lib/net10.0/MicroEngine.Achievements.xml', 'lib/net10.0/MicroEngine.Text.dll', 'lib/net10.0/MicroEngine.Text.xml', 'lib/net10.0/MicroEngine.UI.dll', 'lib/net10.0/MicroEngine.UI.xml', 'build/MicroEngine.targets', 'buildTransitive/MicroEngine.targets', 'buildTransitive/MicroEngine.props'] },
  // The tier-1 device (sdl-gpu) ships inside the SDL backend package.
  'MicroEngine.Sdl': { deps: ['MicroEngine', 'MicroEngine.Native.SDL3', 'NVorbis'], files: ['lib/net10.0/MicroEngine.Sdl.dll', 'lib/net10.0/MicroEngine.Graphics.SdlGpu.dll', 'lib/net10.0/MicroEngine.Graphics.SdlGpu.xml'] },
  // SDL's generated bindings; SDL itself comes with the native packages it depends on (natives/README.md), which
  // natives.yml packs and checks (`natives pack`), and with the Android and iOS ones the mobile hosts reference.
  'MicroEngine.Native.SDL3': { deps: ['MicroEngine.Native.SDL3.Desktop', 'MicroEngine.Native.SDL3.Browser'], files: ['lib/net10.0/MicroEngine.Native.SDL3.dll'] },
  'MicroEngine.Raylib': { deps: ['MicroEngine', 'Raylib-cs'], files: ['lib/net10.0/MicroEngine.Raylib.dll'] },
  'MicroEngine.Desktop': { deps: ['MicroEngine', 'MicroEngine.Sdl', 'MicroEngine.Raylib'], files: ['lib/net10.0/MicroEngine.Desktop.dll'] },
  // Shaped text: optional, with HarfBuzz for every runtime (Linux and browsers through their asset packages).
  'MicroEngine.Text.Shaping': { deps: ['MicroEngine', 'HarfBuzzSharp', 'HarfBuzzSharp.NativeAssets.Linux', 'HarfBuzzSharp.NativeAssets.WebAssembly'], files: ['lib/net10.0/MicroEngine.Text.Shaping.dll', 'lib/net10.0/MicroEngine.Text.Shaping.xml', 'build/MicroEngine.Text.Shaping.props', 'buildTransitive/MicroEngine.Text.Shaping.props'] },
  // Box2D physics: optional, its native library for each runtime (macOS and iOS too in a release pack, which the pack
  // itself requires: -p:MicroEngineBox2DRequireNatives) and the browser archives its buildTransitive targets link.
  'MicroEngine.Physics.Box2D': { deps: ['MicroEngine'], files: ['lib/net10.0/MicroEngine.Physics.Box2D.dll', 'lib/net10.0/MicroEngine.Physics.Box2D.xml', 'buildTransitive/MicroEngine.Physics.Box2D.targets', 'LICENSE-box2d.txt', 'runtimes/win-x64/native/me_box2d.dll', 'runtimes/linux-x64/native/libme_box2d.so', 'runtimes/android-arm64/native/libme_box2d.so', 'runtimes/android-x64/native/libme_box2d.so', 'runtimes/browser-wasm/native/me_box2d.a', 'runtimes/browser-wasm/native/box2d.a'] },
  // Tiled maps: optional, the managed DotTiled parser its only dependency besides the engine.
  'MicroEngine.Tiled': { deps: ['MicroEngine', 'DotTiled'], files: ['lib/net10.0/MicroEngine.Tiled.dll', 'lib/net10.0/MicroEngine.Tiled.xml'] },
  // Aseprite files: optional, the managed AsepriteDotNet reader its only dependency besides the engine.
  'MicroEngine.Aseprite': { deps: ['MicroEngine', 'AsepriteDotNet'], files: ['lib/net10.0/MicroEngine.Aseprite.dll', 'lib/net10.0/MicroEngine.Aseprite.xml'] },
  // Navigation: optional, managed, the engine its only dependency.
  'MicroEngine.Navigation': { deps: ['MicroEngine'], files: ['lib/net10.0/MicroEngine.Navigation.dll', 'lib/net10.0/MicroEngine.Navigation.xml'] },
  // The Entity Component System: optional, the managed Arch library its only dependency besides the engine.
  'MicroEngine.Ecs': { deps: ['MicroEngine', 'Arch'], files: ['lib/net10.0/MicroEngine.Ecs.dll', 'lib/net10.0/MicroEngine.Ecs.xml'] },
  'MicroEngine.Cli': { deps: [], files: ['tools/net10.0/any/MicroEngine.Cli.dll', 'tools/net10.0/any/MicroEngine.Native.SpirvCross.dll', 'tools/net10.0/any/runtimes/win-x64/native/spirv-cross-c-shared.dll', 'tools/net10.0/any/runtimes/linux-x64/native/libspirv-cross-c-shared.so', 'tools/net10.0/any/runtimes/osx-arm64/native/libspirv-cross-c-shared.dylib', 'tools/net10.0/any/runtimes/osx-x64/native/libspirv-cross-c-shared.dylib', 'tools/net10.0/any/runtimes/win-x64/native/dxc.exe', 'tools/net10.0/any/runtimes/win-x64/native/dxcompiler.dll', 'tools/net10.0/any/runtimes/linux-x64/native/dxc', 'tools/net10.0/any/runtimes/linux-x64/native/libdxcompiler.so', 'tools/net10.0/any/runtimes/osx-arm64/native/dxc', 'tools/net10.0/any/runtimes/osx-arm64/native/libdxcompiler.dylib', 'tools/net10.0/any/runtimes/osx-x64/native/dxc', 'tools/net10.0/any/runtimes/osx-x64/native/libdxcompiler.dylib', 'tools/net10.0/any/Hosts/android/Host.csproj', 'tools/net10.0/any/Hosts/ios/Host.csproj', 'tools/net10.0/any/Hosts/web/Host.csproj', 'tools/net10.0/any/Notices/THIRD-PARTY-NOTICES.txt', 'tools/net10.0/any/Notices/microengine-LICENSE.txt', 'tools/net10.0/any/Notices/HarfBuzz-LICENSE.txt', 'tools/net10.0/any/Notices/raylib-LICENSE.txt', 'tools/net10.0/any/Notices/SDL-LICENSE.txt', 'tools/net10.0/any/Notices/DXC-LICENSE.txt', 'tools/net10.0/any/Notices/SPIRV-Tools-LICENSE.txt', 'tools/net10.0/any/Notices/SPIRV-Headers-LICENSE.txt', 'tools/net10.0/any/Notices/DirectX-Headers-LICENSE.txt', 'tools/net10.0/any/Notices/SPIRV-Cross-LICENSE.txt'] },
  'MicroEngine.Templates': { deps: [], files: ['content/MicroEngineGame/.template.config/template.json', 'content/MicroEngineGame/MyGame.csproj', 'content/MicroEngineGame/Content/hero.png'] },
};
// Paths of this machine and checkout that must never be inside a package.
const machine = [repo, repo.replace(/\\/g, '/'), os.homedir(), os.homedir().replace(/\\/g, '/')].filter(p => p.length > 3);

for (const [id, want] of Object.entries(expected)) {
  const file = path.join(feed, `${id}.${version}.nupkg`);
  if (!fs.existsSync(file)) { check(`${id} ${version}`, false, `${file} is missing`); continue; }
  const entries = unzip(file);
  const names = new Set(entries.map(e => e.name));
  const nuspec = entries.find(e => e.name.endsWith('.nuspec')).data.toString('utf8');
  const deps = [...nuspec.matchAll(/<dependency id="([^"]+)" version="([^"]+)"/g)].map(m => ({ id: m[1], version: m[2] }));
  check(`${id}: version ${version}, MIT, README, repository`, nuspec.includes(`<version>${version}</version>`) && /<license type="expression">MIT<\/license>/.test(nuspec)
    && /<readme>README.md<\/readme>/.test(nuspec) && names.has('README.md') && /<repository type="git" url="https:\/\/github.com\/NastMz\/MicroEngine"/.test(nuspec));
  const ids = [...new Set(deps.map(d => d.id))].sort();
  check(`${id}: depends on ${want.deps.join(', ') || 'nothing'}`, JSON.stringify(ids) === JSON.stringify([...want.deps].sort()), ids.join(', ') || 'none');
  const own = deps.filter(d => d.id.startsWith('MicroEngine'));
  check(`${id}: engine dependencies at the same version`, own.every(d => d.version === version || d.version === `[${version}, )`), own.map(d => `${d.id} ${d.version}`).join(', '));
  const missing = want.files.filter(f => !names.has(f));
  check(`${id}: the files that make it work`, missing.length === 0, missing.join(', '));
  const demo = [...names].filter(n => /(^|\/)(games|MeadowRun|CourtyardKey|TrailDuel|NeonRift)(\/|\.)/.test(n));
  check(`${id}: no demo game file`, demo.length === 0, demo.slice(0, 4).join(', '));
  const leaks = entries.filter(e => machine.some(p => e.data.includes(Buffer.from(p)))).map(e => e.name);
  // Paths are mapped away only in CI builds (ContinuousIntegrationBuild, src/Directory.Build.props): a local pack checks
  // the same only with -p:MicroEngineRelease=true, as the SDK workflow packs.
  check(`${id}: no build-machine path`, leaks.length === 0,
    leaks.length ? `${leaks.slice(0, 4).join(', ')} (a local pack needs -p:MicroEngineRelease=true, as in CI)` : '');
  // Box2D packs from a nuspec of its own: its symbols are embedded in the assembly instead of a .snupkg.
  if (id === 'MicroEngine.Physics.Box2D') {
    const dll = entries.find(e => e.name === 'lib/net10.0/MicroEngine.Physics.Box2D.dll')?.data ?? Buffer.alloc(0);
    check(`${id}: symbols embedded in the assembly`, dll.includes(Buffer.from('MPDB')) && !fs.existsSync(path.join(feed, `${id}.${version}.snupkg`)));
  } else if (id !== 'MicroEngine.Cli' && id !== 'MicroEngine.Templates') check(`${id}: symbols package`, fs.existsSync(path.join(feed, `${id}.${version}.snupkg`)));
  if (id === 'MicroEngine') {
    const symbols = path.join(feed, `${id}.${version}.snupkg`);
    const pdbs = fs.existsSync(symbols) ? unzip(symbols).map(e => e.name) : [];
    check(`${id}: symbols of the bundled kernel`, pdbs.includes('lib/net10.0/MicroEngine.Kernel.pdb'), pdbs.join(', '));
    check(`${id}: symbols of the bundled platform contracts`, pdbs.includes('lib/net10.0/MicroEngine.Platform.pdb'), pdbs.join(', '));
    check(`${id}: symbols of the bundled graphics contract`, pdbs.includes('lib/net10.0/MicroEngine.Graphics.pdb'), pdbs.join(', '));
    check(`${id}: symbols of the bundled 2D graphics`, pdbs.includes('lib/net10.0/MicroEngine.Graphics2D.pdb'), pdbs.join(', '));
    check(`${id}: symbols of the bundled input`, pdbs.includes('lib/net10.0/MicroEngine.Input.pdb'), pdbs.join(', '));
    check(`${id}: symbols of the bundled touch controls`, pdbs.includes('lib/net10.0/MicroEngine.Input.Touch.pdb'), pdbs.join(', '));
    check(`${id}: symbols of the bundled hosting`, pdbs.includes('lib/net10.0/MicroEngine.Hosting.pdb'), pdbs.join(', '));
    check(`${id}: symbols of the bundled content`, pdbs.includes('lib/net10.0/MicroEngine.Content.pdb'), pdbs.join(', '));
    check(`${id}: symbols of the bundled audio`, pdbs.includes('lib/net10.0/MicroEngine.Audio.pdb'), pdbs.join(', '));
    check(`${id}: symbols of the bundled scene world`, pdbs.includes('lib/net10.0/MicroEngine.Scene.pdb'), pdbs.join(', '));
    check(`${id}: symbols of the bundled physics contract`, pdbs.includes('lib/net10.0/MicroEngine.Physics.pdb'), pdbs.join(', '));
    check(`${id}: symbols of the bundled tile physics`, pdbs.includes('lib/net10.0/MicroEngine.Physics.Tiles.pdb'), pdbs.join(', '));
    check(`${id}: symbols of the bundled saves`, pdbs.includes('lib/net10.0/MicroEngine.Saves.pdb'), pdbs.join(', '));
    check(`${id}: symbols of the bundled text`, pdbs.includes('lib/net10.0/MicroEngine.Text.pdb'), pdbs.join(', '));
    check(`${id}: symbols of the bundled achievements`, pdbs.includes('lib/net10.0/MicroEngine.Achievements.pdb'), pdbs.join(', '));
    check(`${id}: symbols of the bundled UI`, pdbs.includes('lib/net10.0/MicroEngine.UI.pdb'), pdbs.join(', '));
  }
}
const templates = path.join(feed, `MicroEngine.Templates.${version}.nupkg`);
const template = !fs.existsSync(templates) ? "" : unzip(templates).find(e => e.name === 'content/MicroEngineGame/MyGame.csproj')?.data.toString('utf8') ?? '';
check('MicroEngine.Templates: the game references this SDK version', template.includes(`<PackageReference Include="MicroEngine.Desktop" Version="${version}" />`));
const tool = unzip(path.join(feed, `MicroEngine.Cli.${version}.nupkg`)).find(e => e.name.endsWith('DotnetToolSettings.xml'))?.data.toString('utf8') ?? '';
check('MicroEngine.Cli: installs the command microengine', /<Command Name="microengine"/.test(tool));
console.log(failed ? `${failed} check(s) failed` : 'all package checks passed');
process.exit(failed ? 1 : 0);
