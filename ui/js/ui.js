import { h, icon, iconButton } from './util.js'
// The window does everything that touches files or starts games. In a plain browser a pretend one is used (dev/mock.js).
const wv = window.chrome?.webview, waiting = new Map(), listeners = {}; let seq = 0, mock
const heard = m => { if (m.id) { const w = waiting.get(m.id); waiting.delete(m.id); if (m.error) w?.[1](new Error(m.error)); else w?.[0](m.result) } else listeners[m.type]?.(m.data) }
wv?.addEventListener('message', e => heard(e.data))
export async function call(name, args = {}) {
  if (!wv) return (mock ??= await import('/mock.js')).call(name, args, heard)
  return new Promise((ok, no) => { waiting.set(++seq, [ok, no]); wv.postMessage({ id: seq, name, args }) })
}
export const listen = (type, fn) => { listeners[type] = fn }

const toasts = h('div', { class: 'toasts', role: 'status', popover: 'manual' }); document.body.append(toasts)
export function toast(text, bad) {
  const t = h('div', { class: 'toast' + (bad ? ' bad' : '') }, text); toasts.append(t)
  if (toasts.matches(':popover-open')) toasts.hidePopover(); toasts.showPopover() // stays above open dialogs
  setTimeout(() => { t.remove(); if (!toasts.childElementCount && toasts.matches(':popover-open')) toasts.hidePopover() }, bad ? 7000 : 3500)
}
/** Runs an action. When it did not work, the reason is shown. */
export async function attempt(promise) { try { return (await promise) ?? true } catch (e) { toast(e.message || 'That did not work', true); return false } }
export function confirm(title, text, button, done) { const d = modal(title, h('div', { class: 'mb' }, h('p', {}, text)), [h('button', { class: 'btn', onclick: () => d.close() }, 'Cancel'), h('button', { class: 'btn danger', onclick: () => { d.close(); done() } }, button)], 'small') }

export function modal(title, body, foot, cls = '') {
  const back = document.activeElement
  const d = h('dialog', { class: cls, 'aria-label': title }, h('div', { class: 'mh' }, h('h2', {}, title), iconButton('x', 'Close', () => d.close())), body, foot && h('div', { class: 'mf' }, foot))
  let downOutside = false
  d.addEventListener('pointerdown', e => { downOutside = e.target === d })
  d.addEventListener('click', e => { if (e.target === d && downOutside) d.close() })
  d.addEventListener('close', () => { d.remove(); back?.focus?.({ preventScroll: true }) })
  document.body.append(d); d.showModal(); return d
}
export function prompt(title, label, value, button, done) {
  const input = h('input', { class: 'in', value, spellcheck: 'false' })
  const go = () => { const v = input.value.trim(); if (v) { d.close(); done(v) } }
  input.addEventListener('keydown', e => { if (e.key === 'Enter') go() })
  const d = modal(title, h('div', { class: 'mb' }, h('label', { class: 'lab' }, label, input)), [h('button', { class: 'btn', onclick: () => d.close() }, 'Cancel'), h('button', { class: 'btn main', onclick: go }, button)])
  input.focus(); input.select()
}

let open = null
export function closeMenu() { open?.(); open = null }
/** items: [icon, label, action, key?, bad?] | '-' | 'text' */
export function menu(x, y, items, opener) {
  closeMenu(); const back = document.activeElement
  const el = h('div', { class: 'menu', role: 'menu' }, items.filter(Boolean).map(i => i === '-' ? h('hr') : typeof i === 'string' ? h('p', {}, i)
    : h('button', { role: 'menuitem', class: i[4] ? 'bad' : '', onclick: () => { closeMenu(); i[2]() } }, icon(i[0], 18), h('span', {}, i[1]), i[3] && h('span', { class: 'k' }, i[3]))))
  document.body.append(el); opener?.setAttribute('aria-expanded', 'true')
  const r = { width: el.offsetWidth, height: el.offsetHeight }
  el.style.left = Math.max(8, Math.min(x, innerWidth - r.width - 8)) + 'px'; el.style.top = Math.max(8, Math.min(y, innerHeight - r.height - 8)) + 'px'
  const out = e => { if (!el.contains(e.target)) { closeMenu(); if (opener?.contains(e.target)) { e.stopPropagation(); e.preventDefault() } } }
  const key = e => {
    const b = [...el.querySelectorAll('button')], i = b.indexOf(document.activeElement)
    if (e.key === 'Escape') { closeMenu(); back?.focus?.() } else if (e.key === 'ArrowDown') b[(i + 1) % b.length].focus(); else if (e.key === 'ArrowUp') b[(i - 1 + b.length) % b.length].focus(); else if (e.key === 'Tab') closeMenu(); else if (e.key !== 'Enter' && e.key !== ' ') return; else { e.stopPropagation(); return }
    e.preventDefault(); e.stopPropagation()
  }
  document.addEventListener('pointerdown', out, true); document.addEventListener('keydown', key, true); addEventListener('blur', closeMenu)
  open = () => { el.remove(); opener?.removeAttribute('aria-expanded'); document.removeEventListener('pointerdown', out, true); document.removeEventListener('keydown', key, true); removeEventListener('blur', closeMenu) }
  el.querySelector('button')?.focus({ preventScroll: true })
}
