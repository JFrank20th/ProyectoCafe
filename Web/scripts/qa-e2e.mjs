import { spawn } from 'node:child_process';

/**
 * Orquesta QA E2E contra un build de produccion:
 * 1) levanta la API falsa local, 2) compila Next con esa API, 3) inicia
 * `next start`, 4) ejecuta Playwright con el servidor externo ya listo.
 */
const WEB_ROOT = process.cwd();
const MOCK_URL = 'http://127.0.0.1:5199';
const WEB_URL = 'http://127.0.0.1:3020';
const children = [];

function run(command, args, options = {}) {
  return new Promise((resolve, reject) => {
    const child = spawn(command, args, {
      cwd: WEB_ROOT,
      stdio: 'inherit',
      shell: command !== process.execPath,
      ...options,
    });
    children.push(child);
    child.on('error', reject);
    child.on('exit', (code) => {
      if (code === 0) resolve();
      else reject(new Error(`${command} ${args.join(' ')} terminó con código ${code}`));
    });
  });
}

function start(command, args, env) {
  const child = spawn(command, args, {
    cwd: WEB_ROOT,
    stdio: 'inherit',
    shell: command !== process.execPath,
    env: { ...process.env, ...env },
  });
  children.push(child);
  return child;
}

async function waitFor(url, timeoutMs = 120_000) {
  const deadline = Date.now() + timeoutMs;
  while (Date.now() < deadline) {
    try {
      const response = await fetch(url);
      if (response.ok) return;
    } catch {
      // Reintentar hasta que el servidor arranque.
    }
    await new Promise((resolve) => setTimeout(resolve, 500));
  }
  throw new Error(`Timeout esperando ${url}`);
}

async function cleanup() {
  for (const child of children.reverse()) {
    if (!child.killed) {
      try {
        if (process.platform === 'win32' && child.pid) {
          spawn('taskkill', ['/pid', String(child.pid), '/T', '/F'], { stdio: 'ignore' });
        } else {
          child.kill('SIGTERM');
        }
      } catch {
        // Ignorar errores de limpieza.
      }
    }
  }
}

try {
  start(process.execPath, ['scripts/qa-mock-api.mjs'], { QA_MOCK_PORT: '5199' });
  await waitFor(`${MOCK_URL}/api/public/v1/site`);

  await run('npm', ['run', 'build'], {
    env: {
      ...process.env,
      PC_WEB_API_URL: MOCK_URL,
      PC_WEB_PUBLIC_ORIGIN: WEB_URL,
      APP_NAME: 'Grieta Café',
    },
  });

  start('npm', ['run', 'start', '--', '-H', '127.0.0.1', '-p', '3020'], {
    PC_WEB_API_URL: MOCK_URL,
    PC_WEB_PUBLIC_ORIGIN: WEB_URL,
    APP_NAME: 'Grieta Café',
  });
  await waitFor(`${WEB_URL}/api/health`);

  await run('npx', ['playwright', 'test'], {
    env: {
      ...process.env,
      QA_TARGET_URL: WEB_URL,
      QA_EXPECT_HSTS: '1',
    },
  });

  await run(process.execPath, ['scripts/qa-lighthouse.mjs'], {
    env: {
      ...process.env,
      QA_LIGHTHOUSE_EXTERNAL: '1',
      QA_BASE_URL: WEB_URL,
      QA_MOCK_URL: MOCK_URL,
    },
  });
} finally {
  await cleanup();
}
