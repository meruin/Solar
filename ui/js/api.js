// Modrinth (mods and packs) and Prism's list of versions
import { call } from './ui.js'
const M = 'https://api.modrinth.com/v2/', cache = new Map()
async function get(url, opts) { let r; try { r = await fetch(url, opts) } catch { throw new Error('No connection. Check your internet and try again.') } if (!r.ok) throw new Error(r.status === 429 ? 'Too many requests. Wait a minute and try again.' : 'Modrinth did not answer. Try again later.'); return r.json() }
const once = (url) => { if (!cache.has(url)) { const p = get(url); cache.set(url, p); p.catch(() => cache.delete(url)) } return cache.get(url) }
export const LOADERS = { fabric: 'Fabric', quilt: 'Quilt', forge: 'Forge', neoforge: 'NeoForge' }, KINDS = { modpack: 'Modpacks', mod: 'Mods', resourcepack: 'Resource packs', shader: 'Shaders' }, FOLDER = { mod: 'mods', resourcepack: 'resourcepacks', shader: 'shaderpacks' }
const UID = { fabric: 'net.fabricmc.fabric-loader', quilt: 'org.quiltmc.quilt-loader', forge: 'net.minecraftforge', neoforge: 'net.neoforged' }
const meta = uid => once(`https://meta.prismlauncher.org/v1/${uid}/index.json`)
export const versions = async () => (await meta('net.minecraft')).versions
/** Versions of a mod loader that work with this Minecraft version, best first */
export async function loaderVersions(loader, mc) {
  const all = (await meta(UID[loader])).versions
  if (loader === 'fabric' || loader === 'quilt') { if (!(await meta('net.fabricmc.intermediary')).versions.some(v => v.version === mc)) return []; return [...all.filter(v => v.recommended), ...all.filter(v => !v.recommended)] }
  const fit = all.filter(v => v.requires?.some(r => r.uid === 'net.minecraft' && r.equals === mc)); return [...fit.filter(v => v.recommended), ...fit.filter(v => !v.recommended)]
}
const fits = loader => loader === 'quilt' ? ['quilt', 'fabric'] : [loader]
export function search({ kind, text = '', mc, loader, sort = 'relevance', offset = 0 }) {
  const f = [[`project_type:${kind}`]]; if (mc) f.push([`versions:${mc}`]); if (loader && (kind === 'mod' || kind === 'modpack')) f.push(fits(loader).map(l => `categories:${l}`))
  return get(`${M}search?limit=24&offset=${offset}&index=${sort}&query=${encodeURIComponent(text)}&facets=${encodeURIComponent(JSON.stringify(f))}`)
}
export const project = id => once(`${M}project/${encodeURIComponent(id)}`)
export const projects = ids => ids.length ? get(`${M}projects?ids=${encodeURIComponent(JSON.stringify(ids))}`) : Promise.resolve([])
export function projectVersions(id, kind, game) {
  const q = new URLSearchParams(); if (game) { q.set('game_versions', JSON.stringify([game.mc])); if (kind === 'mod' && game.loader) q.set('loaders', JSON.stringify(fits(game.loader))) }
  return get(`${M}project/${encodeURIComponent(id)}/version?${q}`)
}
const best = l => l.find(v => v.version_type === 'release') ?? l[0], main = v => v.files.find(f => f.primary) ?? v.files[0]
export const updates = (hashes, game, kind) => get(M + 'version_files/update', { method: 'POST', headers: { 'content-type': 'application/json' }, body: JSON.stringify({ hashes, algorithm: 'sha512', loaders: kind === 'mod' ? fits(game.loader) : kind === 'resourcepack' ? ['minecraft'] : ['iris', 'optifine', 'canvas', 'vanilla'], game_versions: [game.mc] }) })
async function put(game, kind, v, p) { const f = main(v); await call('addFile', { id: game.id, kind: FOLDER[kind], url: f.url, file: f.filename, sha512: f.hashes.sha512, project: v.project_id, versionId: v.id, slug: p.slug, name: p.title, version: v.version_number, loaders: v.loaders, versions: v.game_versions, type: v.version_type, side: p.client_side === 'unsupported' ? 'server' : p.server_side === 'unsupported' ? 'client' : 'both' }) }
export const putVersion = async (game, kind, v) => put(game, kind, v, await project(v.project_id))
/** Adds something to a game together with everything it needs. Gives back the names that were added. */
export async function add(game, kind, id) {
  const have = new Set((await call('content', { id: game.id, kind: FOLDER[kind] })).map(c => c.project).filter(Boolean)), seen = new Set(), names = [], todo = [[id, null]]
  while (todo.length) {
    const [pid, vid] = todo.shift(); if (seen.has(pid) || (names.length && have.has(pid))) continue; seen.add(pid); const p = await project(pid), l = await projectVersions(pid, kind, game), v = l.find(x => x.id === vid) ?? best(l)
    if (!v) { if (!names.length) throw new Error(`${p.title} has no version for Minecraft ${game.mc}${kind === 'mod' ? ' with ' + LOADERS[game.loader] : ''}.`); throw new Error(`${names[0]} needs ${p.title}, which has no version for this game.`) }
    await put(game, kind, v, p); names.push(p.title); if (kind === 'mod') for (const d of v.dependencies) if (d.dependency_type === 'required' && d.project_id) todo.push([d.project_id, d.version_id])
  } return names
}
export async function addPack(p, name, v) { const f = main(v); if (!f.filename.endsWith('.mrpack')) throw new Error('This version is not a modpack Solar can read.'); return call('createPack', { name, url: f.url, sha512: f.hashes.sha512, size: f.size, icon: p.icon_url, project: p.id, title: p.title, version: v.id, versionName: v.version_number }) }
