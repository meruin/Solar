import { h, icon } from './util.js'
import { pageIn, glide, spot } from './motion.js'
import { call, modal, toast, attempt } from './ui.js'
import { memory } from './game.js'
const ACCENTS = [['', 'Sun', '#ffab40'], ['#ff7d6b', 'Coral', '#ff7d6b'], ['#ff7ab2', 'Pink', '#ff7ab2'], ['#a98bff', 'Violet', '#a98bff'], ['#5fb4ff', 'Blue', '#5fb4ff'], ['#5fd38d', 'Green', '#5fd38d']]
export function applyLook() {
  const r = document.documentElement, t = localStorage.theme ?? 'dark'; r.dataset.theme = t === 'system' ? (matchMedia('(prefers-color-scheme: light)').matches ? 'light' : 'dark') : t; const a = localStorage.accent
  if (a) { r.style.setProperty('--accent', a); r.style.setProperty('--on-accent', '#140b0b') } else { r.style.removeProperty('--accent'); r.style.removeProperty('--on-accent') } call('theme', { dark: r.dataset.theme === 'dark' })
}
matchMedia('(prefers-color-scheme: light)').addEventListener('change', applyLook)
export async function openSettings(page = 'play') {
  const s = await attempt(call('settings')); if (!s) return; const save = async p => { if (await attempt(call('set', p))) Object.assign(s, p) }, opt = (t, n, c) => h(c?.type === 'checkbox' ? 'label' : 'div', { class: 'opt' }, h('div', {}, h('b', {}, t), n && h('small', {}, n)), c ?? '')
  const PAGES = {
    play: ['Playing', 'play', () => [memory('Memory for games', 'Used by every game without its own value', s.memory, s, v => save({ memory: v })), opt('Hide Solar while playing', 'It comes back when you close the game', h('input', { type: 'checkbox', class: 'sw', checked: s.hide, 'aria-label': 'Hide Solar while playing', onchange: e => save({ hide: e.target.checked }) }))]],
    look: ['Appearance', 'look', () => [opt('Theme', null, h('select', { 'aria-label': 'Theme', onchange: e => { localStorage.theme = e.target.value; applyLook() } }, [['dark', 'Dark'], ['light', 'Light'], ['system', 'Same as Windows']].map(([v, n]) => h('option', { value: v, selected: v === (localStorage.theme ?? 'dark') }, n)))), opt('Colour', null, h('div', { class: 'sw-row' }, ACCENTS.map(([v, n, c]) => h('button', { class: 'dot', style: { '--c': c }, title: n, 'aria-label': n, 'aria-pressed': String((localStorage.accent ?? '') === v), onclick: () => { if (v) localStorage.accent = v; else delete localStorage.accent; applyLook(); draw() } }))))]],
    more: ['Advanced', 'gear', () => [opt('Prism Launcher', 'Solar runs on it. Its own window has every setting there is.', h('button', { class: 'btn', onclick: () => attempt(call('openPrism')) }, 'Open')), opt('Folder with your games', s.folder, h('button', { class: 'btn', onclick: () => attempt(call('openData')) }, 'Open'))]],
    about: ['About', 'leaf', () => [opt('Solar Launcher ' + s.version.replace(/\.0$/, ''), 'A new interface for Prism Launcher. Signing in, Java, game files and starting the game are done by the original Prism Launcher.'), opt('Credits', 'Prism Launcher is made by the Prism Launcher contributors (prismlauncher.org) and is free software under the GNU GPL. Mods and packs come from Modrinth. Solar is not made or supported by them, by Mojang or by Microsoft.')]]
  }
  const nav = h('nav'), pg = h('div', { class: 'pg' }); function draw() { nav.replaceChildren(...Object.entries(PAGES).map(([id, [n, ic]]) => h('button', { class: 'nav' + (id === page ? ' on' : ''), onclick: () => { if (id === page) return; const from = spot(nav.querySelector('.on')); page = id; draw(); glide(nav, from, nav.querySelector('.on')); pageIn(pg) } }, icon(ic), h('span', {}, n)))); pg.replaceChildren(...PAGES[page][2]()) } draw(); modal('Settings', h('div', { class: 'cols' }, nav, pg), null, 'set')
}
