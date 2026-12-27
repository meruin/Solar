import { h, icon } from './util.js'
import { call, modal, toast, attempt } from './ui.js'
import { versions, loaderVersions, LOADERS } from './api.js'
import { refresh, app } from './state.js'
/** One dialog for a new game and for changing the version of an existing one */
export async function versionDialog(g) {
  let mc = g?.mc, loader = g?.loader ?? '', build = g?.loaderVersion ?? '', snaps = false, all = [], builds = [], touched = !!g, busy = false
  const name = h('input', { class: 'in', value: g?.name ?? '', maxlength: '60', placeholder: 'My world', spellcheck: 'false', oninput: () => { touched = true } }), sel = h('select', { 'aria-label': 'Minecraft version', onchange: () => { mc = sel.value; load() } }), pick = h('div', { class: 'pick' }), extra = h('select', { 'aria-label': 'Loader version', onchange: () => { build = extra.value } }), extraBox = h('label', { class: 'lab', hidden: true }, 'Loader version', extra), note = h('p', { class: 'note' })
  const snap = h('label', { class: 'chk' }, h('input', { type: 'checkbox', class: 'sw', onchange: e => { snaps = e.target.checked; list() } }), h('span', {}, 'Show snapshots and old versions'))
  const go = h('button', { class: 'btn main', disabled: true, onclick: async () => { if (busy) return; busy = true; const v = { mc, loader, version: loader ? build : '' }; const ok = await attempt(g ? call('version', { id: g.id, ...v }) : call('create', { name: name.value.trim() || auto(), ...v })); busy = false; if (!ok) return; d.close(); await refresh(); if (!g) app.go('game', ok); toast(g ? 'Version changed' : 'Your game is ready') } }, g ? 'Change' : 'Create')
  const d = modal(g ? 'Change version' : 'New game', h('div', { class: 'mb' }, !g && h('label', { class: 'lab' }, 'Name', name), h('label', { class: 'lab' }, 'Minecraft version', sel), snap, h('div', { class: 'lab' }, 'Mods', pick), extraBox, note, g && h('p', { class: 'note' }, 'Going to an older version can break your worlds. Make a copy of the game first.')), [!g && h('button', { class: 'btn', style: { 'margin-right': 'auto' }, onclick: async () => { d.close(); const r = await attempt(call('importFile')); if (r === 'prism') toast('Finish the import in the Prism window'); else if (typeof r === 'string') { await refresh(); app.go('game', r); toast('Your game is ready') } } }, icon('folder', 18), 'From a file'), h('button', { class: 'btn', onclick: () => d.close() }, 'Cancel'), go])
  const auto = () => `${loader ? LOADERS[loader] : 'Minecraft'} ${mc}`
  const list = () => { const l = all.filter(v => snaps || v.type === 'release' || v.version === mc); sel.replaceChildren(...l.map(v => h('option', { value: v.version, selected: v.version === mc }, v.version + (v.type === 'release' ? '' : v.type === 'snapshot' ? '  snapshot' : '  old')))) }
  function draw() { pick.replaceChildren(...[['', 'None', 'Plain game'], ['fabric', 'Fabric', 'Light, popular'], ['neoforge', 'NeoForge', 'Big mods'], ['forge', 'Forge', 'Older mods'], ['quilt', 'Quilt', 'Like Fabric']].map(([k, n, t]) => h('button', { type: 'button', 'aria-pressed': String(k === loader), onclick: () => { loader = k; build = ''; load() } }, n, h('small', {}, t)))); if (!g) name.placeholder = mc ? auto() : '' }
  let turn = 0
  async function load() {
    draw(); const my = ++turn; go.disabled = true; note.textContent = ''; extraBox.hidden = true; if (!loader) { go.disabled = false; return } note.textContent = 'Looking for a matching version…'
    try { builds = await loaderVersions(loader, mc) } catch (e) { if (my === turn) note.textContent = e.message; return } if (my !== turn) return
    if (!builds.length) { note.textContent = `${LOADERS[loader]} doesn't support Minecraft ${mc}.`; return } if (!builds.some(b => b.version === build)) build = builds[0].version
    extra.replaceChildren(...builds.slice(0, 80).map((b, i) => h('option', { value: b.version, selected: b.version === build }, b.version + (i === 0 ? '  best' : '')))); extraBox.hidden = false; note.textContent = ''; go.disabled = false
  }
  draw(); if (!g) name.focus(); try { all = await versions() } catch { note.textContent = 'The list of versions could not be loaded. Check your internet connection.'; return } mc ??= (all.find(v => v.recommended) ?? all.find(v => v.type === 'release')).version; list(); load()
}
