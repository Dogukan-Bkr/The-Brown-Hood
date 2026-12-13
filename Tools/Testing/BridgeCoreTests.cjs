// Run with node --test Tools/Testing/BridgeCoreTests.cjs. No SDK or network access.
const { test } = require('node:test');
const assert = require('node:assert/strict');
const vm = require('node:vm');
const fs = require('node:fs');
const path = require('node:path');
const script = fs.readFileSync(path.resolve(__dirname,
  '../../Assets/WebGLTemplates/BrownHoodResponsive/bridge-core.js'), 'utf8');

function page() {
  const loading = { hidden: false };
  const calls = [], loaders = [], timers = new Map();
  const sdk = {
    platform: { id: 'mock', language: 'tr', sendMessage: name => calls.push(name) },
    device: { type: 'mobile' },
    initialize() { calls.push('initialize'); this.isInitialized = true; return Promise.resolve(); },
    setGameLoadingProgress(value) { calls.push(value); }
  };
  const window = { bridge: sdk };
  const document = {
    hidden: false, getElementById: () => loading, createElement: () => ({}),
    body: { appendChild: loader => loaders.push(loader) }
  };
  vm.runInNewContext(script, {
    window, document, console: { error() {} },
    setTimeout(fn, ms) { timers.set(ms, fn); return ms; },
    clearTimeout(id) { timers.delete(id); },
    async startGame(config, progress) { calls.push('Unity'); progress(1); loading.hidden = true; }
  });
  const core = window.brownHoodBridge;
  const start = () => core.start({ productVersion: 'test' }, 'Build/Web.loader.js');
  const notify = () => window.sendMessageToPlatform('game_ready');
  return { sdk, calls, window, document, loaders, timers, loading, core, start, notify };
}

test('only one initialization starts, including concurrent calls', async () => {
  const p = page();
  assert.equal(p.core.state, 'NotStarted');
  await Promise.all([p.start(), p.start()]);
  assert.deepEqual(p.calls, ['initialize', 0]);
  assert.equal(p.loaders.length, 1);
});

test('successful SDK initialization precedes the Unity loader', async () => {
  const p = page();
  await p.start();
  assert.equal(p.core.state, 'Ready');
  assert.equal(p.loaders[0].src, 'Build/Web.loader.js');
  await p.loaders[0].onload();
  assert.deepEqual(p.calls, ['initialize', 0, 'Unity', 99, 100]);
});

test('rejected initialization never loads Unity or sends readiness', async () => {
  const p = page();
  p.sdk.initialize = () => Promise.reject(new Error('offline'));
  await p.start();
  assert.equal(p.core.state, 'Failed');
  assert.equal(p.core.canNotify(), false);
  assert.equal(p.loaders.length, 0);
  assert.match(p.loading.textContent, /failed/);
});

test('duplicate initialization completion and loader callbacks cannot create two players', async () => {
  const p = page();
  p.sdk.initialize = () => ({ then(resolve) { p.sdk.isInitialized = true; resolve(); resolve(); } });
  await p.start();
  assert.equal(p.loaders.length, 1);
  const loaded = p.loaders[0].onload;
  await Promise.all([loaded(), loaded()]);
  assert.equal(p.calls.filter(c => c === 'Unity').length, 1);
});

test('no platform reads or messages while initialization is pending', async () => {
  const p = page();
  let release;
  p.sdk.initialize = () => new Promise(resolve => { release = resolve; });
  const pending = p.start();
  assert.equal(p.core.state, 'Initializing');
  assert.equal(p.window.getPlatformId, undefined);
  assert.equal(p.window.sendMessageToPlatform, undefined);
  assert.deepEqual(p.calls, []);
  p.sdk.isInitialized = true;
  release();
  await pending;
});

