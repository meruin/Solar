// Every game without a picture of its own gets a small planet. The same name always gives the same planet.
import { h } from './util.js'
const NS = 'http://www.w3.org/2000/svg', SKY = [['#ffd98a', '#f08a3c', '#8a2f3f'], ['#9be8ff', '#3f86e0', '#2a2f86'], ['#c9f5a6', '#4fae6b', '#1d5a58'], ['#ffc4dc', '#e0609a', '#6a2a7a'], ['#e3d0ff', '#8f6be8', '#3a2a80'], ['#fff0c9', '#d9a860', '#7a4a34'], ['#b8f5e6', '#35b0a4', '#1b4a72'], ['#ffb9a0', '#e2553f', '#6d1f3c']]
let n = 0
const s = (tag, a, ...kids) => { const e = document.createElementNS(NS, tag); for (const k in a) e.setAttribute(k, a[k]); e.append(...kids); return e }
export function planet(seed) {
  let x = 2166136261; for (const c of String(seed)) x = Math.imul(x ^ c.charCodeAt(0), 16777619); const r = () => { x = Math.imul(x ^ x >>> 15, 2246822519); x ^= x >>> 13; return (x >>> 0) / 4294967296 }; r(); r()
  const [a, b, c] = SKY[Math.floor(r() * SKY.length)], id = 'p' + ++n, tilt = -35 + r() * 40, ring = r() < .4, R = ring ? 31 : 40, land = r() < .5, shapes = []
  if (land) for (let i = 0; i < 6; i++) shapes.push(s('ellipse', { cx: 18 + r() * 64, cy: 18 + r() * 64, rx: 6 + r() * 13, ry: 4 + r() * 8, fill: i % 2 ? c : a, opacity: .38 }))
  else for (let i = 0, y = 14; y < 88; i++) { const t = 4 + r() * 9; shapes.push(s('rect', { x: -10, y, width: 120, height: t, fill: i % 2 ? c : a, opacity: .16 + r() * .24 })); y += t + 3 + r() * 7 }
  const defs = s('defs', {}, s('radialGradient', { id: id + 'g', cx: .32, cy: .26, r: .85 }, s('stop', { offset: 0, 'stop-color': a }), s('stop', { offset: .48, 'stop-color': b }), s('stop', { offset: 1, 'stop-color': c })), s('radialGradient', { id: id + 's', cx: .3, cy: .25, r: .85 }, s('stop', { offset: .45, 'stop-color': '#000', 'stop-opacity': 0 }), s('stop', { offset: 1, 'stop-color': '#05020c', 'stop-opacity': .62 })), s('clipPath', { id: id + 'c' }, s('circle', { cx: 50, cy: 50, r: R })), s('clipPath', { id: id + 'f' }, s('rect', { x: -10, y: 50, width: 120, height: 60 })))
  const arc = half => s('ellipse', { cx: 50, cy: 50, rx: 46, ry: 11, fill: 'none', stroke: a, 'stroke-width': 4.5, opacity: half ? .95 : .5, transform: `rotate(${tilt} 50 50)` })
  const el = s('svg', { viewBox: '0 0 100 100', class: 'pl', 'aria-hidden': 'true' }, defs, ...(ring ? [arc(0)] : []), s('g', { 'clip-path': `url(#${id}c)` }, s('rect', { width: 100, height: 100, fill: `url(#${id}g)` }), s('g', { transform: `rotate(${tilt} 50 50)` }, ...shapes), s('rect', { width: 100, height: 100, fill: `url(#${id}s)` })))
  if (ring) el.append(s('g', { transform: `rotate(${tilt} 50 50)` }, s('g', { 'clip-path': `url(#${id}f)` }, s('ellipse', { cx: 50, cy: 50, rx: 46, ry: 11, fill: 'none', stroke: a, 'stroke-width': 4.5 }))))
  return el
}
export const art = g => g.icon ? h('img', { class: 'pl', src: /^(https|data):/.test(g.icon) ? g.icon : 'https://icons.solar.example/' + g.icon.split('?').map((x, i) => i ? x : encodeURIComponent(x)).join('?'), alt: '', draggable: 'false', onerror: e => e.target.replaceWith(planet(g.id)) }) : planet(g.id)
