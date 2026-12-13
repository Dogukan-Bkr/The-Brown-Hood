// Run with node --test Tools/Testing/BridgeCoreTests.cjs. No SDK or network access.
const { test } = require('node:test');
const assert = require('node:assert/strict');
const vm = require('node:vm');
const fs = require('node:fs');
const path = require('node:path');
const script = fs.readFileSync(path.resolve(__dirname,
  '../../Assets/WebGLTemplates/BrownHoodResponsive/bridge-core.js'), 'utf8');

function bus() {
  const items = [];
  return {
    on: (name, fn) => items.push([name, fn]),
    off(name, fn) {
      const index = items.findIndex(([n, f]) => name === n && fn === f);
      if (index >= 0) items.splice(index, 1);
    },
    emit(name, value) {
      for (const [n, fn] of [...items]) if (n === name) fn(value);
    },
    count: () => items.length
  };
}

function page() {
  const events = bus(), dom = bus(), sent = [];
  const listener = { addEventListener: dom.on, removeEventListener: dom.off };
  const loading = { hidden: false };
  const calls = [], loaders = [], timers = new Map();
  const sdk = {
    EVENT_NAME: { PAUSE_STATE_CHANGED: 'pause_state_changed', AUDIO_STATE_CHANGED: 'audio_state_changed' },
    platform: { ...events, isPaused: false, isAudioEnabled: true, id: 'mock', language: 'tr', sendMessage: name => calls.push(name) },
    device: { type: 'mobile' },
    initialize() { calls.push('initialize'); this.isInitialized = true; return Promise.resolve(); },
    setGameLoadingProgress(value) { calls.push(value); }
  };
  const window = { bridge: sdk, ...listener };
  const document = { ...listener,
    hidden: false, getElementById: () => loading, createElement: () => ({}),
    body: { appendChild: loader => loaders.push(loader) }
  };
  vm.runInNewContext(script, {
    window, document, console: { error() {} },
    setTimeout(fn, ms) { timers.set(ms, fn); return ms; },
    clearTimeout(id) { timers.delete(id); },
    async startGame(config, progress) { calls.push('Unity'); progress(1); loading.hidden = true; return { SendMessage: (...args) => sent.push(args) }; }
  });
  const core = window.brownHoodBridge;
  const start = () => core.start({ productVersion: 'test' }, 'Build/Web.loader.js');
  const notify = () => window.sendMessageToPlatform('game_ready');
  return { events, dom, sent, sdk, calls, window, document, loaders, timers, loading, core, start, notify };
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
  delete p.sdk.platform.id;
  delete p.sdk.platform.language;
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

test('host subscriptions start once after successful initialization', async () => {
  const p = page();
  assert.equal(p.window.getIsPlatformAudioEnabled, undefined);
  await Promise.all([p.start(), p.start()]);
  assert.equal(p.events.count(), 2);
  assert.equal(p.window.getIsPlatformAudioEnabled(), 'true');
});

test('initial JS pause and mute are readable before the Unity loader', async () => {
  const p = page();
  p.sdk.platform.isAudioEnabled = false;
  p.sdk.platform.isPaused = true;
  await p.start();
  assert.equal(p.core.connect(), 1);
  assert.equal(p.window.getIsPlatformAudioEnabled(), 'false');
  await p.loaders[0].onload();
  assert.deepEqual(p.sent, []);
  assert.equal(p.core.canNotify(), false);
});

test('early callbacks collapse to the last valid state before Awake', async () => {
  const p = page();
  await p.start();
  p.events.emit('audio_state_changed', false);
  p.events.emit('pause_state_changed', true);
  p.events.emit('pause_state_changed', false);
  p.events.emit('audio_state_changed', 'true');
  assert.equal(p.core.connect(), 0);
  assert.equal(p.window.getIsPlatformAudioEnabled(), 'false');
  await p.loaders[0].onload();
  assert.deepEqual(p.sent, []);
});

test('callbacks between BeforeSceneLoad and loader completion reach the existing vendor object', async () => {
  const p = page();
  await p.start();
  p.core.connect();
  p.events.emit('pause_state_changed', true);
  p.events.emit('audio_state_changed', false);
  assert.deepEqual(p.sent, []);
  await p.loaders[0].onload();
  assert.deepEqual(p.sent, [
    ['PlaygamaBridge', 'OnPauseStateChanged', 'true'],
    ['PlaygamaBridge', 'OnAudioStateChanged', 'false']
  ]);
});

test('repeated pause and malformed data cannot resume or unmute', async () => {
  const p = page();
  await p.start();
  await p.loaders[0].onload();
  p.core.connect();
  for (const value of [true, true, 0, null, 'false', undefined, {}])
    p.events.emit('pause_state_changed', value);
  for (const value of [false, false, 1, 'true', 'enabled', null])
    p.events.emit('audio_state_changed', value);
  assert.equal(p.sent.length, 2);
  assert.equal(p.core.canNotify(), false);
  assert.equal(p.window.getIsPlatformAudioEnabled(), 'false');
});

test('hidden then visible without a single frame retains an input reset', async () => {
  const p = page();
  await p.start();
  p.core.connect();
  await p.loaders[0].onload();
  p.document.hidden = true;
  p.dom.emit('visibilitychange');
  p.document.hidden = false;
  p.dom.emit('visibilitychange');
  assert.equal(p.core.consumeHidden(), true);
  assert.equal(p.core.consumeHidden(), false);
  assert.deepEqual(p.sent.map(s => s.slice(1)), [['OnPageHidden', 'true'], ['OnPageHidden', 'false']]);
});

test('host resume with hidden page cannot send another GameReady', async () => {
  const p = page();
  await p.start();
  p.core.connect();
  await p.loaders[0].onload();
  await p.notify();
  p.events.emit('pause_state_changed', true);
  p.document.hidden = true;
  p.dom.emit('visibilitychange');
  p.events.emit('pause_state_changed', false);
  p.document.hidden = false;
  p.dom.emit('visibilitychange');
  await p.notify();
  await p.start();
  for (const name of ['Unity', 'initialize', 'game_ready'])
    assert.equal(p.calls.filter(c => c === name).length, 1);
});

test('restorable page retains listeners and final disposal releases them', async () => {
  const p = page();
  await p.start();
  await p.loaders[0].onload();
  p.core.connect();
  p.dom.emit('pagehide', { persisted: true });
  assert.equal(p.events.count(), 2);
  p.dom.emit('pagehide', { persisted: false });
  p.core.dispose();
  p.events.emit('pause_state_changed', true);
  assert.equal(p.events.count(), 0);
  assert.equal(p.dom.count(), 0);
  assert.equal(p.core.canNotify(), false);
  assert.deepEqual(p.sent, []);
});

test('failed player load releases the SDK event handlers', async () => {
  const p = page();
  await p.start();
  p.loaders[0].onerror();
  assert.equal(p.events.count(), 0);
  assert.equal(p.dom.count(), 0);
  assert.equal(p.core.canNotify(), false);
});
