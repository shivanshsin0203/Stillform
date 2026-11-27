const filters = document.getElementById('filters');
const wallpapers = document.getElementById('wallpapers');
const preview = document.getElementById('wallpaper-preview');
const previewVideo = document.getElementById('preview-video');
const groups = {
  'Dark anime': 'anime',
  Cars: 'cars',
  Planets: 'planets',
  'Sci-fi': 'scifi',
  Games: 'games',
  Sports: 'sports'
};
const covers = Object.fromEntries(
  Object.entries(groups).map(([group, slug]) => [group, 'assets/collection-' + slug + '.jpg'])
);
const featuredIds = ['jupiter'];
for (const group of Object.keys(groups)) {
  if (group !== 'Planets') featuredIds.push(catalog.find(item => item.Group === group).Id);
}
let activeGroup = 'All';
let shown = 12;
const more = document.getElementById('gallery-more');

function art(item) {
  return item.Id === 'jupiter' ? 'assets/collection-planets.jpg' : covers[item.Group];
}

function openPreview(item, tile) {
  const included = item.Id === 'jupiter';
  const image = document.getElementById('preview-image');
  image.src = art(item);
  image.alt = included ? 'Jupiter’s cloud bands and Great Red Spot' : 'Illustration for the ' + item.Group + ' collection';
  document.getElementById('preview-title').textContent = item.Title;
  document.getElementById('preview-group').textContent = item.Group;
  document.getElementById('preview-description').textContent = included
    ? 'Included in the public ZIP with a 4K still and a matching live loop. Visualization by NASA Goddard and the Space Telescope Science Institute.'
    : 'This card uses a collection illustration. Open the original publisher page to see the wallpaper.';
  document.getElementById('preview-source').href = item.Page;
  previewVideo.hidden = !included;
  preview.addEventListener('close', () => tile.focus(), {once:true});
  preview.showModal();
}

function makeTile(item) {
  const tile = document.createElement('button');
  tile.className = 'tile';
  tile.type = 'button';
  const label = document.createElement('span');
  const group = document.createElement('small');
  group.textContent = item.Id === 'jupiter' ? 'Included · Still & Live' : item.Group;
  label.append(group, item.Title);
  const image = document.createElement('img');
  image.src = art(item);
  image.alt = '';
  image.width = 1040;
  image.height = 585;
  image.loading = 'lazy';
  tile.append(image, label);
  tile.addEventListener('click', () => openPreview(item, tile));
  return tile;
}

function renderGallery() {
  const selection = activeGroup === 'All'
    ? [...featuredIds.map(id => catalog.find(item => item.Id === id)), ...catalog.filter(item => !featuredIds.includes(item.Id))]
    : catalog.filter(item => item.Group === activeGroup);
  wallpapers.replaceChildren(...selection.slice(0, shown).map(makeTile));
  document.getElementById('gallery-count').textContent = 'Showing ' + Math.min(shown, selection.length) + ' of ' + selection.length;
  more.hidden = shown >= selection.length;
  for (const control of filters.querySelectorAll('button')) {
    control.setAttribute('aria-pressed', String(control.dataset.group === activeGroup));
  }
}

for (const group of ['All', ...Object.keys(groups)]) {
  const button = document.createElement('button');
  button.type = 'button';
  button.textContent = group;
  button.dataset.group = group;
  button.addEventListener('click', () => {
    activeGroup = group;
    shown = 12;
    renderGallery();
  });
  filters.append(button);
}
renderGallery();
more.addEventListener('click', () => {
  const previousCount = shown;
  shown += 12;
  renderGallery();
  wallpapers.children[previousCount]?.focus();
});
preview.querySelector('.close-dialog').addEventListener('click', () => preview.close());
preview.addEventListener('click', event => {
  if (event.target !== preview) return;
  const box = preview.getBoundingClientRect();
  if (event.clientX < box.left || event.clientX > box.right ||
      event.clientY < box.top || event.clientY > box.bottom) preview.close();
});
preview.addEventListener('close', () => previewVideo.pause());

const navToggle = document.querySelector('.nav-toggle');
navToggle.addEventListener('click', () => {
  navToggle.setAttribute('aria-expanded', String(navToggle.getAttribute('aria-expanded') === 'false'));
});
document.querySelectorAll('#navlinks a').forEach(link => {
  link.addEventListener('click', () => navToggle.setAttribute('aria-expanded', 'false'));
});

const diagram = document.querySelector('.diagram');
if ('IntersectionObserver' in window && !matchMedia('(prefers-reduced-motion: reduce)').matches) {
  const observer = new IntersectionObserver(entries => {
    if (!entries[0].isIntersecting) return;
    diagram.classList.add('animate');
    observer.disconnect();
  }, {threshold:.18});
  observer.observe(diagram);
}
const screenshots = {
  studio: 'Studio with the included 4K Jupiter wallpaper.',
  gallery: 'The searchable wallpaper library in the public Jupiter edition.',
  desktop: 'Jupiter rendered by Stillform onto an isolated desktop test surface.',
  tray: 'Tray controls for the wallpaper currently on the desktop.'
};
const screenshotButtons = document.querySelectorAll('[data-screenshot]');
const guideImage = document.getElementById('guide-image');
for (const button of screenshotButtons) {
  button.addEventListener('click', () => {
    const key = button.dataset.screenshot;
    guideImage.src = 'assets/build4-' + key + '.jpg';
    guideImage.alt = screenshots[key];
    document.getElementById('guide-caption').textContent = screenshots[key];
    for (const control of screenshotButtons) {
      control.setAttribute('aria-pressed', String(control === button));
    }
  });
}
