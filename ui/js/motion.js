// Tab changes move like in Lumen: the page fades in and rises a little, the highlight glides over
const calm = matchMedia('(prefers-reduced-motion: reduce)'), EASE = 'cubic-bezier(.2,.8,.2,1)'
export function pageIn(el) { if (!calm.matches) el.animate([{ opacity: 0, transform: 'translateY(8px)' }, {}], { duration: 220, easing: EASE }) }
/** Where a highlighted button is now, to glide from after the buttons are redrawn */
export const spot = el => el?.isConnected ? { x: el.offsetLeft, y: el.offsetTop, w: el.offsetWidth, h: el.offsetHeight } : null
export function glide(host, from, el) {
  const to = spot(el); if (!from || !to || calm.matches || (from.x === to.x && from.y === to.y)) return
  host.querySelector(':scope > .ghost')?.remove()
  const g = document.createElement('div'); g.className = 'ghost'; g.setAttribute('aria-hidden', 'true')
  // the button fades to its colour, so read the final one instead of the current one
  el.style.transition = 'none'; const c = getComputedStyle(el); g.style.background = c.backgroundColor; g.style.borderRadius = c.borderRadius; el.style.transition = ''
  Object.assign(g.style, { left: to.x + 'px', top: to.y + 'px', width: to.w + 'px', height: to.h + 'px' })
  host.append(g); el.classList.add('gliding')
  const done = () => { g.remove(); el.classList.remove('gliding') }
  g.animate([{ transform: `translate(${from.x - to.x}px, ${from.y - to.y}px)`, width: from.w + 'px', height: from.h + 'px' }, { transform: 'none', width: to.w + 'px', height: to.h + 'px' }], { duration: 260, easing: EASE }).finished.then(done, done); setTimeout(done, 400)
}
