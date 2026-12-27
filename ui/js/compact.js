// Sorts a description from Modrinth into the same layout for every page:
// one row of videos, GIFs and pictures, then the text, buttons to other sites, banners
import { h, icon } from './util.js'
import { call } from './ui.js'
import { glideTo } from './scroll.js'
import { viewer } from './viewer.js'
const INLINE = /^(a|strong|em|u|s|sub|sup|code|small|mark|img|br|span|button)$/, bare = n => n.nodeType === 3 && !n.data.trim(), words = e => e.textContent.trim()
const list = e => !!e?.matches?.('ul, ol') && !e.querySelector('img, ul, ol, pre'), small = l => [...l.children].every(i => words(i).length < 44)
const label = e => !!e?.matches?.('p, h3, h4') && !e.querySelector('img') && words(e).length < 48

/** Loose text gets a line of its own */
function lines(box) {
  let run = []
  const close = before => {
    const p = run.some(n => !bare(n) && n.localName !== 'br') ? h('p', {}, run) : null
    if (!p) run.forEach(n => n.remove()); else if (before) before.before(p); else box.append(p)
    run = []
  }
  for (const n of [...box.childNodes]) { if (n.nodeType === 3 || INLINE.test(n.localName)) run.push(n); else close(n) }
  close()
}
/** Boxes that only exist for centring are taken apart, list items without a list get one */
function flatten(box) { lines(box); for (const e of [...box.children]) if (e.matches('div:not(.tbl)')) { flatten(e); e.replaceWith(...e.childNodes) } }

/** Short lists and foldouts go next to each other */
function fold(box) {
  for (const e of [...box.children]) {
    if (e.matches('details, blockquote')) { lines(e); fold(e) }
    if (e.matches('p, h2, h3, h4, blockquote') && !words(e) && !e.querySelector('img, button')) e.remove()
  }
  for (let e = box.firstElementChild; e; e = e.nextElementSibling) {
    if (e.matches('details') && e.nextElementSibling?.matches('details')) {
      const row = h('div', { class: 'folds' }); e.before(row); while (row.nextElementSibling?.matches('details')) row.append(row.nextElementSibling); e = row
    } else if (label(e) && list(e.nextElementSibling) && small(e.nextElementSibling)) {
      const groups = []; let x = e
      while (label(x) && list(x.nextElementSibling) && small(x.nextElementSibling)) { groups.push([x, x.nextElementSibling]); x = x.nextElementSibling.nextElementSibling }
      if (groups.length > 1) { const row = h('div', { class: 'cols2' }); e.before(row); row.append(...groups.map(g => h('div', {}, g))); e = row }
    } else if (list(e) && e.children.length > 5 && small(e)) e.classList.add('many')
  }
}

/** The topic a paragraph starts with, such as "🌲 The Talent Tree" in bold or underlined */
function topic(p) {
  if (!p.matches('p')) return null; const front = []
  for (const n of p.childNodes) { if (n.nodeType === 3 && !/[\p{L}\p{N}]/u.test(n.data)) { front.push(n); continue } const t = words(n); return n.nodeType === 1 && n.matches('strong, u') && t.length > 2 && t.length < 60 && !/[.!?]$/.test(t) ? [...front, n] : null }
  return null
}
/** Long parts with bold titles of their own become separate parts */
const alone = p => { const t = topic(p); return t && ![...p.childNodes].some(n => !t.includes(n) && words(n)) ? t : null }
const long = part => { let size = 0; return part.some(e => (size = topic(e) ? words(e).length : size + words(e).length) > 900) }
function split(part) {
  if (part.filter(alone).length < 2 || !long(part)) return [part]; const out = []; let now
  for (const e of part) { const t = alone(e); if (t && now?.length === 1 && now[0].matches('h2, h3')) now = null; if (t || !now) out.push(now = []); now.push(t ? h('h3', {}, t) : e) } return out
}
/** Small boxes next to each other, with as few gaps in the last row as possible */
function grid(cells) { const n = cells.length, per = n < 5 ? n : [4, 3].find(k => n % k === 0) ?? [4, 3].find(k => n % k > 1) ?? 4, el = h('div', { class: 'feats' }, cells); el.style.setProperty('--per', per); return el }
/** Three or more topics in one part become small boxes */
function topics(part) {
  if (part.filter(topic).length < 3 || long(part)) return part; const out = [], cells = []; let cell
  for (const e of part) {
    const t = topic(e); if (t) { const rest = [...e.childNodes].filter(n => !t.includes(n)); cell = h('div', { class: 'feat' }, h('h4', {}, t), rest.some(n => words(n)) && h('p', {}, rest)); cells.push(cell) } else if (cell) cell.append(e); else out.push(e)
  } return [...out, grid(cells)]
}
/** The whole text in one panel. Three or more short parts in a row become small boxes. */
function panel(el) {
  const parts = []; let now = null; const depth = p => p?.[0].localName.match(/^h([2-4])$/)?.[1] ?? 0
  for (const e of [...el.children]) { if (e.matches('hr')) { parts.push([e]); now = null; continue } if (!now || e.matches('h2, h3, h4')) parts.push(now = []); now.push(e) }
  const all = parts.flatMap(split), out = h('section', { class: 'sec desc' })
  const short = (p, i) => depth(p) && p.length > 1 && !(depth(all[i + 1]) > depth(p)) && p.slice(1).reduce((a, e) => a + words(e).length, 0) <= 420 && !p.some(e => e.matches('details, blockquote, .tbl, pre, .folds, .cols2, .many') || e.querySelector('img, pre, table')) && p.filter(topic).length < 3
  for (let i = 0; i < all.length;) {
    let j = i; while (j < all.length && short(all[j], j) && depth(all[j]) === depth(all[i])) j++
    if (j - i > 2) { out.append(grid(all.slice(i, j).map(([t, ...rest]) => h('div', { class: 'feat' }, h('h4', {}, [...t.childNodes]), rest)))); i = j } else out.append(...topics(all[i++]))
  }
  for (let e = out.firstElementChild; e; e = e.nextElementSibling) { // questions and answers written as quotes
    const run = []; for (let x = e; x?.matches('blockquote') && words(x).length <= 420 && !x.querySelector('pre, details, .tbl'); x = x.nextElementSibling) run.push(x)
    if (run.length > 2) { const spot = h('div'); e.before(spot); const g = grid(run.map(q => { const c = h('div', { class: 'feat' }, [...q.childNodes]); q.replaceWith(); return c })); spot.replaceWith(g); e = g }
  }
  for (const x of [...out.querySelectorAll(':scope > hr')]) if (!x.previousElementSibling || !x.nextElementSibling || x.previousElementSibling.matches('hr, .feats') || x.nextElementSibling.matches('h2')) x.remove()
  return out
}

