// before the first picture: the chosen look and language, so that nothing flashes
try {
  var s = JSON.parse(localStorage.getItem('minevisam')) || {}, r = document.documentElement
  if (s.theme) r.dataset.theme = s.theme
  if (s.ui == 'en') { r.lang = 'en'; r.dir = 'ltr' }
} catch (e) {}
