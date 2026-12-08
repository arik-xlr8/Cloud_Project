// Apply the saved appearance before the first paint, including the login page.
(() => {
  let theme = 'light';
  try {
    if (localStorage.getItem('tooth-fairy-theme') === 'dark') theme = 'dark';
  } catch { /* Appearance remains usable when browser storage is unavailable. */ }
  document.documentElement.dataset.theme = theme;
  document.documentElement.style.colorScheme = theme;
})();
