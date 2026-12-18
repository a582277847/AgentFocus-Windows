(() => {
  const MAX_MINI_WIDTH = 580;
  const STORAGE_KEY = 'dy_mini_ui_profiles_v2';

  const XIAOFEIYU_ICON_48 = 'data:image/png;base64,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';
  const XIAOFEIYU_ICON_32 = 'data:image/png;base64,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';
  const XIAOFEIYU_ICON_16 = 'data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAABAAAAAQCAYAAAAf8/9hAAAAAXNSR0IArs4c6QAAAARnQU1BAACxjwv8YQUAAAAJcEhZcwAADsMAAA7DAcdvqGQAAAM+SURBVDhPHZPLbxt1EMf3D6JXbkgcuCBx5MCxJ06ogHqokAptIQKKVIgKUlUVKZBWEFEBQbRJaF5N0jq241diex2/4vf6sfv77a734fUj+0H2YaSZkWb01Xy+o/ywGsbOa6Eo1UORyg9FIiXEwZEm4ieGyGcdsbvfFomkEOmMuajz2aHIF1wRS/TFje/aJ0qpEY4AwpkPjAnHNkyGMHFh5jOxJcN+HwIXgiGE874LTIjEtJFSqk3FoNfC0nV8y2TkWPhCEJgmgTSZ2jZGp4sjBL5j4g/lIph5qKojlf3XHTHQGvimiW9ZjH2XwLYXw4FpMbZszF4fb2gym/gErkUYeDAdoeYdqaTyjuByxMgy8eZLbItwMmbqeYt86nuMLIuLcpWBpnFRqpDLqMCU3FxBPC0EEw/PMGgVi7hCcOl56I0m1bMcoefjCcl/z3f4688tbi2t8sVXv3ASS1GuBFKJxntiLkdvNGirOQLLZuZ69IsFmpkUU8dlJCWBY7L6+F++/PYJDx79w8OHf3Be9KRycNgWl55D8uiQVim/OKbZ72M2q9idOp4hGerGQpV6VuDa9WU++mSZzed71OtTqWxu14WjG9y+/hmffngN0WnSqZTRygUuhzpjSyK1AXZvAJOAVOyMve1jmPoUCp5UXseFaBSrZCJxbtxaoV1SGVt9nj35lXt3bvNy8xnlbHFxhzlavTvANuYYfdKnplTUykQUsyq14yPcnkZo9sDTuVALvPnuTa5ceYftp2uE48mCxknklF6jC+GI4/hAKrG0EPVKg0o6CV4PrC6h6DDrlMknyySPM5jdFu7cWKZB9sU2Wr21cGIqY0olmjREtdgkFlVplVQubQ1GOhg1aGbp5jNoLY1wTqpapbC7S7vRXti+MKdQqIyFmqtQKmmcZaus/33Ay90ouXiceiKK6LRgGpCIpPn85k9sbUSwDJOZ76Cee1KpaaFvGTqNWotSscne/inf3Fvj/oN1dnaTRCKn/P7bFh9cXeKNtz5mZXVj/nqLhzqO6yPl7s9OYuewLtc3SnJzpykfP83Kr7/flvG0LdViIPdedeXS8iv53tU1+fb7K/L+o6jM5l15XvHlnR+t1P/Jm4d42ja+HgAAAABJRU5ErkJggg==';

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
