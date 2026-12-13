function startGame(config) {
  const get = id => document.getElementById(id);
  const canvas = get('unity-canvas');
  const game = get('game');
  const stage = get('stage');
  const focus = () => canvas.focus({ preventScroll: true });
  const full = get('fullscreen');
  const touch = get('touch');
  const keys = get('keys');
  const guide = get('guide');
  let player;
  let chosen = false;

  // Preserve the shipped 960 x 600 camera framing, including inside an iframe.
  function fit() {
    const scale = Math.min(stage.clientWidth / 8, stage.clientHeight / 5);
    if (scale <= 0) return;
    const pixels = Math.max(1, Math.min(240, Math.round(scale * Math.min(2, window.devicePixelRatio || 1))));
    canvas.style.width = scale * 8 + 'px';
    canvas.style.height = scale * 5 + 'px';
    if (canvas.width !== pixels * 8) canvas.width = pixels * 8;
    if (canvas.height !== pixels * 5) canvas.height = pixels * 5;
  }

  function controls(visible) {
    const mode = visible ? 'on' : 'off';
    if (canvas.dataset.touch === mode) return;
    canvas.dataset.touch = mode;
    touch.setAttribute('aria-pressed', String(visible));
    if (player && canvas.dataset.gameplay === 'on')
      player.SendMessage('Canvas', 'SetTouchControlsVisible', visible ? 1 : 0);
  }

  function showKeys(open) {
    guide.hidden = !open;
    keys.setAttribute('aria-expanded', String(open));
  }

  // Avoid writing layout during observer delivery when a host changes iframe size.
  let pending = false;
  function scheduleFit() {
    if (pending) return;
    pending = true;
    requestAnimationFrame(() => {
      pending = false;
      fit();
    });
  }

  fit();
  new ResizeObserver(scheduleFit).observe(stage);
  window.addEventListener('resize', scheduleFit);
  window.visualViewport?.addEventListener('resize', scheduleFit);
  controls(navigator.maxTouchPoints > 0 || matchMedia('(any-pointer: coarse)').matches);
  canvas.addEventListener('pointerdown', event => {
    if (!chosen && event.pointerType === 'touch') controls(true);
    showKeys(false);
    focus();
  });
  touch.onclick = () => {
    chosen = true;
    controls(canvas.dataset.touch !== 'on');
    focus();
  };
  keys.onclick = () => { showKeys(guide.hidden); focus(); };
  window.addEventListener('keydown', event => {
    if (event.target !== canvas) return;
    if (event.code === 'Escape') showKeys(false);
    if (event.code === 'Space' || event.code.startsWith('Arrow')) event.preventDefault();
  });
  // Fullscreen the wrapper so letterboxing, safe insets and the exit button remain available.
  full.disabled = !document.fullscreenEnabled || !game.requestFullscreen;
  full.onclick = async () => {
    try {
      if (document.fullscreenElement) await document.exitFullscreen();
      else await game.requestFullscreen();
    } catch {
      full.disabled = !document.fullscreenElement;
      full.title = 'Full screen unavailable';
    }
    focus();
  };
  document.addEventListener('fullscreenchange', () => {
    full.title = document.fullscreenElement ? 'Exit full screen' : 'Full screen';
    full.setAttribute('aria-label', full.title);
    scheduleFit();
    focus();
  });

  createUnityInstance(canvas, config, value => {
    get('loading').querySelector('progress').value = value;
  }).then(instance => {
    player = instance;
    get('loading').hidden = true;
    fit();
    if (window.parent === window) focus();
  }).catch(error => {
    get('loading').textContent = 'Unable to load. Please reload the game.';
    console.error(error);
  });
}
