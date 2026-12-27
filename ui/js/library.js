import { h, icon, ago, hours } from './util.js'
import { art, planet } from './planet.js'
import { state, app, sub, play, playButton, doing, gameMenu, field, select, blank } from './state.js'
import { versionDialog } from './create.js'
let text = '', sort = localStorage.sort ?? 'last'
const SORT = { last: (a, b) => (b.last || b.created) - (a.last || a.created), name: (a, b) => a.name.localeCompare(b.name, undefined, { numeric: true }), played: (a, b) => b.played - a.played }
function card(g) {
  const r = state.running.get(g.id); return h('div', { class: 'card', tabindex: '0', role: 'button', 'aria-label': g.name, onclick: () => app.go('game', g.id), onkeydown: e => { if (e.key === 'Enter' && e.target === e.currentTarget) app.go('game', g.id) }, oncontextmenu: e => { e.preventDefault(); gameMenu(g, e.clientX, e.clientY) } }, art(g), h('b', { title: g.name }, g.name), h('small', {}, doing(g) || sub(g)),
    h('button', { class: 'go' + (r ? ' live' : ''), title: r ? 'Stop' : 'Play', 'aria-label': (r ? 'Stop ' : 'Play ') + g.name, onclick: e => { e.stopPropagation(); play(g) } }, r?.state === 'starting' ? h('span', { class: 'spin', style: { display: 'grid' } }, icon('refresh')) : icon(r ? 'stop' : 'play')))
}
export function library() {
  const body = h('div', { class: 'scroll' }), page = h('div', { class: 'page' }, h('div', { class: 'bar' }, h('h1', {}, 'Library'), field('Search your games', text, v => { text = v; draw() }), h('span', { class: 'space' }), h('div', { class: 'tools', style: { margin: 0 } }, select('Sort', sort, [['last', 'Last played'], ['name', 'Name'], ['played', 'Most played']], v => { localStorage.sort = sort = v; draw() })), h('button', { class: 'btn main', onclick: () => versionDialog() }, icon('plus'), 'New game')), body)
  function draw() {
    const top = body.scrollTop, all = [...state.games].sort(SORT[sort]); if (!state.ready) return
    if (!all.length) { body.replaceChildren(blank(planet('solar'), 'No games yet', 'Create your own, or pick a ready-made modpack.', h('div', { class: 'tools' }, h('button', { class: 'btn main', onclick: () => versionDialog() }, icon('plus'), 'New game'), h('button', { class: 'btn', onclick: () => app.go('discover') }, icon('globe'), 'Browse modpacks')))); return }
    const l = all.filter(g => !text || `${g.name} ${sub(g)} ${g.group}`.toLowerCase().includes(text.toLowerCase())), hero = !text && [...all].filter(g => g.last || state.running.has(g.id)).sort((a, b) => state.running.has(b.id) - state.running.has(a.id) || b.last - a.last)[0]
    const names = [...new Set(l.map(g => g.group))].sort((a, b) => !a - !b || a.localeCompare(b))
    body.replaceChildren(...[hero && h('div', { class: 'hero', onclick: () => app.go('game', hero.id) }, art(hero), h('div', { style: { 'min-width': 0 } }, h('small', {}, doing(hero) || 'Continue playing'), h('h2', {}, hero.name), h('p', {}, [sub(hero), hero.last && 'played ' + ago(hero.last), hours(hero.played) && hours(hero.played) + ' in total'].filter(Boolean).join('  ·  '))), playButton(hero)),
      ...names.flatMap(n => [names.length > 1 && h('div', { class: 'sect' }, n || 'Other games'), h('div', { class: 'grid' }, l.filter(g => g.group === n).map(card))]), !l.length && blank(icon('search', 40), 'No match', 'No game has this name.')].filter(Boolean)); body.scrollTop = top
  }
  draw(); return { el: page, draw }
}
