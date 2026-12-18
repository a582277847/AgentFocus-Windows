chrome.runtime.onMessage.addListener((message, _sender, sendResponse) => {
  if (message && message.type === 'get-ui-config') {
    fetch('http://127.0.0.1:18923/ui-config', { cache: 'no-store' })
      .then(res => (res.ok ? res.json() : null))
      .then(data => sendResponse({ ok: true, data }))
      .catch(() => sendResponse({ ok: false, data: null }));
    return true;
  }
  return false;
});
