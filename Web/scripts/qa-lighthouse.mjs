import { spawn } from 'node:child_process';
import { existsSync, mkdirSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import lighthouse from 'lighthouse';
import * as chromeLauncher from 'chrome-launcher';

const WEB_ROOT = process.cwd();
const BASE_URL = process.env.QA_BASE_URL || 'http://127.0.0.1:3020';
const MOCK_URL = process.env.QA_MOCK_URL || 'http://127.0.0.1:5199';
const EXTERNAL = process.env.QA_LIGHTHOUSE_EXTERNAL === '1';
const OUT_DIR = join(WEB_ROOT, 'qa-artifacts', 'lighthouse');
const ROUTES = [
  { name: 'home', path: '/' },
  { name: 'origen', path: '/origen' },
  { name: 'historias', path: '/historias' },
  { name: 'historia', path: '/historias/donde-nace-el-cafe' },
  { name: 'tienda', path: '/tienda' },
  { name: 'producto', path: '/tienda/huila-demo' },
];

const children = [];

function start(command, args, env = {}) {
  const child = spawn(command, args, {
    cwd: WEB_ROOT,
    stdio: 'inherit',
    shell: command !== process.execPath,
    env: { ...process.env, ...env },
  });
  children.push(child);
  return child;
}

async function waitFor(url, timeoutMs = 60_000) {
  const deadline = Date.now() + timeoutMs;
  while (Date.now() < deadline) {
    try {
      const response = await fetch(url);
      if (response.ok) return;
    } catch {
      // Reintentar.
    }
    await new Promise((resolve) => setTimeout(resolve, 400));
  }
  throw new Error(`Timeout esperando ${url}`);
}

async function cleanup() {
  for (const child of children.reverse()) {
    if (!child.killed && child.pid) {
      try {
        if (process.platform === 'win32') {
          spawn('taskkill', ['/pid', String(child.pid), '/T', '/F'], { stdio: 'ignore' });
        } else {
          child.kill('SIGTERM');
        }
      } catch {
        // Ignorar.
      }
    }
  }
}

function findChrome() {
  if (process.env.CHROME_PATH && existsSync(process.env.CHROME_PATH)) {
    return process.env.CHROME_PATH;
  }
  const candidates =
    process.platform === 'win32'
      ? [
          'C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe',
          'C:\\Program Files (x86)\\Google\\Chrome\\Application\\chrome.exe',
          'C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe',
        ]
      : process.platform === 'darwin'
        ? ['/Applications/Google Chrome.app/Contents/MacOS/Google Chrome']
        : ['/usr/bin/google-chrome', '/usr/bin/chromium', '/usr/bin/chromium-browser'];
  return candidates.find((candidate) => existsSync(candidate));
}

function summarize(lhr) {
  const categories = lhr.categories || {};
  const audits = lhr.audits || {};
  const metric = (id) => audits[id]?.displayValue || '-';
  return {
    performance: Math.round((categories.performance?.score ?? 0) * 100),
    accessibility: Math.round((categories.accessibility?.score ?? 0) * 100),
    bestPractices: Math.round((categories['best-practices']?.score ?? 0) * 100),
    seo: Math.round((categories.seo?.score ?? 0) * 100),
    fcp: metric('first-contentful-paint'),
    lcp: metric('largest-contentful-paint'),
    tbt: metric('total-blocking-time'),
    cls: metric('cumulative-layout-shift'),
    si: metric('speed-index'),
    unusedJs: metric('unused-javascript'),
    totalByteWeight: metric('total-byte-weight'),
  };
}

async function main() {
  if (!EXTERNAL) {
    start(process.execPath, ['scripts/qa-mock-api.mjs'], { QA_MOCK_PORT: '5199' });
    await waitFor(`${MOCK_URL}/api/public/v1/site`);
    start('npm', ['run', 'start', '--', '-H', '127.0.0.1', '-p', '3020'], {
      PC_WEB_API_URL: MOCK_URL,
      PC_WEB_PUBLIC_ORIGIN: BASE_URL,
      APP_NAME: 'Grieta Café',
    });
    await waitFor(`${BASE_URL}/api/health`);
  }

  mkdirSync(OUT_DIR, { recursive: true });
  const chromePath = findChrome();
  const chrome = await chromeLauncher.launch({
    chromePath,
    chromeFlags: ['--headless=new', '--disable-gpu', '--no-sandbox', '--hide-scrollbars'],
  });

  const summary = [];
  try {
    for (const route of ROUTES) {
      const result = await lighthouse(`${BASE_URL}${route.path}`, {
        port: chrome.port,
        output: 'json',
        logLevel: 'error',
        onlyCategories: ['performance', 'accessibility', 'best-practices', 'seo'],
        formFactor: 'mobile',
        screenEmulation: { mobile: true, width: 412, height: 823, deviceScaleFactor: 1.75, disabled: false },
        throttlingMethod: 'simulate',
      });
      if (!result || !result.lhr) {
        throw new Error(`Lighthouse no devolvió resultados para ${route.path}`);
      }
      writeFileSync(join(OUT_DIR, `${route.name}.json`), JSON.stringify(result.lhr, null, 2));
      const row = { route: route.path, ...summarize(result.lhr) };
      summary.push(row);
      console.log(
        `[lighthouse] ${route.path} · perf ${row.performance} · a11y ${row.accessibility} · bp ${row.bestPractices} · seo ${row.seo} · LCP ${row.lcp} · CLS ${row.cls} · TBT ${row.tbt}`,
      );
    }
  } finally {
    try {
      await chrome.kill();
    } catch {
      // Ignorar.
    }
  }

  writeFileSync(join(OUT_DIR, 'summary.json'), JSON.stringify(summary, null, 2));
  console.log(`[lighthouse] reportes en ${OUT_DIR}`);
}

try {
  await main();
} finally {
  if (!EXTERNAL) {
    await cleanup();
  }
}
