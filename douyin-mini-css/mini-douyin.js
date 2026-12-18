(() => {
  const MAX_MINI_WIDTH = 560;
  let customTitle = '带薪思考 · 灵感缓存区';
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

  const STORAGE_KEY = 'dy_mini_ui_profiles_v2';
  let pureVideoMode = false;
  let profiles = {
    portrait: { rightScale: 0.62, bottomScale: 0.72, ctrlScale: 0.78, danmuScale: 0.58 },
    landscape: { rightScale: 0.48, bottomScale: 0.62, ctrlScale: 0.62, danmuScale: 0.48 }
  };

  try {
    const saved = JSON.parse(localStorage.getItem(STORAGE_KEY) || 'null');
    if (saved && saved.portrait && saved.landscape) {
      profiles = saved;
    }
  } catch {}

  function saveProfiles() {
    try {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(profiles));
    } catch {}
  }

  function isLandscape() {
    return window.innerWidth > window.innerHeight;
  }

  function activeProfile() {
    return isLandscape() ? profiles.landscape : profiles.portrait;
  }

  function applyStealthBranding() {
    if (document.title !== customTitle) {
      document.title = customTitle;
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
    const p = activeProfile();
    const root = document.documentElement;
    root.style.setProperty('--dy-mini-right-scale', String(p.rightScale));
    root.style.setProperty('--dy-mini-bottom-scale', String(p.bottomScale));
    root.style.setProperty('--dy-mini-ctrl-scale', String(p.ctrlScale));
    root.style.setProperty('--dy-mini-danmu-scale', String(p.danmuScale));
    if (pureVideoMode) {
      root.setAttribute('data-dy-pure-mode', '1');
    } else {
      root.removeAttribute('data-dy-pure-mode');
    }
  }

  function clearMarks() {
    document.querySelectorAll('[data-dy-mini-right],[data-dy-mini-bottom],[data-dy-mini-controls],[data-dy-mini-close],[data-dy-mini-msg]').forEach(el => {
      el.removeAttribute('data-dy-mini-right');
      el.removeAttribute('data-dy-mini-bottom');
      el.removeAttribute('data-dy-mini-controls');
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

    if (window.innerWidth > MAX_MINI_WIDTH && window.innerHeight > 460) {
      clearMarks();
      return;
    }

    applyScaleVars();

    // 1. Right-side action bar (allow tall containers in short 16:9 windows; check narrow width only)
    const rightAnchors = document.querySelectorAll(
      '[data-e2e="video-player-digg"], [data-e2e="feed-comment-icon"], [data-e2e="video-player-collect"], [data-e2e="video-player-share"]'
    );
    rightAnchors.forEach(anchor => {
      const container = findOverlayContainer(anchor, 0.35, 3.0);
      if (container && !container.querySelector('video')) {
        container.setAttribute('data-dy-mini-right', '1');
      }
    });

    // 2. Bottom-left video info overlay
    const bottomAnchors = document.querySelectorAll(
      '#video-info-wrap, [data-e2e="video-desc"], [data-e2e="feed-video-nickname"]'
    );
    bottomAnchors.forEach(anchor => {
      const container = findOverlayContainer(anchor, 0.88, 0.55);
      if (container && !container.querySelector('video')) {
        container.setAttribute('data-dy-mini-bottom', '1');
      }
    });

    // 3. Bottom playback control bar
    document.querySelectorAll('xg-controls').forEach(ctrl => {
      ctrl.setAttribute('data-dy-mini-controls', '1');
    });

    // 4. Giant top-left circular close (X) button & top-right message pill
    document.querySelectorAll('div, button').forEach(el => {
      if (el.hasAttribute('data-dy-mini-close') || el.hasAttribute('data-dy-mini-msg')) {
        return;
      }
      const rect = el.getBoundingClientRect();
      if (rect.width <= 0 || rect.height <= 0) return;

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

  // Poll live slider config from Agent Focus Windows (via background service worker)
  function pollClientConfig() {
    try {
      chrome.runtime.sendMessage({ type: 'get-ui-config' }, (resp) => {
        if (chrome.runtime.lastError || !resp || !resp.ok || !resp.data) {
          return;
        }
        const { portrait, landscape, pureVideoMode: nextPure, customTitle: nextTitle } = resp.data;
        let changed = false;
        if (typeof nextTitle === 'string' && nextTitle.trim() && nextTitle.trim() !== customTitle) {
          customTitle = nextTitle.trim();
          applyStealthBranding();
        }
        if (typeof nextPure === 'boolean' && nextPure !== pureVideoMode) {
          pureVideoMode = nextPure;
          changed = true;
        }
        if (portrait && landscape) {
          if (JSON.stringify(profiles) !== JSON.stringify({ portrait, landscape })) {
            profiles = { portrait, landscape };
            saveProfiles();
            changed = true;
          }
        }
        if (changed) {
          applyScaleVars();
        }
      });
    } catch {}
  }

  const observer = new MutationObserver(() => scanAndCompact());
  observer.observe(document.documentElement, { childList: true, subtree: true });
  window.addEventListener('resize', () => {
    applyScaleVars();
    scanAndCompact();
  });
  setInterval(scanAndCompact, 1200);
  setInterval(pollClientConfig, 350);
  pollClientConfig();
  scanAndCompact();
})();
