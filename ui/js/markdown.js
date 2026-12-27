// Shows a description from Modrinth: Markdown mixed with HTML. It is read in a document that can't run anything,
// then rebuilt from a short list of harmless elements. Nothing else gets through.
import { h, icon } from './util.js'
import { call } from './ui.js'
import { viewer } from './viewer.js'

const KNOWN = 'a abbr article aside b big blockquote br center code dd del details div dl dt em figcaption figure font footer h1 h2 h3 h4 h5 h6 header hr i iframe img ins kbd li map area mark nav ol p picture pre s section small source span strike strong sub summary sup table tbody td tfoot th thead tr tt u ul video'.split(' ')
const BLOCK = /^ {0,3}<(\/?)(article|aside|blockquote|center|details|div|dl|dd|dt|figure|figcaption|footer|h[1-6]|header|hr|iframe|li|nav|ol|p|pre|section|summary|table|tbody|td|tfoot|th|thead|tr|ul|video)\b/i
const TAG = /<\/?([a-z][a-z0-9-]*)(?:\s(?:"[^"]*"|'[^']*'|[^>"'])*)?\/?>/gi, ITEM = /^( {0,3})([-*+]|\d{1,9}[.)])(\s+|$)/, FENCE = /^ {0,3}(```+|~~~+)/, LINE = /^ {0,3}([-*_])(\s*\1){2,}\s*$/
const esc = s => s.replace(/&(?!#?\w+;)/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;')

function inline(text, refs) {
  const kept = [], keep = s => '\0' + (kept.push(s) - 1) + '\0', target = '\\(\\s*<?([^\\s)>]*(?:\\([^\\s)]*\\)[^\\s)>]*)*)>?(?:\\s+["\'(][^)]*)?\\s*\\)'
  let t = text.replace(/(`+)([\s\S]*?[^`])\1(?!`)/g, (m, q, c) => keep(`<code>${esc(c.trim()).replace(/&amp;(?=#?\w+;)/g, '&amp;amp;')}</code>`)).replace(/\\([!-/:-@[-`{-~])/g, (m, c) => keep(esc(c)))
    .replace(/<(https?:\/\/[^>\s]+)>/g, (m, u) => keep(`<a href="${esc(u)}">${esc(u)}</a>`)).replace(TAG, (m, n) => keep(KNOWN.includes(n.toLowerCase()) ? m : esc(m))).replace(/</g, '&lt;')
  const ref = k => refs[k.toLowerCase().trim()], img = (alt, u) => keep(`<img alt="${esc(alt)}" src="${esc(u)}">`), link = (l, u) => keep(`<a href="${esc(u)}">`) + l + keep('</a>')
  t = t.replace(new RegExp('!\\[([^\\]]*)\\]' + target, 'g'), (m, a, u) => img(a, u)).replace(/!\[([^\]]*)\]\[([^\]]*)\]/g, (m, a, k) => ref(k || a) ? img(a, ref(k || a)) : '').replace(new RegExp('\\[((?:[^\\[\\]]|\\[[^\\[\\]]*\\])*)\\]' + target, 'g'), (m, l, u) => link(l, u)).replace(/\[([^\[\]]+)\](?:\[([^\]]*)\])?/g, (m, l, k) => ref(k || l) ? link(l, ref(k || l)) : m)
    .replace(/(^|[\s(])(https?:\/\/[^\s<\0]*[^\s<\0.,;:!?)*_])/g, (m, a, u) => a + keep(`<a href="${esc(u)}">${esc(u)}</a>`))
    .replace(/\*\*\*(?=\S)([\s\S]*?\S)\*\*\*/g, '<b><i>$1</i></b>').replace(/\*\*(?=\S)([\s\S]*?\S)\*\*/g, '<b>$1</b>').replace(/(^|[^\w])__(?=\S)([\s\S]*?\S)__(?!\w)/g, '$1<b>$2</b>').replace(/\*(?=[^\s*])([^*]*?[^\s*])\*/g, '<i>$1</i>').replace(/(^|[^\w])_(?=[^\s_])([^_]*?[^\s_])_(?!\w)/g, '$1<i>$2</i>').replace(/~~(?=\S)([\s\S]*?\S)~~/g, '<s>$1</s>').replace(/( {2,}|\\)\n/g, '<br>')
  while (/\0\d+\0/.test(t)) t = t.replace(/\0(\d+)\0/g, (m, n) => kept[n]); return t
}

function blocks(lines, refs) {
  let out = '', i = 0; const starts = l => FENCE.test(l) || /^ {0,3}#{1,6}(\s|$)/.test(l) || LINE.test(l) || /^ {0,3}>/.test(l) || BLOCK.test(l)
  while (i < lines.length) {
    const l = lines[i]; let m; if (!l.trim()) { i++; continue }
    if ((m = l.match(FENCE))) { const code = [], end = new RegExp('^ {0,3}' + m[1][0] + '{' + m[1].length + ',}\\s*$'); for (i++; i < lines.length && !end.test(lines[i]); i++) code.push(lines[i]); i++; out += `<pre>${code.join('\n').replace(/&/g, '&amp;').replace(/</g, '&lt;')}</pre>`; continue }
    if ((m = l.match(/^ {0,3}(#{1,6})(?:\s+(.*?))?(?:\s+#+)?\s*$/))) { out += `<h${m[1].length}>${inline(m[2] ?? '', refs)}</h${m[1].length}>`; i++; continue }
    if (LINE.test(l)) { out += '<hr>'; i++; continue }
    if (/^ {0,3}>/.test(l)) { const q = []; for (; i < lines.length && lines[i].trim() && (/^ {0,3}>/.test(lines[i]) || !starts(lines[i])); i++) q.push(lines[i].replace(/^ {0,3}> ?/, '')); out += `<blockquote>${blocks(q, refs)}</blockquote>`; continue }
    if (BLOCK.test(l)) { const raw = []; for (; i < lines.length && lines[i].trim(); i++) raw.push(lines[i]); out += raw.join('\n').replace(TAG, (t, n) => KNOWN.includes(n.toLowerCase()) ? t : esc(t)) + '\n'; continue }
    if ((m = l.match(ITEM))) {
      const num = /\d/.test(m[2]), items = []; let cur, gap = false, pad = 0
      for (; i < lines.length; i++) { const x = lines[i], k = x.match(ITEM); if (!x.trim()) { gap = true; cur.push(''); continue } if (cur && x.search(/\S/) >= pad) { cur.push(x.slice(pad)); gap = false } else if (k && !LINE.test(x) && /\d/.test(k[2]) === num) { pad = k[1].length + k[2].length + Math.min(k[3].length || 1, 4); items.push(cur = [x.slice(pad)]); gap = false } else if (!gap && !starts(x) && !k) cur.push(x.trim()); else break }
      out += `<${num ? 'ol' : 'ul'}>${items.map(c => { const b = blocks(c, refs), one = b.match(/^<p>((?:(?!<\/?p>)[\s\S])*)<\/p>/); return `<li>${one ? one[1] + b.slice(one[0].length) : b}</li>` }).join('')}</${num ? 'ol' : 'ul'}>`; continue
    }
    if (l.includes('|') && /^\s*\|?\s*:?-+:?\s*(\|\s*:?-+:?\s*)*\|?\s*$/.test(lines[i + 1] ?? '') && lines[i + 1].includes('|')) { const cells = r => r.trim().replace(/^\||\|$/g, '').split(/(?<!\\)\|/).map(c => inline(c.trim(), refs)); out += `<table><tr>${cells(l).map(c => `<th>${c}</th>`).join('')}</tr>`; for (i += 2; i < lines.length && lines[i].includes('|'); i++) out += `<tr>${cells(lines[i]).map(c => `<td>${c}</td>`).join('')}</tr>`; out += '</table>'; continue }
    const p = [l]; for (i++; i < lines.length && lines[i].trim() && !starts(lines[i]) && !ITEM.test(lines[i]); i++) p.push(lines[i]); const u = lines[i]?.match(/^ {0,3}(=+|-+)\s*$/); if (u) { i++; out += `<h${u[1][0] === '=' ? 1 : 2}>${inline(p.join('\n'), refs)}</h${u[1][0] === '=' ? 1 : 2}>` } else out += `<p>${inline(p.map((x, n) => n ? x.trimStart() : x.trim()).join('\n'), refs)}</p>`
  } return out
}

const web = (u, base = 'https://modrinth.com') => { try { const x = new URL(u, base); if (x.protocol === 'http:') x.protocol = 'https:'; return x.protocol === 'https:' ? x.href : null } catch { return null } }
// Well-known picture sites are asked directly, all others through wsrv.nl. When one way fails, the other one is tried.
const DIRECT = /^https:\/\/(cdn\.modrinth\.com|wsrv\.nl|(i\.)?imgur\.com|github\.com|[\w-]+\.githubusercontent\.com|[\w-]+\.github\.io|gitlab\.com|cdn\.jsdelivr\.net|img\.shields\.io|i\.postimg\.cc|i\.ibb\.co|media\.forgecdn\.net|upload\.wikimedia\.org|i\.ytimg\.com)\//
const relay = x => 'https://wsrv.nl/?n=-1&url=' + encodeURIComponent(x)
export const picture = u => { const x = web(u); return !x ? null : DIRECT.test(x) ? x : relay(x) }
const SAME = { b: 'strong', strong: 'strong', i: 'em', em: 'em', u: 'u', ins: 'u', s: 's', del: 's', strike: 's', sub: 'sub', sup: 'sup', code: 'code', tt: 'code', kbd: 'code', pre: 'pre', blockquote: 'blockquote', ul: 'ul', ol: 'ol', li: 'li', details: 'details', summary: 'summary', table: 'table', thead: 'thead', tbody: 'tbody', tfoot: 'tfoot', tr: 'tr', td: 'td', th: 'th', h1: 'h2', h2: 'h2', h3: 'h3', h4: 'h4', h5: 'h4', h6: 'h4', p: 'p', div: 'div', center: 'div', section: 'div', figure: 'div', figcaption: 'div', mark: 'mark', small: 'small' }
export function markdown(src) {
  const refs = {}, lines = []; let fence = false
  for (const l of src.replace(/\0/g, '').replace(/\r\n?/g, '\n').replace(/<!--[\s\S]*?-->/g, '').replace(/\t/g, '    ').split('\n')) { if (FENCE.test(l)) fence = !fence; const m = !fence && l.match(/^ {0,3}\[([^\]]+)\]:\s*<?(\S+?)>?(\s+["'(].*)?$/); if (m) refs[m[1].toLowerCase().trim()] ??= m[2]; else lines.push(l) }
  const doc = new DOMParser().parseFromString(blocks(lines, refs), 'text/html'), pics = []
  function build(from, to, linked) {
    for (const n of from.childNodes) {
      if (n.nodeType === 3) { to.append(n.data); continue } if (n.nodeType !== 1) continue; const t = n.localName, mid = t === 'center' || n.getAttribute('align') === 'center' || /text-align:\s*center/.test(n.getAttribute('style') ?? '')
      if (t === 'br' || t === 'hr') to.append(h(t))
      else if (t === 'img') { const u = picture(n.getAttribute('src') ?? ''); if (!u) continue; const alt = n.getAttribute('alt') ?? '', w = n.getAttribute('width') ?? '', me = { url: u, full: u, title: alt }, i = h('img', { referrerpolicy: 'no-referrer', loading: 'lazy', src: u, alt, style: /^\d{1,4}(px|%)?$/.test(w) ? { [/%/.test(w) || parseInt(w) > 200 ? 'max-width' : 'width']: /%/.test(w) ? '100%' : parseInt(w) + 'px' } : null, onerror: () => { const second = relay(web(n.getAttribute('src'))); if (i.src !== second && !u.startsWith('https://wsrv.nl/')) { me.url = me.full = i.src = second; return } const k = pics.indexOf(me); if (k >= 0) pics.splice(k, 1); i.dispatchEvent(new Event('gone')); if (i.isConnected && !i.closest('.strip, .media')) i.replaceWith(linked ? alt || web(n.getAttribute('src')).split('/')[2] : h('span', { class: 'nopic' }, icon('image', 18), alt || 'This picture could not be loaded')) } }); if (!linked) { pics.push(me); i.classList.add('zoom'); i.addEventListener('click', () => viewer(pics, pics.indexOf(me))) } to.append(i) }
      else if (t === 'a') { const u = n.hasAttribute('href') && !n.getAttribute('href').startsWith('#') && web(n.getAttribute('href')); if (!u) { build(n, to, linked); continue } const a = h('a', { title: u, tabindex: '0', role: 'link', onclick: () => call('browse', { url: u }), onkeydown: e => { if (e.key === 'Enter') call('browse', { url: u }) } }); build(n, a, true); to.append(a) }
      else if (t === 'iframe') { const v = (n.getAttribute('src') ?? '').match(/youtube(?:-nocookie)?\.com\/embed\/([\w-]{11})/); if (v) to.append(h('button', { class: 'vid', 'data-url': 'https://www.youtube.com/watch?v=' + v[1], 'aria-label': 'Watch the video on YouTube', onclick: () => call('browse', { url: 'https://www.youtube.com/watch?v=' + v[1] }) }, h('img', { src: picture(`https://i.ytimg.com/vi/${v[1]}/hqdefault.jpg`), alt: '', loading: 'lazy' }), h('span', {}, icon('play', 18), 'Watch on YouTube'))) }
      else if (SAME[t]) { const e = h(SAME[t], { class: mid ? 'mid' : null }); build(n, e, linked); if (e.childNodes.length || t === 'td') to.append(t === 'table' ? h('div', { class: 'tbl' }, e) : e) }
      else if (!['script', 'style', 'template', 'svg', 'math', 'object', 'embed', 'video', 'audio', 'noscript', 'title', 'textarea'].includes(t)) build(n, to, linked)
    }
  }
  const el = h('div', { class: 'md' }); build(doc.body, el, false); return el
}
