// Page lifetime. Unity scene changes must not reload the engine or initialize Bridge again.
window.brownHoodBridge = (() => {
  let state = 'NotStarted';
  let started = false;
  let loaded = false;
  let notification = 'Pending';

  function fail(reason) {
    const loader = document.getElementById('loading');
    loader.hidden = false;
    loader.textContent = reason + ' Please reload the page.';
    console.error(reason);
  }

  function canNotify() {
    return state === 'Ready' && loaded && notification === 'Pending' &&
      !document.hidden && document.getElementById('loading').hidden;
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
      if (started) return;
      started = true;
      try {
        await startGame(config, value => sdk.setGameLoadingProgress(Math.min(99, value * 100)));
        sdk.setGameLoadingProgress(100);
        loaded = true;
      } catch {
        fail('Game loading failed.');
      }
    };
    document.body.appendChild(loader);
  }

  return { start, canNotify, get state() { return state; }, get notification() { return notification; } };
})();
