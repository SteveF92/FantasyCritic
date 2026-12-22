// Keeps the width the browser's scrollbar takes from the page as --scrollbar-width: 0px where it's drawn over the page, as on
// a phone. Zooming changes it, and is a resize to the page.
export function trackScrollbarWidth() {
  setScrollbarWidth();
  window.addEventListener('resize', setScrollbarWidth);
}

function setScrollbarWidth() {
  const scroller = document.createElement('div');
  scroller.style.cssText = 'position: absolute; visibility: hidden; width: 100px; height: 100px; overflow: scroll;';
  document.body.append(scroller);
  const scrollbarWidth = scroller.offsetWidth - scroller.clientWidth;
  scroller.remove();
  document.documentElement.style.setProperty('--scrollbar-width', `${scrollbarWidth}px`);
}
