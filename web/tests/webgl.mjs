// The browser tier-1 device (sdl-gpu in a page: WebGL 2, ADR 0086) against desktop sdl-gpu, in the installed Chrome
// and Firefox through puppeteer-core:
//
//   node web/tests/webgl.mjs --package DIR --script NAME --desktop DIR [--graphics NAME] [--out DIR] [--browsers chrome,firefox] [--headed]
//
// --package  a development web package (microengine package web --dev), served here on a free local port
// --script   one of the package's input scripts (scripts/NAME)
// --desktop  the captures of the same script on desktop (the game run with --graphics NAME --script ... --captures DIR,
//            in a 1280 x 720 window: the page is that size too)
// --graphics the device both run on (default sdl-gpu; sdl-renderer gives the default device's baseline)
// --out      where each browser's captures go (default dist/webgl-check/captures), in <browser>-<graphics>/
//
// Per browser it reports the WebGL renderer, the time from loading the page to the script's end, whether the run reaches
// its quit without uncaught page errors, and each capture against the desktop one with captures.mjs's fingerprint (mean colour
// of a 32 x 18 grid, tolerance 3 of 255): identical pixels, within the tolerance, or a named cell beyond it. Exits 1
// when a run fails or a capture is missing; differences beyond the tolerance are listed for review, because another
// GPU (or a software rasterizer in a headless browser) rounds filtering and blending differently.
import fs from 'node:fs';
import http from 'node:http';
import path from 'node:path';
import puppeteer from 'puppeteer-core';
import { summarise, tolerance } from './captures.mjs';

const args = process.argv.slice(2);
const option = (name, fallback) => { const i = args.indexOf(name); return i >= 0 ? args[i + 1] : fallback; };
const packageDir = path.resolve(option('--package') ?? '');
const script = option('--script');
const desktop = path.resolve(option('--desktop') ?? '');
const out = path.resolve(option('--out', 'dist/webgl-check/captures'));
const browsers = option('--browsers', 'chrome,firefox').split(',');
const headed = args.includes('--headed');
const graphics = option('--graphics', 'sdl-gpu');
if (!fs.existsSync(path.join(packageDir, 'index.html')) || !script || !fs.existsSync(desktop))
  throw new Error('usage: node web/tests/webgl.mjs --package DIR --script NAME --desktop DIR [--out DIR] [--browsers chrome,firefox] [--headed]');

const executables = {
  chrome: [process.env.CHROME_PATH, 'C:/Program Files/Google/Chrome/Application/chrome.exe', '/usr/bin/google-chrome', '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome'],
  firefox: [process.env.FIREFOX_PATH, 'C:/Program Files/Mozilla Firefox/firefox.exe', '/usr/bin/firefox', '/Applications/Firefox.app/Contents/MacOS/firefox'],
};
const types = { '.html': 'text/html', '.js': 'text/javascript', '.mjs': 'text/javascript', '.json': 'application/json', '.wasm': 'application/wasm', '.css': 'text/css', '.png': 'image/png' };
const server = http.createServer((request, response) => {
  const file = path.join(packageDir, decodeURIComponent(new URL(request.url, 'http://localhost').pathname).replace(/\/$/, '/index.html'));
  if (!file.startsWith(packageDir) || !fs.existsSync(file) || fs.statSync(file).isDirectory()) { response.writeHead(404).end(); return; }
  response.writeHead(200, { 'Content-Type': types[path.extname(file)] ?? 'application/octet-stream' });
  fs.createReadStream(file).pipe(response);
});
await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));
const base = `http://127.0.0.1:${server.address().port}`;

const reference = Object.fromEntries(fs.readdirSync(desktop).filter(f => f.endsWith('.png')).map(f => [f, summarise(path.join(desktop, f))]));
let failures = 0;
const sleep = ms => new Promise(resolve => setTimeout(resolve, ms));

for (const name of browsers) {
  const executablePath = executables[name].find(p => p && fs.existsSync(p));
  if (!executablePath) { console.log(`SKIP ${name}: not installed`); continue; }
  const browser = await puppeteer.launch(name === 'chrome'
    ? { browser: 'chrome', executablePath, headless: !headed, args: ['--no-first-run', '--window-size=1280,800'], timeout: 90_000 }
    : { browser: 'firefox', executablePath, headless: !headed, args: ['--width=1280', '--height=800'], timeout: 90_000 });
  try {
    const page = await browser.newPage();
    await page.setViewport({ width: 1280, height: 720 });
    const errors = [];
    page.on('pageerror', e => errors.push(e.message));
    const loading = Date.now();
    await page.goto(`${base}/?${new URLSearchParams({ graphics, script, autostart: '1' })}`);
    let state = '';
    for (let waited = 0; waited < 900_000; waited += 250) {
      state = await page.evaluate(() => window.microengine?.state ?? '');
      if (state === 'ended' || state === 'failed') break;
      await sleep(250);
    }
    const seconds = ((Date.now() - loading) / 1000).toFixed(1);
    const renderer = await page.evaluate(() => {
      const gl = document.getElementById('canvas').getContext('webgl2');
      const info = gl?.getExtension('WEBGL_debug_renderer_info');
      return gl ? (info ? gl.getParameter(info.UNMASKED_RENDERER_WEBGL) : gl.getParameter(gl.RENDERER)) : 'no WebGL 2';
    });
    const captures = await page.evaluate(() => window.microengine.captures());
    const dir = path.join(out, `${name}-${graphics}`);
    fs.rmSync(dir, { recursive: true, force: true });
    fs.mkdirSync(dir, { recursive: true });
    for (const capture of captures) fs.writeFileSync(path.join(dir, capture), Buffer.from(await page.evaluate(n => window.microengine.capture(n), capture), 'base64'));
    const ran = state === 'ended' && errors.length === 0;
    if (!ran) failures++;
    console.log(`${ran ? 'PASS' : 'FAIL'} ${name}: ${script} on ${graphics} ${state} in ${seconds} s, ${captures.length} captures, WebGL renderer "${renderer}"${errors.length ? `; ${errors[0]}` : ''}`);
    let identical = 0, within = 0;
    const beyond = [];
    for (const capture of Object.keys(reference)) {
      const file = path.join(dir, capture);
      if (!fs.existsSync(file)) { failures++; console.log(`FAIL ${name}: ${capture} missing`); continue; }
      const got = summarise(file), want = reference[capture];
      if (got.size.join('x') !== want.size.join('x')) { failures++; console.log(`FAIL ${name}: ${capture} is ${got.size.join('x')}, desktop ${want.size.join('x')}`); continue; }
      if (got.pixels === want.pixels) { identical++; continue; }
      const [a, b] = [Buffer.from(got.grid, 'base64'), Buffer.from(want.grid, 'base64')];
      let worst = 0, cell = 0;
      for (let i = 0; i < a.length; i++) if (Math.abs(a[i] - b[i]) > worst) { worst = Math.abs(a[i] - b[i]); cell = Math.floor(i / 3); }
      if (worst <= tolerance) within++;
      else beyond.push(`${capture} (cell ${cell % 32},${Math.floor(cell / 32)} moved by ${worst})`);
    }
    console.log(`     ${name}: ${identical} identical, ${within} within the tolerance, ${beyond.length} beyond it, of ${Object.keys(reference).length}`);
    for (const b of beyond) console.log(`     beyond: ${b}`);
  } finally {
    await browser.close();
  }
}
server.close();
process.exit(failures ? 1 : 0);
