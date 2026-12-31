// Retakes the screenshots in docs/ with made-up data, in a database that is thrown away afterwards.
//
//   node dev/screenshots.mjs
//
// Needs Chrome, and what the README lists for development.
import { execFileSync, execSync, spawn } from 'node:child_process';
import { once } from 'node:events';
import { mkdtemp, rm } from 'node:fs/promises';
import { createRequire } from 'node:module';
import { tmpdir } from 'node:os';
import { join } from 'node:path';

const root = join(import.meta.dirname, '..');
const client = join(root, 'client');
const project = join(root, 'server', 'Damechat.Server');
const { chromium } = createRequire(join(client, 'package.json'))('playwright-core');

const DESKTOP = { viewport: { width: 1500, height: 850 }, deviceScaleFactor: 1.5 };
const PHONE = { viewport: { width: 400, height: 800 }, deviceScaleFactor: 2, isMobile: true, hasTouch: true };

const folder = await mkdtemp(join(tmpdir(), 'damechat-'));
try {
  // The server's build lists the client's files, so the client has to come first.
  execSync('pnpm build', { cwd: client, stdio: 'inherit' });
  // Not into bin, where a running server would lock the files.
  execFileSync('dotnet', ['build', project, '--output', join(folder, 'build')], { stdio: 'inherit' });

  const server = spawn('dotnet', [join(folder, 'build', 'Damechat.Server.dll')], {
    cwd: project,
    env: {
      ...process.env,
      // Only then does it find the client's files without being published.
      ASPNETCORE_ENVIRONMENT: 'Development',
      ASPNETCORE_URLS: 'http://127.0.0.1:0',
      DatabasePath: join(folder, 'damechat.db'),
    },
    stdio: ['ignore', 'pipe', 'inherit'],
  });
  const exited = once(server, 'exit');
  try {
    const address = await Promise.race([
      addressOf(server),
      exited.then(([code]) => {
        throw new Error(`The server stopped with code ${code}`);
      }),
    ]);
    execFileSync(process.execPath, [join(import.meta.dirname, 'seed.mjs'), address], { stdio: 'inherit' });
    await addModels(address);
    await takeScreenshots(address);
  } finally {
    server.kill();
    await exited;
  }
} finally {
  await rm(folder, { recursive: true, force: true, maxRetries: 10 });
}

/** The server picks a free port, and logs which one when it is ready. */
function addressOf(server) {
  return new Promise((resolve) => {
    let output = '';
    server.stdout.setEncoding('utf8').on('data', (text) => {
      output += text;
      const address = output.match(/Now listening on: (\S+)\s/)?.[1];
      if (address) {
        resolve(address);
      }
    });
  });
}

/** The models that the made-up replies claim to be from. */
async function addModels(address) {
  const { id: connectionId } = await post(address, '/connections', { name: 'Example', baseUrl: 'http://localhost/v1' });
  await post(address, '/model-profiles', { name: 'Slow Thinker', connectionId, model: 'example/slow-thinker' });
  await post(address, '/model-profiles', { name: 'Fast Model', connectionId, model: 'example/fast-model' });
}

async function takeScreenshots(address) {
  const chats = await (await fetch(`${address}/api/chats`)).json();
  const branched = chats.reduce((most, chat) => (chat.branches.length > most.branches.length ? chat : most));

  const browser = await chromium.launch({ channel: 'chrome' });
  try {
    for (const [name, path, screen] of [
      ['chat', `/chats/${branched.id}`, DESKTOP],
      ['chats', '/chats', DESKTOP],
      ['phone', `/chats/${branched.id}`, PHONE],
    ]) {
      const page = await browser.newPage({ ...screen, timezoneId: 'UTC' });
      const failures = [];
      page.on('response', (response) => response.ok() || failures.push(`${response.status()} ${response.url()}`));
      page.on('pageerror', (error) => failures.push(error.stack));
      await page.goto(address + path, { waitUntil: 'networkidle' });
      if (failures.length > 0) {
        throw new Error(`${path} is broken:\n${failures.join('\n')}`);
      }
      await page.screenshot({ path: join(root, 'docs', `${name}.png`) });
      await page.close();
    }
  } finally {
    await browser.close();
  }
}

async function post(address, path, body) {
  const response = await fetch(`${address}/api${path}`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
  });
  if (!response.ok) {
    throw new Error(`${path}: ${response.status} ${await response.text()}`);
  }
  return response.json();
}
