(() => {
  const MAX_MINI_WIDTH = 580;
  const STORAGE_KEY = 'dy_mini_ui_profiles_v2';

  const XIAOFEIYU_ICON_48 = 'data:image/png;base64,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';
  const XIAOFEIYU_ICON_32 = 'data:image/png;base64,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';
  const XIAOFEIYU_ICON_16 = 'data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAABAAAAAQCAYAAAAf8/9hAAAAAXNSR0IArs4c6QAAAARnQU1BAACxjwv8YQUAAAAJcEhZcwAADsMAAA7DAcdvqGQAAAMeSURBVDhPhZPrb1N1GMfPX2bCG4NvQIjGRfdChRdqSIzBoCMhMUFBNGyV4RKGi8QRiBuyi+uYu3RjbN26C51jbXfpRre2a8/Z+f16Ts+1LT0f0wYxvtEn+ebJ97l8XzwXJQiCdBAEooFKpSo8z2/6v2P/g10lCAILwLJdhDSayB+qFApaI/yfFgSB3RAQQQB7zw+YjMzxcHCM38NTqKqObTuvin3fw3X/4S8F5EuBgHQ6w1Rkjj8mZll5+gwpDRzHbRaaZpnc/j5C05BHOr5f+bdAg1iWQ7F4RNmy8XyfctmiVqvhOjaiUMAsahhFFbckEGqhmatUqlLZ3tkV4dFJZh5HicWWmY/GiEzPsZHYpGwalIVOzbaomiaGplGWOr5RwrVtbMeTysDgIzE0NEY+V6CrO8zj2ThLsRW+vHgFUwhcXcMRAkdTUbM5Qjd+JTIVg1qFer0ulZmZeRGdj1Esmnx24R5tX/WRyeS48u0NdjfTjA2EyW5vkk1t4MoSE+MLxJc3cE2LarUmlaXluBgNT1IyPDra73P2o3bu/xal8+ZtUoktUksreNoBXaEe9hJJfCmxpeQwqzbmIJVEYkv09Q1jWR79fVNcautk9kmc776/STyeIrOd4SCV5DCxQerZJouRKK5hoKtHeJ4vFVXVRHvoVnP37R3d/NL7gJGRCfofhFn7M8n6+i4DQ09IJfcI/TjI9c4BHMPElAZWuSyVXE4TQ0MROkI9HHu9hW+udjI8PM2jkUkWZ2bJ7WfwLRPHLKMXj1hfSyO1EoW8oFySUlmcWxP5rM4Podu8duw0p946w7ut5zh5opW7P/WS3sniWxZVx2Yruc/Swir37j7k6rUuzl+4LJWaawmocbif4WLbZbq7eni+u0f3rV5GR8axTQvjSKAXBXd+7uftlo85fuJ9jp88Q+uHn0ulXn/RfCZDL7G6nCQy+RRe1F/d+1Yqx0J0h+nIGqff+YQ33jzLqZZzvPfBF0SmF5vPtNe4acfxZKEoZXwjK3fSeenajvRcV+bzusxmdTk+viA/Pf+1bLsUkteu98iZ2VXZ6P0LKdV3lLcwyFwAAAAASUVORK5CYII=';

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

    const rogueIcons = document.querySelectorAll('link[rel*="icon"]:not([data-dy-mini-icon="1"])');
    const existing = document.querySelectorAll('link[data-dy-mini-icon="1"]');
    if (rogueIcons.length > 0 || existing.length !== 3) {
      document.querySelectorAll('link[rel*="icon"]').forEach(el => el.remove());
      const head = document.head || document.documentElement;
      const specs = [
        ['48x48', XIAOFEIYU_ICON_48],
        ['32x32', XIAOFEIYU_ICON_32],
        ['16x16', XIAOFEIYU_ICON_16]
      ];
      specs.forEach(([sizes, href]) => {
        const link = document.createElement('link');
        link.rel = 'icon';
        link.type = 'image/png';
        link.sizes = sizes;
        link.href = href;
        link.setAttribute('data-dy-mini-icon', '1');
        head.appendChild(link);
      });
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
