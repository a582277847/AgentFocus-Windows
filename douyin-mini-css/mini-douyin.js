(() => {
  const MAX_MINI_WIDTH = 560;
  const CUSTOM_TITLE = '正在努力工作... (编译中)';
  // Minimalist dark dev-console icon with an abstract cyan/purple orbit + terminal spark
  const CUSTOM_FAVICON_SVG =
    'data:image/svg+xml,' +
    encodeURIComponent(
      `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 64 64">` +
      `<defs><linearGradient id="g" x1="0" y1="0" x2="1" y2="1">` +
      `<stop offset="0%" stop-color="#38BDF8"/><stop offset="100%" stop-color="#A855F7"/>` +
      `</linearGradient></defs>` +
      `<rect x="2" y="2" width="60" height="60" rx="14" fill="#0F172A" stroke="url(#g)" stroke-width="3"/>` +
      `<ellipse cx="32" cy="32" rx="20" ry="9" fill="none" stroke="url(#g)" stroke-width="3" transform="rotate(-24 32 32)"/>` +
      `<circle cx="32" cy="32" r="5.5" fill="#F8FAFC"/>` +
      `<circle cx="48" cy="24" r="3.5" fill="#38BDF8"/>` +
      `</svg>`
    );

  const STORAGE_KEY = 'dy_mini_ui_scales_v1';
  let rightScale = 0.52;
  let bottomScale = 0.65;
  let danmuScale = 0.52;
  let ctrlScale = 0.65;

  try {
    const saved = JSON.parse(localStorage.getItem(STORAGE_KEY) || 'null');
    if (saved) {
      if (typeof saved.rightScale === 'number') rightScale = saved.rightScale;
      if (typeof saved.bottomScale === 'number') bottomScale = saved.bottomScale;
      if (typeof saved.danmuScale === 'number') danmuScale = saved.danmuScale;
      if (typeof saved.ctrlScale === 'number') ctrlScale = saved.ctrlScale;
    }
  } catch {}

  function saveScales() {
    try {
      localStorage.setItem(STORAGE_KEY, JSON.stringify({ rightScale, bottomScale, danmuScale, ctrlScale }));
    } catch {}
  }

  function applyStealthBranding() {
    if (document.title !== CUSTOM_TITLE) {
      document.title = CUSTOM_TITLE;
    }

    const existing = document.querySelector('link[data-dy-mini-icon="1"]');
    if (!existing) {
      document.querySelectorAll('link[rel*="icon"]').forEach(el => el.remove());
      const link = document.createElement('link');
      link.rel = 'icon';
      link.type = 'image/svg+xml';
      link.href = CUSTOM_FAVICON_SVG;
      link.setAttribute('data-dy-mini-icon', '1');
      (document.head || document.documentElement).appendChild(link);
    }
  }

  function applyScaleVars() {
    const root = document.documentElement.style;
    root.setProperty('--dy-mini-right-scale', String(rightScale));
    root.setProperty('--dy-mini-bottom-scale', String(bottomScale));
    root.setProperty('--dy-mini-danmu-scale', String(danmuScale));
    root.setProperty('--dy-mini-ctrl-scale', String(ctrlScale));
  }

  function clearMarks() {
    document.querySelectorAll('[data-dy-mini-right],[data-dy-mini-bottom],[data-dy-mini-controls],[data-dy-mini-landscape-video],[data-dy-mini-close],[data-dy-mini-msg]').forEach(el => {
      el.removeAttribute('data-dy-mini-right');
      el.removeAttribute('data-dy-mini-bottom');
      el.removeAttribute('data-dy-mini-controls');
      el.removeAttribute('data-dy-mini-landscape-video');
      el.removeAttribute('data-dy-mini-close');
      el.removeAttribute('data-dy-mini-msg');
    });
  }

  function findOverlayContainer(el, maxWidthRatio, maxHeightRatio) {
    let cur = el;
    let best = el;
    const vw = window.innerWidth;
    const vh = window.innerHeight;
    for (let i = 0; i < 8 && cur && cur.parentElement; i++) {
      const rect = cur.getBoundingClientRect();
      if (rect.width > 0 && rect.height > 0 &&
          rect.width <= vw * maxWidthRatio &&
          rect.height <= vh * maxHeightRatio) {
        best = cur;
        const style = window.getComputedStyle(cur);
        if (style.position === 'absolute' || style.position === 'fixed') {
          return cur;
        }
      }
      cur = cur.parentElement;
    }
    return best;
  }

  function scanAndCompact() {
    applyStealthBranding();

    if (window.innerWidth > MAX_MINI_WIDTH) {
      clearMarks();
      return;
    }

    applyScaleVars();

    // 1. Locate right-side action bar via like/comment/collect/share anchors
    const rightAnchors = document.querySelectorAll(
      '[data-e2e="video-player-digg"], [data-e2e="feed-comment-icon"], [data-e2e="video-player-collect"]'
    );
    rightAnchors.forEach(anchor => {
      const container = findOverlayContainer(anchor, 0.38, 0.88);
      if (container && !container.querySelector('video')) {
        container.setAttribute('data-dy-mini-right', '1');
      }
    });

    // 2. Locate bottom-left video info overlay via video-desc / video-info-wrap
    const bottomAnchors = document.querySelectorAll(
      '#video-info-wrap, [data-e2e="video-desc"], [data-e2e="feed-video-nickname"]'
    );
    bottomAnchors.forEach(anchor => {
      const container = findOverlayContainer(anchor, 0.88, 0.55);
      if (container && !container.querySelector('video')) {
        container.setAttribute('data-dy-mini-bottom', '1');
      }
    });

    // 3. Fallback heuristic for obfuscated DOM: controls & landscape video centering
    document.querySelectorAll('xg-controls').forEach(ctrl => {
      ctrl.setAttribute('data-dy-mini-controls', '1');
    });

    // 4. Shrink giant top-left circular close (X) button & top-right message pill
    document.querySelectorAll('div, button').forEach(el => {
      if (el.hasAttribute('data-dy-mini-close') || el.hasAttribute('data-dy-mini-msg')) {
        return;
      }
      const rect = el.getBoundingClientRect();
      if (rect.width <= 0 || rect.height <= 0) return;

      // Top-left circular close button (find outermost compact wrapper containing an SVG X and no text)
      if (rect.left >= 0 && rect.left < 160 &&
          rect.top >= 0 && rect.top < 160 &&
          rect.width >= 28 && rect.width <= 120 &&
          rect.height >= 28 && rect.height <= 120 &&
          Math.abs(rect.width - rect.height) <= 18 &&
          (el.textContent || '').trim() === '' &&
          el.querySelector('svg') &&
          !el.closest('[data-dy-mini-close="1"]') &&
          !el.closest('xg-controls')) {
        el.setAttribute('data-dy-mini-close', '1');
      }

      // Top-right floating "消息 (99+)" pill
      if (rect.top >= 0 && rect.top < 140 &&
          rect.right > window.innerWidth * 0.55 &&
          rect.width >= 60 && rect.width <= 180 &&
          rect.height >= 24 && rect.height <= 56) {
        const text = (el.textContent || '').trim();
        if (text.startsWith('消息')) {
          el.setAttribute('data-dy-mini-msg', '1');
        }
      }
    });
  }

  // Hotkeys:
  // Alt + - / Alt + = : shrink / enlarge overall UI (right bar, text, danmu, bottom bar)
  // Alt + [ / Alt + ] : shrink / enlarge bottom playback control bar independently
  // Alt + 0           : reset all scales to defaults
  window.addEventListener('keydown', (e) => {
    if (!e.altKey) return;
    if (e.key === '-' || e.key === '_') {
      rightScale = Math.max(0.32, +(rightScale - 0.06).toFixed(2));
      bottomScale = Math.max(0.4, +(bottomScale - 0.06).toFixed(2));
      danmuScale = Math.max(0.32, +(danmuScale - 0.06).toFixed(2));
      ctrlScale = Math.max(0.38, +(ctrlScale - 0.06).toFixed(2));
      applyScaleVars();
      saveScales();
    } else if (e.key === '=' || e.key === '+') {
      rightScale = Math.min(1.0, +(rightScale + 0.06).toFixed(2));
      bottomScale = Math.min(1.0, +(bottomScale + 0.06).toFixed(2));
      danmuScale = Math.min(1.0, +(danmuScale + 0.06).toFixed(2));
      ctrlScale = Math.min(1.0, +(ctrlScale + 0.06).toFixed(2));
      applyScaleVars();
      saveScales();
    } else if (e.key === '[' || e.key === '{') {
      ctrlScale = Math.max(0.35, +(ctrlScale - 0.07).toFixed(2));
      applyScaleVars();
      saveScales();
    } else if (e.key === ']' || e.key === '}') {
      ctrlScale = Math.min(1.0, +(ctrlScale + 0.07).toFixed(2));
      applyScaleVars();
      saveScales();
    } else if (e.key === '0') {
      rightScale = 0.52;
      bottomScale = 0.65;
      danmuScale = 0.52;
      ctrlScale = 0.65;
      applyScaleVars();
      saveScales();
    }
  });

  const observer = new MutationObserver(() => scanAndCompact());
  observer.observe(document.documentElement, { childList: true, subtree: true });
  window.addEventListener('resize', scanAndCompact);
  setInterval(scanAndCompact, 1200);
  scanAndCompact();
})();
