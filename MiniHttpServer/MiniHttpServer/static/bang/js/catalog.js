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

;
'use strict';
(() => {
  const root = new URL('../', document.currentScript.src);
  const $ = id => document.getElementById(id);
  let cards = [], categories = new Map();
  function render() {
    const term = $('card-search').value.trim().toLowerCase();
    const filtered = cards.filter(card => card.Name.toLowerCase().includes(term) &&
      (filter.value === 'all' || String(card.CategoryId) === filter.value));
    const grid = $('card-grid'); grid.replaceChildren();
    $('result-count').textContent = `${filtered.length} / ${cards.length}`;
    $('catalog-status').textContent = cards.length === 0 ? 'В каталоге пока нет опубликованных карт.' : filtered.length === 0 ? 'Таких карт не нашлось. Попробуйте другое название или категорию.' : '';
    for (const card of filtered) {
      const link = document.createElement('a'); link.className = 'catalog-card'; link.href = new URL("card/view?slug=" + encodeURIComponent(card.Slug), root).href;
      const art = document.createElement('div'); art.className = 'catalog-art';
      const img = document.createElement('img'); img.alt = card.Name; img.loading = 'lazy'; img.width = 240; img.height = 320;
      const placeholder = new URL('assets/card-placeholder.svg', root).href;
      img.src = card.HasImage ? new URL(`card/image?slug=${encodeURIComponent(card.Slug)}&v=${card.Version}`, root).href : placeholder;
      img.addEventListener('error', () => { if (img.src !== placeholder) img.src = placeholder; });
      const category = categories.get(card.CategoryId); link.dataset.category = category?.Code || 'other';
      const badge = document.createElement('span'); badge.className = 'catalog-badge'; badge.textContent = category?.Name || 'Карта';
      art.append(img, badge);
      const info = document.createElement('div'); info.className = 'catalog-card-info';
      const title = document.createElement('h3'); title.textContent = card.Name;
      const bottom = document.createElement('div'); bottom.className = 'catalog-card-bottom';
      const copies = document.createElement('span'); copies.textContent = `Экземпляров: ${card.Copies}`;
      const arrow = document.createElement('span'); arrow.textContent = '↗'; arrow.setAttribute('aria-hidden','true');
      bottom.append(copies, arrow); info.append(title, bottom); link.append(art, info); grid.append(link);
    }
  }
  const refresh = $('catalog-refresh');
  const filter = $('category-filter');
  refresh.hidden = false;

  async function readList(path) {
    const response = await fetch(new URL(path, root), {cache: 'no-store'});
    if (!response.ok) throw new Error('Не удалось загрузить список.');
    return response.json();
  }

  async function load(refreshRequested = false) {
    refresh.disabled = true;
    $('catalog-status').textContent = refreshRequested ? 'Обновляем каталог…' : 'Загружаем карты…';
    try {
      const cardList = await readList('card/list');
      const categoryList = await readList('card/categories');
      cards = cardList;
      categories = new Map(categoryList.map(category => [category.Id, category]));
      const selectedCategory = filter.value;
      filter.replaceChildren();
      const all = document.createElement('option'); all.value = 'all'; all.textContent = 'Все категории'; filter.append(all);
      for (const category of categoryList) { const option = document.createElement('option'); option.value = category.Id; option.textContent = category.Name; filter.append(option); }
      filter.value = categoryList.some(category => String(category.Id) === selectedCategory) ? selectedCategory : 'all';
      $('archive-count').textContent = `В архиве: ${cards.length} · Категорий: ${categoryList.length}`;
      render();
      if (refreshRequested && !$('catalog-status').textContent) $('catalog-status').textContent = 'Каталог обновлён.';
    } catch {
      $('catalog-status').textContent = 'Не удалось загрузить каталог. Нажмите «Обновить», чтобы повторить запрос.';
    } finally {
      refresh.disabled = false;
    }
  }
  $('card-search').addEventListener('input', render);
  filter.addEventListener('change', render);
  refresh.addEventListener('click', () => load(true));
  $('back-top').addEventListener('click', event => { event.preventDefault(); window.scrollTo({top:0,behavior:matchMedia('(prefers-reduced-motion: reduce)').matches?'auto':'smooth'}); });
  load();
})();
