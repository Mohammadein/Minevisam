// before the first picture: the chosen look and language, so that nothing flashes
try {
  var s = JSON.parse(localStorage.getItem('minevisam')) || {}, r = document.documentElement
  if (s.theme) r.dataset.theme = s.theme
  if (s.ui == 'en') { r.lang = 'en'; r.dir = 'ltr' }
  // the first visit begins with the opening, and so does #intro, the address the apps open: dark from the start, and its file is already on the way
  if (location.hash == '#intro' || !s.seen && !location.hash && !matchMedia('(prefers-reduced-motion: reduce)').matches) {
    r.classList.add('opens')
    var l = document.createElement('link'); l.rel = 'modulepreload'; l.href = new URL('intro.js', document.currentScript.src).href; document.head.append(l)
  }
} catch (e) {}
