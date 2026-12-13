// Thin wrapper over the native side. In a plain browser (design preview) it falls back to localStorage,
// so the whole UI can be opened and checked without building the app.

const TA = window.__TAURI__;
export const isApp = !!(TA && TA.core);
const invoke = (cmd, args) => TA.core.invoke(cmd, args);

export async function loadData() {
  if (isApp) return invoke('load_data');
  const j = localStorage.getItem('pr-data');
  if (j) return { json: j, backup: null, legacy: false, dir: '(browser preview)' };
  const q = new URLSearchParams(location.search).get('sample');
  if (q) {
    try { const r = await fetch('dev/' + q + '.json'); if (r.ok) return { json: await r.text(), backup: null, legacy: true, dir: '(browser preview)' }; } catch { }
  }
  return { json: null, backup: null, legacy: false, dir: '(browser preview)' };
}
export async function saveData(json) {
  if (isApp) return invoke('save_data', { json });
  if (!new URLSearchParams(location.search).has('nosave')) localStorage.setItem('pr-data', json);
}

export function listen(ev, cb) {
  if (isApp) return TA.event.listen(ev, e => cb(e.payload));
  const f = e => cb(e.detail);
  window.addEventListener('pr:' + ev, f);
  return Promise.resolve(() => window.removeEventListener('pr:' + ev, f));
}
export function emit(ev, payload) {
  if (isApp) return TA.event.emit(ev, payload);
  window.dispatchEvent(new CustomEvent('pr:' + ev, { detail: payload }));
  return Promise.resolve();
}

const safe = p => p.catch(e => { console.warn(e); return null; });
export const native = {
  pickOpen: (title, name, ext) => isApp ? safe(invoke('pick_open', { title, name, ext })) : Promise.resolve(null),
  pickSave: (title, fileName, name, ext) => isApp ? safe(invoke('pick_save', { title, fileName, name, ext })) : Promise.resolve(null),
  writeBytes: (path, data) => invoke('write_bytes', { path, data: Array.from(data) }),
  openPath: path => isApp ? safe(invoke('open_path', { path })) : Promise.resolve(),
  readText: path => invoke('read_text', { path }),
  writeText: (path, content) => invoke('write_text', { path, content }),
  readBytes: path => invoke('read_bytes', { path }),
  openDir: () => isApp ? safe(invoke('open_dir')) : Promise.resolve(),
  autostartGet: () => isApp ? safe(invoke('autostart_get')) : Promise.resolve(false),
  autostartSet: on => isApp ? invoke('autostart_set', { on }) : Promise.resolve(),
  showMain: () => isApp ? safe(invoke('show_main')) : Promise.resolve(),
  mainVisible: () => isApp ? safe(invoke('main_visible')) : Promise.resolve(true),
  quit: () => isApp ? invoke('quit') : Promise.resolve(),
  setTitle: title => { document.title = title; return isApp ? safe(invoke('set_title', { title })) : Promise.resolve(); },
  updateTray: (tooltip, open, add, exit) => isApp ? safe(invoke('update_tray', { tooltip, open, add, exit })) : Promise.resolve(),
  alertsShow: height => isApp ? safe(invoke('alerts_show', { height })) : Promise.resolve(),
  setZoom: z => isApp ? safe(invoke('set_zoom', { zoom: z })) : Promise.resolve(),
  alertsHide: () => isApp ? safe(invoke('alerts_hide')) : Promise.resolve(),
};
