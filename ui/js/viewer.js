// Pictures in full size, with arrows to go through them
import { h, icon, iconButton } from './util.js'
/** list: { url, full, title, text }. tools(item, close) gives extra buttons. */
export function viewer(list, at = 0, tools) {
  const back = document.activeElement, img = h('img', { alt: '', draggable: 'false' }), name = h('b'), text = h('span'), num = h('small'), extra = h('div', { class: 'vt' }), many = list.length > 1, thumbs = h('div', { class: 'th' })
  const side = (cls, ic, label, by) => h('button', { class: 'ar ' + cls, 'aria-label': label, title: label, onclick: () => go(by) }, icon(ic, 26))
  const d = h('dialog', { class: 'view', 'aria-label': 'Pictures' }, h('div', { class: 'vh' }, h('div', { class: 'vn' }, name, text), num, extra, iconButton('x', 'Close', () => d.close())), h('div', { class: 'stage' }, img, many && side('l', 'back', 'Previous', -1), many && side('r', 'next', 'Next', 1)), many && thumbs)
  function go(by) { at = (at + by + list.length) % list.length; show(by) }
  function show(by = 0) {
    const p = list[at], full = p.full || p.url; img.src = p.url; img.alt = name.textContent = p.title || ''; text.textContent = p.text || ''; num.textContent = many ? `${at + 1} of ${list.length}` : ''; extra.replaceChildren(...(tools?.(p, () => d.close()) ?? []))
    if (full !== p.url) { const big = new Image(); big.onload = () => { if (list[at] === p) img.src = full }; big.src = full } if (many) for (const n of [1, -1]) new Image().src = list[(at + n + list.length) % list.length].url
    if (!matchMedia('(prefers-reduced-motion: reduce)').matches) img.animate([{ opacity: 0, translate: by * 40 + 'px 0' }, { opacity: 1, translate: '0 0' }], { duration: 180, easing: 'ease-out' }); [...thumbs.children].forEach((b, i) => { b.ariaCurrent = String(i === at) }); thumbs.children[at]?.scrollIntoView({ block: 'nearest', inline: 'center' })
  }
  if (many) thumbs.append(...list.map((p, i) => h('button', { 'aria-label': p.title || `Picture ${i + 1}`, onclick: () => { const by = Math.sign(i - at); at = i; show(by) } }, h('img', { src: p.url, alt: '', loading: 'lazy' }))))
  d.addEventListener('keydown', e => { if (many && (e.key === 'ArrowRight' || e.key === 'ArrowLeft')) { e.preventDefault(); go(e.key === 'ArrowRight' ? 1 : -1) } }); d.addEventListener('click', e => { if (e.target === d || e.target.className === 'stage') d.close() }); d.addEventListener('close', () => { d.remove(); back?.focus?.({ preventScroll: true }) })
  document.body.append(d); d.showModal(); show(); return d
}
