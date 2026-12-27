// Smooth scrolling everywhere: each notch of the mouse wheel moves a goal and the page glides after it.
// Touchpads already scroll smoothly and are left alone.
const calm = matchMedia('(prefers-reduced-motion: reduce)'), moving = new Map(), TAU = 85; let frame = 0, before = 0
const end = (el, x) => x ? el.scrollWidth - el.clientWidth : el.scrollHeight - el.clientHeight, key = x => x ? 'scrollLeft' : 'scrollTop'
const can = (el, x, by) => { if (end(el, x) < 2) return false; const o = getComputedStyle(el)[x ? 'overflowX' : 'overflowY']; if (o !== 'auto' && o !== 'scroll') return false; const m = moving.get(el), at = m && m.x === x ? m.goal : el[key(x)]; return by < 0 ? at > .5 : at < end(el, x) - 1 }
export function glideTo(el, goal, x = false) {
  let m = moving.get(el); if (!m || m.x !== x) moving.set(el, m = { x, at: el[key(x)], seen: el[key(x)] }); m.goal = Math.max(0, Math.min(end(el, x), goal)); if (!frame) { before = performance.now(); frame = requestAnimationFrame(step) }
}
function step(now) {
  const k = 1 - Math.exp(-Math.min(50, Math.max(1, now - before)) / TAU); before = now
  for (const [el, m] of moving) {
    const p = key(m.x), real = el[p]; if (!el.isConnected) { moving.delete(el); continue } if (Math.abs(real - m.seen) > 1) { m.goal += real - m.seen; m.at += real - m.seen } // the page itself moved, for example because something above it grew
    m.goal = Math.max(0, Math.min(end(el, m.x), m.goal)); m.at += (m.goal - m.at) * k; const done = Math.abs(m.goal - m.at) < .6; el[p] = done ? m.goal : m.at; m.seen = el[p]; if (done) moving.delete(el)
  } frame = moving.size ? requestAnimationFrame(step) : 0
}
addEventListener('wheel', e => {
  if (calm.matches || e.ctrlKey || e.defaultPrevented || !e.deltaY && !e.deltaX) return; if (e.deltaX && e.deltaY || (e.wheelDeltaY || e.wheelDeltaX) % 120) return
  const by = (e.deltaY || e.deltaX) * (e.deltaMode === 1 ? 33 : e.deltaMode === 2 ? 600 : 1) * 1.15, side = e.shiftKey || !e.deltaY
  for (let el = e.target; el instanceof Element; el = el.parentElement) { const x = side || el.matches('.th, .tabs, .toc'); if (can(el, x, by)) { e.preventDefault(); const m = moving.get(el); glideTo(el, (m && m.x === x ? m.goal : el[key(x)]) + by, x); return } if (moving.has(el) || el.localName === 'dialog') { e.preventDefault(); return } }
}, { passive: false })
addEventListener('pointerdown', () => moving.clear(), true) // holding the scroll bar or clicking stops the glide
addEventListener('keydown', e => {
  const n = { PageDown: 1, PageUp: -1, Home: -1e6, End: 1e6 }[e.key]; if (!n || calm.matches || e.ctrlKey || e.altKey || e.shiftKey || /^(input|select|textarea)$/.test(e.target.localName) || document.querySelector('.menu')) return
  const d = [...document.querySelectorAll('dialog[open]')].at(-1), el = (d ?? document).querySelector(d ? '.pg, .mb' : '.page > .scroll'); if (!el) return; e.preventDefault(); glideTo(el, (moving.get(el)?.goal ?? el.scrollTop) + n * el.clientHeight * .88)
})
