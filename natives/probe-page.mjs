// Runs a built browser probe of the native validation (natives/README.md, `natives verify --gates browser-page`) in a
// browser page: serves the folder on 127.0.0.1, opens it in headless Chrome, and prints what the program wrote to the
// console until it reports its exit. Uses the puppeteer-core of web/tests (npm ci --prefix web/tests); Chrome is
// CHROME_PATH or its default install folder.
//   node natives/probe-page.mjs <published wwwroot>
import fs from 'node:fs';
import http from 'node:http';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';

const repo = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const root = path.resolve(process.argv[2] ?? '');
if (!fs.existsSync(path.join(root, 'index.html'))) { console.error(`error: no index.html in ${root}.`); process.exit(2); }
const puppeteer = createRequire(path.join(repo, 'web/tests/package.json'))('puppeteer-core');
const executablePath = [process.env.CHROME_PATH, 'C:/Program Files/Google/Chrome/Application/chrome.exe', '/usr/bin/google-chrome',
  '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome'].find(p => p && fs.existsSync(p));
if (!executablePath) { console.error('error: Chrome not found; set CHROME_PATH.'); process.exit(2); }

const types = { '.html': 'text/html', '.js': 'text/javascript', '.mjs': 'text/javascript', '.json': 'application/json', '.wasm': 'application/wasm' };
const server = http.createServer((request, response) => {
  const file = path.join(root, decodeURIComponent(new URL(request.url, 'http://localhost').pathname));
  if (!file.startsWith(root) || !fs.existsSync(file) || fs.statSync(file).isDirectory()) { response.writeHead(404).end(); return; }
  response.writeHead(200, { 'Content-Type': types[path.extname(file)] ?? 'application/octet-stream' });
  fs.createReadStream(file).pipe(response);
});
await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));

const browser = await puppeteer.launch({ browser: 'chrome', executablePath, headless: true, args: ['--no-first-run', '--no-sandbox'] });
let exit = 1;
try {
  const page = await browser.newPage();
  const finished = new Promise((resolve, reject) => {
    page.on('console', message => {
      const text = message.text();
      console.log(text);
      const match = /^probe exit (-?\d+)$/.exec(text);
      if (match) resolve(Number(match[1]));
    });
    page.on('pageerror', error => reject(error));
    setTimeout(() => reject(new Error('the program did not report its exit within 120 s.')), 120_000);
  });
  await page.goto(`http://127.0.0.1:${server.address().port}/index.html`);
  exit = await finished;
  console.log(`browser ${await browser.version()}`);
} catch (error) {
  console.error(`error: ${error.message}`);
} finally {
  await browser.close();
  server.close();
}
process.exit(exit);
