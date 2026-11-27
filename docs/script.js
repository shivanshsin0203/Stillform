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