test('GameReady waits for Unity, loader removal, visibility and explicit interactive signal', async () => {
  const p = page();
  await p.start();
  await p.notify();
  await p.loaders[0].onload();
  p.document.hidden = true;
  await p.notify();
  p.document.hidden = false;
  p.loading.hidden = false;
  await p.notify();
  p.loading.hidden = true;
  assert.ok(!p.calls.includes('game_ready'));
  await p.notify();
  assert.equal(p.core.notification, 'Sent');
});

test('GameReady is latched even while the previous notification is in flight', async () => {
  const p = page();
  await p.start();
  await p.loaders[0].onload();
  await Promise.all([p.notify(), p.notify()]);
  assert.equal(p.calls.filter(c => c === 'game_ready').length, 1);
});

test('a menu revisit on the same page cannot start a second session', async () => {
  const p = page();
  await p.start();
  await p.loaders[0].onload();
  await p.notify();
  await p.start();
  await p.notify();
  assert.deepEqual(p.calls, ['initialize', 0, 'Unity', 99, 100, 'game_ready']);
});

test('missing SDK remains unavailable and the player gets a recovery message', async () => {
  const p = page();
  delete p.window.bridge;
  await p.start();
  assert.equal(p.core.state, 'Unavailable');
  assert.equal(p.loaders.length, 0);
  assert.match(p.loading.textContent, /reload/);
});

test('unsupported host retains the official mock identity', async () => {
  const p = page();
  await p.start();
  assert.equal(p.window.getPlatformId(), 'mock');
  assert.equal(p.window.getDeviceType(), 'mobile');
  assert.equal(p.window.getPlatformLanguage(), 'tr');
  assert.equal(p.window.getIsPlatformExternalLinksAllowed(), 'false');
});

test('missing information falls back without creating user data', async () => {
  const p = page();
  p.sdk.platform = {};
  p.sdk.device = {};
  await p.start();
  assert.equal(p.window.getPlatformId(), 'unknown');
  assert.equal(p.window.getPlatformLanguage(), 'en');
  assert.equal(p.window.getDeviceType(), 'unknown');
});

test('timer and loader callbacks are released after startup', async () => {
  const p = page();
  await p.start();
  assert.equal(p.timers.size, 0);
  const loader = p.loaders[0];
  await loader.onload();
  assert.equal(loader.onload, null);
  assert.equal(loader.onerror, null);
});

test('timeout stays terminal even if initialization resolves late', async () => {
  const p = page();
  let release;
  p.sdk.initialize = () => new Promise(resolve => { release = resolve; });
  const pending = p.start();
  p.timers.get(20000)();
  await pending;
  release();
  await p.start();
  assert.equal(p.core.state, 'Failed');
  assert.equal(p.timers.size, 0);
  assert.equal(p.loaders.length, 0);
});

test('a resolved promise alone is insufficient without SDK initialization', async () => {
  const p = page();
  p.sdk.initialize = () => Promise.resolve();
  await p.start();
  assert.equal(p.core.state, 'Failed');
  assert.equal(p.core.canNotify(), false);
});

test('rejection from the host does not produce a false confirmation or retry', async () => {
  const p = page();
  p.sdk.platform.sendMessage = name => { p.calls.push(name); return Promise.reject(); };
  await p.start();
  await p.loaders[0].onload();
  await p.notify();
  await p.notify();
  assert.equal(p.core.notification, 'Failed');
  assert.equal(p.calls.filter(c => c === 'game_ready').length, 1);
});

test('Unity SDK startup can poll state without ad requests or player identifiers', async () => {
  const p = page();
  p.sdk.multiplayer = { isInRoom: false, get playerId() { throw Error('Unexpected player read'); } };
  p.sdk.advertisement = { interstitialState: 'closed' };
  await p.start();
  assert.equal(p.window.getInterstitialState(), 'closed');
  assert.deepEqual(JSON.parse(p.window.getMultiplayerSnapshot()), { isInRoom: false });
  assert.deepEqual(p.calls, ['initialize', 0]);
});
