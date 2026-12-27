// What the whole interface knows, and small things that every page uses
import { h, icon } from './util.js'
import { call, attempt, toast, prompt, confirm, menu } from './ui.js'
import { LOADERS } from './api.js'
export const state = { games: [], running: new Map(), accounts: [], ready: false }, app = { go() {}, draw() {} }
export async function refresh() { const r = await call('games'); state.games = r.games; state.running = new Map(r.running.map(x => [x.id, x])); state.accounts = r.accounts; state.ready = true; app.draw() }
export const game = id => state.games.find(g => g.id === id), sub = g => `${g.loader ? LOADERS[g.loader] + ' ' : 'Minecraft '}${g.mc}`
export async function play(g, extra = {}) {
  if (state.running.has(g.id)) { if (state.running.get(g.id).state === 'running') confirm('Stop this game?', 'Minecraft closes right away. Anything since the last save in your world is lost.', 'Stop', () => attempt(call('stop', { id: g.id }))); else attempt(call('stop', { id: g.id })); return }
  if (!state.accounts.length) { app.signIn(g); return } state.running.set(g.id, { id: g.id, state: 'starting', text: 'Getting ready' }); app.draw(); if (!await attempt(call('play', { id: g.id, ...extra }))) { state.running.delete(g.id); app.draw() }
}
export function playButton(g) { const r = state.running.get(g.id); return h('button', { class: 'btn main play' + (r ? ' stopit' : ''), onclick: e => { e.stopPropagation(); play(g) } }, r?.state === 'starting' ? h('span', { class: 'spin', style: { display: 'grid' } }, icon('refresh')) : icon(r ? 'stop' : 'play'), r ? (r.state === 'starting' ? 'Cancel' : 'Stop') : 'Play') }
export const doing = g => { const r = state.running.get(g.id); return !r ? '' : r.state === 'running' ? 'Playing now' : r.text || 'Getting ready' }
export function gameMenu(g, x, y, opener) {
  const busy = state.running.has(g.id); menu(x, y, [['play', 'Play', () => play(g)].slice(0, busy ? 0 : 3), ['folder', 'Open folder', () => attempt(call('show', { id: g.id }))], ['pen', 'Rename', () => prompt('Rename', 'Name', g.name, 'Save', async name => { if (await attempt(call('edit', { id: g.id, name }))) refresh() })], ['tag', 'Put in a group', () => prompt('Group', 'Name of the group. Use a - for none.', g.group || '', 'Save', async v => { if (await attempt(call('edit', { id: g.id, group: v === '-' ? '' : v }))) refresh() })], ['copy', 'Make a copy', () => prompt('Make a copy', 'Name of the copy', g.name + ' copy', 'Copy', async name => { toast('Copying…'); if (await attempt(call('duplicate', { id: g.id, name }))) { toast('Copied'); refresh() } })], '-', ['trash', 'Remove', () => confirm(`Remove ${g.name}?`, 'The game with its worlds and mods goes to the recycle bin.', 'Remove', async () => { if (await attempt(call('remove', { id: g.id }))) { toast('Moved to the recycle bin'); app.go('library'); refresh() } }), null, true]].filter(i => i.length), opener)
}
export const field = (placeholder, value, on) => { const i = h('input', { placeholder, value, spellcheck: 'false', 'aria-label': placeholder }); let t; i.addEventListener('input', () => { clearTimeout(t); t = setTimeout(() => on(i.value.trim()), 220) }); return h('label', { class: 'find' }, icon('search'), i) }
export const select = (label, value, options, on) => h('select', { 'aria-label': label, onchange: e => on(e.target.value) }, options.map(([v, n]) => h('option', { value: v, selected: v === value }, n)))
export const pic = (url, fallback = 'box') => h('span', { class: 'ic' }, url && /^https:\/\/cdn\.modrinth\.com\//.test(url) ? h('img', { src: url, alt: '', loading: 'lazy', onerror: e => e.target.replaceWith(icon(fallback)) }) : icon(fallback))
export const blank = (art, title, text, ...kids) => h('div', { class: 'blank' }, art, h('h2', {}, title), h('p', {}, text), kids)
