// Page lifetime. Unity scene changes must not reload the engine or initialize Bridge again.
window.brownHoodBridge = (() => {
  let state = 'NotStarted';
  let started = false;
  let loaded = false;
  let notification = 'Pending';

  // The page can receive events before the first Unity scene or the loader promise.
  let platform, names, player, delivered;
  let hiddenLatch = false;
  let disposed = false;
  const current = { pause: false, audio: false, hidden: false };
  const methods = { pause: 'OnPauseStateChanged', audio: 'OnAudioStateChanged', hidden: 'OnPageHidden' };

  function flush() {
    if (!player || !delivered || disposed) return;
    // Apply restrictions before releasing any other reason, including a coalesced boot state.
    for (const restrict of [true, false]) {
      for (const key of ['pause', 'hidden', 'audio']) {
        const value = current[key];
        if (delivered[key] === value || (key === 'audio' ? !value : value) !== restrict) continue;
        player.SendMessage('PlaygamaBridge', methods[key], String(value));
        delivered[key] = value;
      }
    }
  }

  function change(key, value) {
    if (disposed || typeof value !== 'boolean' || value === current[key]) return;
    current[key] = value;
    if (key === 'hidden' && value) hiddenLatch = true;
    flush();
  }

  const onPause = value => change('pause', value);
  const onAudio = value => change('audio', value);
  const onVisibility = () => change('hidden', document.hidden);
  const onPageHide = event => { if (!event.persisted) dispose(); };

  function subscribe(sdk) {
    platform = sdk.platform;
    names = sdk.EVENT_NAME;
    // The JS SDK exposes an initial pause value even though the Unity binding has no getter.
    onPause(platform.isPaused);
    onAudio(platform.isAudioEnabled);
    onVisibility();
    platform.on(names.PAUSE_STATE_CHANGED, onPause);
    platform.on(names.AUDIO_STATE_CHANGED, onAudio);
    document.addEventListener('visibilitychange', onVisibility);
    window.addEventListener('pagehide', onPageHide);
    window.getIsPlatformAudioEnabled = () => String(current.audio);
  }

  function connect() {
    // Unity reads these values synchronously in BeforeSceneLoad. Only send later changes.
    if (!delivered) delivered = { ...current };
    return (current.pause ? 1 : 0) | (current.hidden ? 2 : 0);
  }

  function consumeHidden() {
    const blocked = hiddenLatch || current.hidden;
    hiddenLatch = false;
    return blocked;
  }

  function dispose() {
    if (disposed) return;
    disposed = true;
    player = null;
    if (!platform) return;
    platform.off(names.PAUSE_STATE_CHANGED, onPause);
    platform.off(names.AUDIO_STATE_CHANGED, onAudio);
    document.removeEventListener('visibilitychange', onVisibility);
    window.removeEventListener('pagehide', onPageHide);
    platform = null;
  }

  function fail(reason) {
    dispose();
    const loader = document.getElementById('loading');
    loader.hidden = false;
    loader.textContent = reason + ' Please reload the page.';
    console.error(reason);
  }

  function canNotify() {
    return state === 'Ready' && loaded && notification === 'Pending' &&
      !disposed && !current.pause && !document.hidden && document.getElementById('loading').hidden;
  }

  // Implement only the window bindings used by the official Unity 2.5.0 plugin.
  function bind(sdk) {
    window.getPlatformId = () => sdk.platform.id || 'unknown';
    window.getPlatformLanguage = () => sdk.platform.language || 'en';
    window.getDeviceType = () => sdk.device.type || 'unknown';
    window.getIsPlatformExternalLinksAllowed = () => String(!!sdk.platform.isExternalLinksAllowed);
    // The vendor component reads its initial state in Awake. It never requests an ad here.
    window.getInterstitialState = () => sdk.advertisement.interstitialState || '';
    // MultiplayerModule.Update checks room membership even in a single-player build.
    // Do not request identifiers, room details or player lists for that check.
    window.getMultiplayerSnapshot = () => JSON.stringify({ isInRoom: sdk.multiplayer.isInRoom });
    window.sendMessageToPlatform = async message => {
      if (message !== 'game_ready' || !canNotify()) return;
      notification = 'Sending';
      try {
        await sdk.platform.sendMessage(message);
        notification = 'Sent';
      } catch {
        notification = 'Failed';
        console.error('Platform did not confirm GameReady.');
      }
    };
  }

  async function start(config, loaderUrl) {
    if (state !== 'NotStarted') return;
    const sdk = window.bridge;
    if (!sdk || typeof sdk.initialize !== 'function') {
      state = 'Unavailable';
      fail('Platform SDK unavailable.');
      return;
    }
    state = 'Initializing';
    let timer;
    try {
      sdk.engine = 'unity';
      sdk.gameVersion = config.productVersion;
      const timeout = new Promise((_, reject) => {
        timer = setTimeout(() => reject(new Error('Timeout')), 20000);
      });
      await Promise.race([sdk.initialize(), timeout]);
      if (!sdk.isInitialized) throw new Error('Not initialized');
      subscribe(sdk);
      bind(sdk);
      sdk.setGameLoadingProgress(0);
      state = 'Ready';
    } catch {
      state = 'Failed';
      fail('Platform initialization failed.');
      return;
    } finally {
      clearTimeout(timer);
    }

    const loader = document.createElement('script');
    loader.src = loaderUrl;
    loader.onerror = () => fail('Game loader unavailable.');
    loader.onload = async () => {
      loader.onload = loader.onerror = null;
      if (started || disposed) return;
      started = true;
      try {
        const instance = await startGame(config, value => sdk.setGameLoadingProgress(Math.min(99, value * 100)));
        if (disposed) return;
        player = instance;
        flush();
        sdk.setGameLoadingProgress(100);
        loaded = true;
      } catch {
        fail('Game loading failed.');
      }
    };
    document.body.appendChild(loader);
  }

  return { start, connect, consumeHidden, dispose, canNotify, get state() { return state; }, get notification() { return notification; } };
})();
