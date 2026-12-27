// Small DOM and formatting helpers. Names from packs and mods are untrusted: they only ever become text nodes.
export function h(tag, props = {}, ...kids) {
  const el = document.createElement(tag)
  for (const [k, v] of Object.entries(props ?? {})) {
    if (v == null || v === false) continue
    if (k === 'class') el.className = v
    else if (k.startsWith('on')) el.addEventListener(k.slice(2), v)
    else if (k === 'style') for (const [p, x] of Object.entries(v)) el.style.setProperty(p, x)
    else if (k in el && typeof v !== 'string') el[k] = v
    else el.setAttribute(k, v === true ? '' : v)
  }
  el.append(...kids.flat(9).filter(k => k != null && k !== false))
  return el
}
export const setText = (el, s) => { if (el.textContent !== s) el.textContent = s }

const P = {
  home: 'M4 11l8-7 8 7v8a1 1 0 0 1-1 1h-4v-6H9v6H5a1 1 0 0 1-1-1z', globe: 'M12 3a9 9 0 1 0 0 18 9 9 0 0 0 0-18zM3 12h18M12 3c3 3 3 15 0 18M12 3c-3 3-3 15 0 18', copy: 'M8 8h12v12H8zM16 8V4H4v12h4', stop: 'M7 7h10v10H7z', back: 'M15 5l-7 7 7 7', next: 'M9 5l7 7-7 7', user: 'M12 4a4 4 0 1 0 0 8 4 4 0 0 0 0-8zM4 20.500c0-4 3.500-6.500 8-6.500s8 2.500 8 6.500', pen: 'M4 20l1-4L16 5l3 3L8 19zM14 7l3 3', heart: 'M12 20C5 15 3 12 3 8.500 3 6 5 4 7.500 4 9.500 4 11 5 12 7c1-2 2.500-3 4.500-3C19 4 21 6 21 8.500 21 12 19 15 12 20z', ext: 'M14 4h6v6M20 4l-9 9M18 14v6H4V6h6',
  all: 'M4 6h16M4 12h16M4 18h16', down: 'M12 4v12M7 11l5 5 5-5M5 20h14', up: 'M12 20V8M7 13l5-5 5 5M5 4h14', done: 'M5 12.500l4.500 4.500L19 7.500',
  pause: 'M9 5v14M15 5v14', play: 'M8 5l11 7-11 7z', alert: 'M12 4 2.800 19.500h18.400zM12 10v4M12 17v.1', plus: 'M12 5v14M5 12h14', search: 'M11 4a7 7 0 1 0 0 14 7 7 0 0 0 0-14zM16 16l4.500 4.500',
  gear: 'M5 7h8M17 7h2M5 17h2M11 17h8M15 5v4M9 15v4', folder: 'M3 7a2 2 0 0 1 2-2h4l2.500 2.500H19a2 2 0 0 1 2 2V17a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z', more: 'M5 12h.1M12 12h.1M19 12h.1', x: 'M6 6l12 12M18 6 6 18',
  trash: 'M4 7h16M9 7V4h6v3M6 7l1 13h10l1-13M10 11v5M14 11v5', tag: 'M4 4h8l8 8-8 8-8-8zM8.500 8.500v.1', leaf: 'M5 19c0-9 5-14 15-14 0 10-5 14-11 14-2 0-4-1-4-3M5 19c2-5 5-7 9-9', film: 'M4 5h16v14H4zM8 5v14M16 5v14M4 12h16',
  music: 'M9 18V6l10-2v12M9 18a2.500 2.500 0 1 1-5 0 2.500 2.500 0 0 1 5 0zM19 16a2.500 2.500 0 1 1-5 0 2.500 2.500 0 0 1 5 0z', disc: 'M12 3a9 9 0 1 0 0 18 9 9 0 0 0 0-18zM12 10a2 2 0 1 0 0 4 2 2 0 0 0 0-4z', doc: 'M6 3h8l4 4v14H6zM14 3v4h4M9 12h6M9 16h6', box: 'M4 8l8-4 8 4v8l-8 4-8-4zM4 8l8 4 8-4M12 12v8', image: 'M4 5h16v14H4zM4 16l5-5 4 4 3-3 4 4M15 9v.1',
  link: 'M10 14a4 4 0 0 0 6 0l3-3a4 4 0 0 0-6-6l-1 1M14 10a4 4 0 0 0-6 0l-3 3a4 4 0 0 0 6 6l1-1', chev: 'M9 6l6 6-6 6', people: 'M9 5a3.500 3.500 0 1 0 0 7 3.500 3.500 0 0 0 0-7zM2.500 20c0-4 3-6 6.500-6s6.500 2 6.500 6M16 5.500a3.500 3.500 0 0 1 0 6.500M18 14.500c2.200.8 3.500 2.700 3.500 5.500', clock: 'M12 4a8 8 0 1 0 0 16 8 8 0 0 0 0-16zM12 8v4.500l3 2', refresh: 'M20 11a8 8 0 1 0-1 5M20 5v6h-6', shield: 'M12 3l8 3v6c0 5-3.500 8-8 9-4.500-1-8-4-8-9V6z', look: 'M12 3a9 9 0 1 0 0 18c2 0 1.500-2 1-3s0-2 1.500-2H17a4 4 0 0 0 4-4c0-5-4-9-9-9zM8 9v.1M12 7v.1M16 9v.1M7 13v.1', sort: 'M7 5v14M4 16l3 3 3-3M13 7h7M13 12h5M13 17h3'
}
export function icon(name, size = 20) {
  const s = document.createElementNS('http://www.w3.org/2000/svg', 'svg')
  s.setAttribute('viewBox', '0 0 24 24'); s.setAttribute('width', size); s.setAttribute('height', size); s.setAttribute('class', 'i i-' + name); s.setAttribute('aria-hidden', 'true')
  const p = document.createElementNS(s.namespaceURI, 'path'); p.setAttribute('d', P[name] ?? P.doc); s.append(p)
  return s
}
export function iconButton(name, label, onclick, cls = '') {
  return h('button', { class: 'ib ' + cls, title: label, 'aria-label': label, type: 'button', onclick }, icon(name))
}

export function size(n) {
  if (!(n >= 0)) return '–'
  const u = ['B', 'KB', 'MB', 'GB', 'TB', 'PB']; let i = 0
  while (n >= 1024 && i < 5) { n /= 1024; i++ }
  return `${i === 0 || n >= 100 ? Math.round(n) : n.toFixed(1)} ${u[i]}`
}
export const count = n => n >= 1e6 ? (n / 1e6).toFixed(n >= 1e7 ? 0 : 1) + ' M' : n >= 1e3 ? Math.round(n / 1e3) + ' K' : String(n)
export function ago(ms) {
  if (!(ms > 0)) return 'never'
  const s = (Date.now() - ms) / 1000, days = Math.floor((new Date().setHours(0, 0, 0, 0) - new Date(ms).setHours(0, 0, 0, 0)) / 864e5)
  if (s < 90) return 'just now'; if (s < 3600) return Math.round(s / 60) + ' min ago'
  return days <= 0 ? 'today' : days === 1 ? 'yesterday' : days < 30 ? days + ' days ago' : new Date(ms).toLocaleDateString([], { day: 'numeric', month: 'short', year: 'numeric' })
}
export const hours = s => !(s >= 60) ? '' : s < 3600 ? Math.round(s / 60) + ' min' : (s / 3600).toFixed(s < 36000 ? 1 : 0).replace(/\.0$/, '') + ' h'