const natural = (i, then) => i.complete && i.naturalWidth ? then() : i.addEventListener('load', then, { once: true })
const title = i => i.alt || i.dataset.head || ''
/** One row of videos and pictures. The last one shows how many more there are and opens them all. */
export function strip() {
  const el = h('div', { class: 'strip', hidden: true }), tiles = []; let wide = 0
  const layout = () => { const n = Math.max(2, Math.floor((wide + 12) / 300)), left = tiles.length - n; el.hidden = !tiles.length; el.style.gridTemplateColumns = `repeat(${Math.min(n, Math.max(1, tiles.length))}, minmax(0, 420px))`; tiles.forEach((t, i) => { const more = i === n - 1 && left > 0; t.b.hidden = i >= n; if (more) t.b.dataset.more = `+${left}`; else delete t.b.dataset.more; t.b.setAttribute('aria-label', more ? `${left} more pictures` : t.link ? 'Watch the video on YouTube' : t.title || 'Open picture') }) }
  const out = t => { const i = tiles.indexOf(t); if (i >= 0) { tiles.splice(i, 1); t.b.remove(); layout() } }
  const watch = url => call('browse', { url })
  const open = t => viewer(tiles.map(x => ({ url: x.img.src, full: x.full || x.img.src, title: x.title || (x.link ? 'Video' : ''), text: x.text, link: x.link })), tiles.indexOf(t), x => x.link ? [h('button', { class: 'btn', onclick: () => watch(x.link) }, icon('play', 18), 'Watch on YouTube')] : [])
  function add(img, full, text, link) {
    if (tiles.some(t => link ? t.link === link : t.img.src === img.src)) { img.remove(); return } const t = { img, full, text, link, title: title(img) }; img.loading = 'eager'; img.removeAttribute('style'); img.className = ''
    t.b = h('button', { title: t.title, class: link ? 'vid' : '', onclick: e => { e.stopPropagation(); if (link && !t.b.dataset.more) watch(link); else open(t) } }, img, link && h('span', {}, icon('play', 18), 'Watch on YouTube')); tiles.push(t); el.append(t.b); layout()
    if (link) return; img.addEventListener('gone', () => out(t)); natural(img, () => { const r = img.naturalWidth / img.naturalHeight; if (r > 7 || img.naturalHeight < 70) out(t); else if (r > 2.6 || r < 1.1) img.classList.add('whole') }) // lines and tiny icons are decoration
  }
  new ResizeObserver(e => { const w = e[0].contentRect.width; if (w && Math.abs(w - wide) > 1) { wide = w; layout() } }).observe(el); return { el, add, tiles, drop: i => { const t = tiles.find(x => x.img === i); if (t) out(t) } }
}

