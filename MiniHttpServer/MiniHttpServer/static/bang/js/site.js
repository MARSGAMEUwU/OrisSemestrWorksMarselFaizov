'use strict';
(() => {
  const root = new URL('../', document.currentScript.src);
  document.documentElement.style.scrollBehavior = matchMedia('(prefers-reduced-motion: reduce)').matches ? 'auto' : 'smooth';
  const profile = document.querySelector('[data-profile]');
  if (profile) {
    profile.href = new URL('admin/', root).pathname;
    fetch(new URL('account/me', root), { credentials:'same-origin', cache:'no-store' })
      .then(response => response.ok ? response.json() : null)
      .then(data => { if (data?.User?.Nickname) { profile.href = new URL('account/profile', root).pathname; profile.querySelector('span').textContent = data.User.Nickname; profile.title = data.User.Nickname; } })
      .catch(() => {});
  }
  function activeNavigation() {
    const name = location.hash.slice(1) || 'cards';
    document.querySelectorAll('[data-nav]').forEach(link => {
      const active = link.dataset.nav === name;
      link.classList.toggle('active', active);
      if (active) link.setAttribute('aria-current', 'page'); else link.removeAttribute('aria-current');
    });
  }
  activeNavigation(); window.addEventListener('hashchange', activeNavigation);
})();
