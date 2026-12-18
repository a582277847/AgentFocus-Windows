(() => {
  const MAX_MINI_WIDTH = 560;
  let rightScale = 0.62;
  let bottomScale = 0.68;

  function applyScaleVars() {
    const root = document.documentElement.style;
    root.setProperty('--dy-mini-right-scale', String(rightScale));
    root.setProperty('--dy-mini-bottom-scale', String(bottomScale));
  }

  function clearMarks() {
    document.querySelectorAll('[data-dy-mini-right],[data-dy-mini-bottom],[data-dy-mini-controls],[data-dy-mini-landscape-video]').forEach(el => {
      el.removeAttribute('data-dy-mini-right');
      el.removeAttribute('data-dy-mini-bottom');
      el.removeAttribute('data-dy-mini-controls');
      el.removeAttribute('data-dy-mini-landscape-video');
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

    const isLandscapeMini = window.innerWidth > window.innerHeight && window.innerHeight <= 460;
    document.querySelectorAll('xg-video-container').forEach(vc => {
      if (isLandscapeMini) {
        vc.setAttribute('data-dy-mini-landscape-video', '1');
      } else {
        vc.removeAttribute('data-dy-mini-landscape-video');
      }
    });
  }

  // Hotkeys: Alt + - (smaller UI), Alt + = (larger UI), Alt + 0 (reset)
  window.addEventListener('keydown', (e) => {
    if (!e.altKey) return;
    if (e.key === '-' || e.key === '_') {
      rightScale = Math.max(0.4, +(rightScale - 0.06).toFixed(2));
      bottomScale = Math.max(0.45, +(bottomScale - 0.06).toFixed(2));
      applyScaleVars();
    } else if (e.key === '=' || e.key === '+') {
      rightScale = Math.min(1.0, +(rightScale + 0.06).toFixed(2));
      bottomScale = Math.min(1.0, +(bottomScale + 0.06).toFixed(2));
      applyScaleVars();
    } else if (e.key === '0') {
      rightScale = 0.62;
      bottomScale = 0.68;
      applyScaleVars();
    }
  });

  const observer = new MutationObserver(() => scanAndCompact());
  observer.observe(document.documentElement, { childList: true, subtree: true });
  window.addEventListener('resize', scanAndCompact);
  setInterval(scanAndCompact, 1200);
  scanAndCompact();
})();