const VIDEO = /^https:\/\/(?:www\.|m\.)?(?:youtube(?:-nocookie)?\.com\/(?:watch\?(?:.*&)?v=|embed\/|shorts\/)|youtu\.be\/)([\w-]{11})/
export function arrange(el, project = {}, gallery = []) {
  flatten(el); for (const li of [...el.querySelectorAll(':scope > li')]) { const p = li.previousElementSibling; if (p?.matches('ul.own')) p.append(li); else { const u = h('ul', { class: 'own' }); li.before(u); u.append(li) } }
  const videos = [], gifs = [], still = [], pics = strip(), heads = new Set(), seen = new Set()
  const buttons = h('div', { class: 'links' }), banners = h('div', { class: 'banners' })
  for (const [k, n, i] of [['discord_url', 'Discord', 'user'], ['wiki_url', 'Wiki', 'doc'], ['source_url', 'Source code', 'folder'], ['issues_url', 'Report a problem', 'alert']]) if (/^https:/.test(project[k] ?? '')) { seen.add(project[k]); buttons.append(h('button', { class: 'btn', 'data-is': k.split('_')[0], title: project[k], onclick: () => call('browse', { url: project[k] }) }, icon(i, 18), n)) }
  const headOf = e => { let n = e; while (n.parentElement && n.parentElement !== el) n = n.parentElement; while (n && !/^h[1-4]$/.test(n.localName)) n = n.previousElementSibling; return n }
  for (const v of [...el.querySelectorAll('.vid')]) if (!v.closest('details')) { const n = headOf(v); if (n) heads.add(n); v.replaceWith(); videos.push([v.querySelector('img'), v.dataset.url]) }
  for (const i of [...el.querySelectorAll('img')]) {
    if (i.closest('details, li, .tbl, .vid')) continue; const a = i.closest('a'), head = headOf(i); if (head && !head.contains(i)) { heads.add(head); i.dataset.head = words(head) }
    if (a && a.parentElement && !words(a)) {
      const url = a.title, v = url.match(VIDEO)
      if (v) { a.replaceWith(); videos.push([i, url]) }
      else if (/\.(png|jpe?g|webp|gif)(\?|$)/i.test(url)) { a.replaceWith(); still.push(i) }
      else if (seen.has(url)) a.remove()
      else { seen.add(url); a.className = 'lk'; for (const k of ['discord', 'wiki']) if (`${i.alt} ${url}`.toLowerCase().includes(k)) buttons.querySelector(`[data-is=${k}]`)?.remove(); buttons.append(a); i.loading = 'eager'; i.addEventListener('gone', () => { if (!words(a)) a.textContent = i.alt || new URL(url).host }); natural(i, () => { const w = i.naturalWidth, t = i.naturalHeight; if (w >= 460 && t >= 60 && w / t > 1.6 && !i.style.width) banners.append(a); else if (w / t < 1.6) a.classList.add('tall') }) }
    } else if (a) continue
    else if (/\.gif(\?|$)/i.test(decodeURIComponent(i.src))) { gifs.push(i); i.remove() }
    else if (words(i.parentElement)) { i.loading = 'eager'; natural(i, () => { if (i.naturalHeight > 90 && i.isConnected) pics.add(i) }) } // a picture inside a sentence: only real pictures move, icons stay
    else { i.remove(); still.push(i); i.loading = 'eager'; natural(i, () => { const r = i.naturalWidth / i.naturalHeight; if (r > 4.5 && r <= 12 && i.naturalHeight >= 60 && banners.children.length < 2 && /host|server|code|promo|sponsor|bisect|% ?off/i.test(`${i.alt} ${i.src}`)) { pics.drop(i); i.className = ''; banners.append(h('span', { class: 'lk still' }, i)) } }) } // an advert without a link
  }
  fold(el); for (const x of heads) { const n = x.nextElementSibling; if (x.parentElement === el && (!n || n.matches('hr') || /^h[1-4]$/.test(n.localName) && n.localName <= x.localName)) x.remove() } // the title of a part that only had pictures
  for (const [i, url] of videos) pics.add(i, '', '', url)
  for (const i of [...gifs, ...still]) if (!i.closest('.banners')) pics.add(i)
  for (const x of gallery) pics.add(h('img', { src: x.url, alt: x.title ?? '' }), x.full, x.text)
  const text = panel(el); return { media: pics.el, text: text.children.length ? text : null, tiles: pics.tiles, buttons, banners }
}

/** Buttons that jump to the parts of a long description */
export function contents(el, scroller) {
  const use = [...el.querySelectorAll('.sec > h2, .sec > h3')].filter(words).slice(0, 24); if (use.length < 4) return null
  const jump = x => { const s = scroller(); glideTo(s, s.scrollTop + x.getBoundingClientRect().top - s.getBoundingClientRect().top - 72) }
  return h('div', { class: 'toc' }, use.map(x => h('button', { onclick: () => jump(x) }, words(x).slice(0, 40))))
}
