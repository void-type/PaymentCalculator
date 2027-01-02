// Sets Bootstrap's color mode (data-bs-theme on <html>) from the saved choice, or from the system setting.
// index.html loads this in <head> without defer, so the page is drawn in the right theme from the start.
// The ThemeToggle component calls window.appTheme to read and change the choice.
(function () {
  const storageKey = 'theme-preference';
  const systemDark = window.matchMedia('(prefers-color-scheme: dark)');

  // Reading storage throws when the browser blocks site data. The page then follows the system setting.
  function readSaved() {
    try {
      return localStorage.getItem(storageKey);
    } catch {
      return null;
    }
  }

  // "system" is stored as no value, so a new visitor follows the system setting.
  function writeSaved(preference) {
    try {
      if (preference === 'light' || preference === 'dark') {
        localStorage.setItem(storageKey, preference);
        return;
      }

      localStorage.removeItem(storageKey);
    } catch {
      // Storage is blocked. The choice lasts until the page is reloaded.
    }
  }

  let current = readSaved();

  function getPreference() {
    if (current === 'light' || current === 'dark') {
      return current;
    }

    return 'system';
  }

  function apply() {
    let theme = getPreference();

    if (theme === 'system') {
      theme = systemDark.matches ? 'dark' : 'light';
    }

    document.documentElement.setAttribute('data-bs-theme', theme);
  }

  function setPreference(preference) {
    current = preference;
    writeSaved(preference);
    apply();
  }

  // Defined first, so the toggle still works if anything below fails.
  window.appTheme = { getPreference, setPreference };

  apply();

  // Follow the system setting when it changes while the page is open. Safari before 14 only has addListener.
  if (systemDark.addEventListener) {
    systemDark.addEventListener('change', apply);
  } else {
    systemDark.addListener(apply);
  }
})();
