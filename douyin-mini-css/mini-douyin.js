(() => {
  const MAX_MINI_WIDTH = 580;
  const STORAGE_KEY = 'dy_mini_ui_profiles_v2';

  // DeepSeek-inspired chubby little blue whale ("小肥鱼") favicon
  const DEEPSEEK_WHALE_SVG =
    'data:image/svg+xml,' +
    encodeURIComponent(
      `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 64 64">` +
      `<rect x="2" y="2" width="60" height="60" rx="16" fill="#EEF2FF"/>` +
      `<path d="M52 24c4-4 8-3 8 1 0 3-3 5-6 6 3 1 5 4 4 7-1 3-5 3-8 0-3 7-11 12-21 12-12 0-21-7-21-17 0-10 8-18 20-18 10 0 18 5 22 12l2-3z" fill="#4D6BFE"/>` +
      `<path d="M12 37c4 6 12 10 21 9 6-1 11-4 14-8-5 2-11 3-17 2-7-1-13-2-18-3z" fill="#A5B4FC" opacity="0.55"/>` +
      `<path d="M28 38c3 5 9 6 12 2-3 1-7 0-12-2z" fill="#3B55E6"/>` +
      `<circle cx="21" cy="29" r="3.4" fill="#FFFFFF"/>` +
      `<circle cx="20.4" cy="29" r="1.7" fill="#0F172A"/>` +
      `<path d="M12 35c2 2 5 2.5 8 1.5" fill="none" stroke="#FFFFFF" stroke-width="2" stroke-linecap="round"/>` +
      `</svg>`
    );

  let customTitle = '带薪思考 · 灵感缓存区';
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

  function activeProfile() {
    return window.innerWidth > window.innerHeight ? profiles.landscape : profiles.portrait;
  }

  function applyStealthBranding() {
    if (document.title !== customTitle) {
      document.title = customTitle;
    }

    if (!document.querySelector('link[data-dy-mini-icon="1"]')) {
      document.querySelectorAll('link[rel*="icon"]').forEach(el => el.remove());
      const link = document.createElement('link');
      link.rel = 'icon';
      link.type = 'image/svg+xml';
      link.href = DEEPSEEK_WHALE_SVG;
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

  let lastFullScan = 0;
  function scanCompactElements(forceFull = false) {
    applyStealthBranding();
    applyScaleVars();

    if (window.innerWidth > MAX_MINI_WIDTH && window.innerHeight > 460) {
      return;
    }

    // Lightweight scan for top-left close (X) & top-right message pill (throttled to <= once per 1.5s)
    const now = performance.now();
    if (!forceFull && now - lastFullScan < 1500) {
      return;
    }
    lastFullScan = now;

    const candidates = document.querySelectorAll('button:not([data-dy-mini-close]):not([data-dy-mini-msg]), div:not([data-dy-mini-close]):not([data-dy-mini-msg])');
    const vw = window.innerWidth;
    for (let i = 0; i < candidates.length; i++) {
      const el = candidates[i];
      if (el.childElementCount > 4) continue;
      const rect = el.getBoundingClientRect();
      if (rect.width <= 0 || rect.height <= 0 || rect.top > 160) continue;

      if (rect.left >= 0 && rect.left < 160 &&
          rect.width >= 28 && rect.width <= 120 &&
          rect.height >= 28 && rect.height <= 120 &&
          Math.abs(rect.width - rect.height) <= 18 &&
          (el.textContent || '').trim() === '' &&
          el.querySelector('svg') &&
          !el.closest('[data-dy-mini-close="1"]') &&
          !el.closest('xg-controls')) {
        el.setAttribute('data-dy-mini-close', '1');
      } else if (rect.top < 140 &&
          rect.right > vw * 0.55 &&
          rect.width >= 60 && rect.width <= 180 &&
          rect.height >= 24 && rect.height <= 56 &&
          (el.textContent || '').trim().startsWith('消息')) {
        el.setAttribute('data-dy-mini-msg', '1');
      }
    }
  }

  function profilesEqual(a, b) {
    return a.portrait.rightScale === b.portrait.rightScale &&
      a.portrait.bottomScale === b.portrait.bottomScale &&
      a.portrait.ctrlScale === b.portrait.ctrlScale &&
      a.portrait.danmuScale === b.portrait.danmuScale &&
      a.landscape.rightScale === b.landscape.rightScale &&
      a.landscape.bottomScale === b.landscape.bottomScale &&
      a.landscape.ctrlScale === b.landscape.ctrlScale &&
      a.landscape.danmuScale === b.landscape.danmuScale;
  }

  function pollClientConfig() {
    try {
      chrome.runtime.sendMessage({ type: 'get-ui-config' }, (resp) => {
        if (chrome.runtime.lastError || !resp || !resp.ok || !resp.data) return;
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
        if (portrait && landscape && !profilesEqual(profiles, { portrait, landscape })) {
          profiles = { portrait, landscape };
          saveProfiles();
          changed = true;
        }
        if (changed) {
          applyScaleVars();
        }
      });
    } catch {}
  }

  // Watch ONLY <head>/<title> for title resets — zero reflow overhead on video/danmu DOM mutations!
  const titleObserver = new MutationObserver(applyStealthBranding);
  if (document.head) {
    titleObserver.observe(document.head, { childList: true, subtree: true, characterData: true });
  }

  let resizeTimer = 0;
  window.addEventListener('resize', () => {
    applyScaleVars();
    clearTimeout(resizeTimer);
    resizeTimer = setTimeout(() => scanCompactElements(true), 200);
  });

  setInterval(() => scanCompactElements(false), 1800);
  setInterval(pollClientConfig, 450);
  pollClientConfig();
  scanCompactElements(true);
})();
