// Small DOM toolkit: element builder, icons, buttons, pills, toggle, select, date field, popovers, modal, toast, motion.
import { D, T, L } from './core.js';

// ---------------------------------------------------------------- element builder
export function h(tag, props, ...kids) {
  const [base, id] = tag.split('#');
  const [name, ...classes] = base.split('.');
  const el = document.createElement(name || 'div');
  if (classes.length) el.className = classes.join(' ');
  if (id) el.id = id;
  if (props) {
    for (const [k, v] of Object.entries(props)) {
      if (v == null || v === false) continue;
      if (k === 'class') el.className += (el.className ? ' ' : '') + v;
      else if (k === 'style' && typeof v === 'object') Object.assign(el.style, v);
      else if (k === 'vars') for (const [vk, vv] of Object.entries(v)) el.style.setProperty(vk, vv);
      else if (k.startsWith('on') && typeof v === 'function') el.addEventListener(k.slice(2).toLowerCase(), v);
      else if (k === 'text') el.textContent = v;
      else if (k === 'html') el.innerHTML = v;
      else if (k === 'value') el.value = v;
      else if (k in el && typeof v !== 'string') el[k] = v;
      else el.setAttribute(k, v === true ? '' : v);
    }
  }
  add(el, kids);
  return el;
}
function add(el, kids) {
  for (const k of kids) {
    if (k == null || k === false) continue;
    if (Array.isArray(k)) add(el, k);
    else el.append(k instanceof Node ? k : document.createTextNode(String(k)));
  }
}
export const txt = (s, cls, style) => h('span' + (cls ? '.' + cls.split(' ').join('.') : ''), style ? { style } : null, s);

// ---------------------------------------------------------------- icons (24x24 stroke paths, same as v3)
export const ICO = {
  clock: 'M 20,13 A 8,8 0 1 1 4,13 A 8,8 0 1 1 20,13 Z M 12,9 V 13 L 14.5,15',
  home: 'M 3,11 L 12,4 L 21,11 V 20 A 1,1 0 0 1 20,21 H 15 V 15 H 9 V 21 H 4 A 1,1 0 0 1 3,20 Z',
  eye: 'M 2,12 C 2,12 5.5,5 12,5 C 18.5,5 22,12 22,12 C 22,12 18.5,19 12,19 C 5.5,19 2,12 2,12 Z M 15,12 A 3,3 0 1 1 9,12 A 3,3 0 1 1 15,12 Z',
  chevron: 'M 6,9 L 12,15 L 18,9',
  next: 'M 9,6 L 15,12 L 9,18',
  prev: 'M 15,6 L 9,12 L 15,18',
  plus: 'M 12,5 V 19 M 5,12 H 19',
  edit: 'M 4,20 H 8 L 19,9 L 15,5 L 4,16 Z M 13.5,6.5 L 17.5,10.5',
  trash: 'M 4,7 H 20 M 9,7 V 4 H 15 V 7 M 6,7 L 7,20 H 17 L 18,7 M 10,11 V 16 M 14,11 V 16',
  list: 'M 8,6 H 20 M 8,12 H 20 M 8,18 H 20 M 4,6 H 4.5 M 4,12 H 4.5 M 4,18 H 4.5',
  gear: 'M 15,12 A 3,3 0 1 1 9,12 A 3,3 0 1 1 15,12 Z M 12,2 V 5 M 12,19 V 22 M 2,12 H 5 M 19,12 H 22 M 4.9,4.9 L 7,7 M 17,17 L 19.1,19.1 M 4.9,19.1 L 7,17 M 17,7 L 19.1,4.9',
  chart: 'M 4,20 H 20 M 7,16 V 11 M 12,16 V 6 M 17,16 V 9',
  calendar: 'M 4,6 H 20 V 20 H 4 Z M 4,10 H 20 M 8,3 V 7 M 16,3 V 7',
  check: 'M 5,12 L 10,17 L 19,7',
  close: 'M 6,6 L 18,18 M 18,6 L 6,18',
  bell: 'M 6,16 V 11 A 6,6 0 0 1 18,11 V 16 L 20,18 H 4 Z M 10,21 H 14',
  search: 'M 17,11 A 6,6 0 1 1 5,11 A 6,6 0 1 1 17,11 Z M 15.5,15.5 L 20,20',
  dots: 'M 5,12 H 5.01 M 12,12 H 12.01 M 19,12 H 19.01',
  play: 'M 7,5 L 19,12 L 7,19 Z',
  folder: 'M 3,7 A 2,2 0 0 1 5,5 H 9 L 11,7 H 19 A 2,2 0 0 1 21,9 V 18 A 2,2 0 0 1 19,20 H 5 A 2,2 0 0 1 3,18 Z',
  download: 'M 12,4 V 15 M 7,10 L 12,15 L 17,10 M 5,20 H 19',
  upload: 'M 12,20 V 9 M 7,14 L 12,9 L 17,14 M 5,4 H 19',
};
const SVG = 'http://www.w3.org/2000/svg';
export function icon(name, size = 18, stroke = 2, cls = '') {
  const s = document.createElementNS(SVG, 'svg');
  s.setAttribute('viewBox', '0 0 24 24'); s.setAttribute('width', size); s.setAttribute('height', size);
  s.setAttribute('class', 'icon ' + cls);
  const p = document.createElementNS(SVG, 'path');
  p.setAttribute('d', ICO[name]); p.setAttribute('fill', 'none'); p.setAttribute('stroke', 'currentColor');
  p.setAttribute('stroke-width', name === 'dots' ? 3.2 : stroke); p.setAttribute('stroke-linecap', 'round'); p.setAttribute('stroke-linejoin', 'round');
  s.append(p);
  return s;
}

// ---------------------------------------------------------------- buttons
function ripple(e) {
  const b = e.currentTarget, r = b.getBoundingClientRect();
  const size = Math.max(r.width, r.height);
  const dot = h('span.ripple', { style: { width: size + 'px', height: size + 'px', left: (e.clientX - r.left - size / 2) + 'px', top: (e.clientY - r.top - size / 2) + 'px' } });
  b.append(dot);
  setTimeout(() => dot.remove(), 600);
}
export function btn(label, kind = 'ghost', onClick, ico) {
  const b = h('button.btn.' + kind.split(' ').join('.'), { type: 'button', onpointerdown: ripple }, ico ? icon(ico, 16, 2.2) : null, label);
  if (onClick) b.addEventListener('click', e => { e.stopPropagation(); onClick(e); });
  return b;
}
export function ibtn(name, title, onClick, size = 17, cls = '') {
  const b = h('button.ibtn' + (cls ? '.' + cls : ''), { type: 'button', title }, icon(name, size));
  if (onClick) b.addEventListener('click', e => { e.stopPropagation(); onClick(e); });
  return b;
}
export function link(label, onClick) {
  return h('span.link', { onclick: e => { e.stopPropagation(); onClick && onClick(e); } }, label);
}

// ---------------------------------------------------------------- pills (single / multi)
export function pills(items, selected, multi, onChange) {
  let sel = new Set(selected.filter(x => x != null));
  const wrap = h('div.pills');
  const paint = () => wrap.querySelectorAll('button').forEach(b => b.classList.toggle('on', sel.has(b.dataset.v)));
  for (const [v, label] of items) {
    wrap.append(h('button', {
      type: 'button', 'data-v': v, onclick: () => {
        if (multi) { sel.has(v) ? sel.delete(v) : sel.add(v); }
        else sel = new Set([v]);
        paint(); onChange && onChange(wrap.value, [...sel]);
      },
    }, label));
  }
  Object.defineProperty(wrap, 'value', { get: () => [...sel][0] ?? null });
  Object.defineProperty(wrap, 'values', { get: () => [...sel] });
  wrap.set = v => { sel = new Set([v]); paint(); };
  paint();
  return wrap;
}

// ---------------------------------------------------------------- toggle row
export function toggleRow(title, sub, on, onChange) {
  const sw = h('div.switch' + (on ? '.on' : ''));
  const row = h('div.toggle-row', null, h('div.grow', null, h('div.t', null, title), sub ? h('div.s', null, sub) : null), sw);
  row.addEventListener('click', () => { row.on = !row.on; onChange && onChange(row.on); });
  Object.defineProperty(row, 'on', { get: () => sw.classList.contains('on'), set: v => sw.classList.toggle('on', !!v) });
  row.setEnabled = v => row.classList.toggle('disabled', !v);
  return row;
}

// ---------------------------------------------------------------- segmented switch with sliding thumb
export function segmented(items, value, onChange) {
  const thumb = h('i.thumb');
  const wrap = h('div.seg', null, thumb);
  const place = () => {
    const on = wrap.querySelector('button.on'); if (!on) return;
    thumb.style.width = on.offsetWidth + 'px';
    const off = getComputedStyle(wrap).direction === 'rtl' ? wrap.clientWidth - on.offsetLeft - on.offsetWidth : on.offsetLeft;
    thumb.style.insetInlineStart = off + 'px';
  };
  for (const [v, label] of items) {
    wrap.append(h('button', {
      type: 'button', class: v === value ? 'on' : '', onclick: () => {
        if (wrap.querySelector('button.on') === null || v !== wrap.value) {
          wrap.querySelectorAll('button').forEach(b => b.classList.toggle('on', b.dataset.v === v));
          place(); onChange(v);
        }
      }, 'data-v': v,
    }, label));
  }
  Object.defineProperty(wrap, 'value', { get: () => { const b = wrap.querySelector('button.on'); return b ? b.dataset.v : null; } });
  requestAnimationFrame(() => { thumb.style.transition = 'none'; place(); requestAnimationFrame(() => thumb.style.transition = ''); });
  return wrap;
}

// ---------------------------------------------------------------- popover (menus, selects, calendar)
let openPop = null;
export function closePopover() { if (openPop) { openPop.remove(); openPop = null; } }
export function popover(anchor, content, { width, align = 'start' } = {}) {
  closePopover();
  const p = h('div.popover', null, content);
  document.body.append(p);
  const r = anchor.getBoundingClientRect();
  const w = width || Math.max(r.width, p.offsetWidth);
  p.style.width = w + 'px';
  const rtl = document.documentElement.dir === 'rtl';
  let left = (rtl ? (align === 'start' ? r.right - w : r.left) : (align === 'start' ? r.left : r.right - w));
  left = Math.max(8, Math.min(left, innerWidth - w - 8));
  let top = r.bottom + 6;
  if (top + p.offsetHeight > innerHeight - 8) top = Math.max(8, r.top - p.offsetHeight - 6);
  p.style.left = left + 'px'; p.style.top = top + 'px';
  openPop = p;
  setTimeout(() => {
    const off = e => { if (!p.contains(e.target)) { closePopover(); document.removeEventListener('pointerdown', off, true); } };
    document.addEventListener('pointerdown', off, true);
  });
  return p;
}
export function menuItem(label, onClick, cls = '') {
  return h('div.item' + (cls ? '.' + cls : ''), { onclick: () => { closePopover(); onClick(); } }, label);
}

// ---------------------------------------------------------------- select (dropdown)
export function select(items, value, onChange) {   // items: [value, label, cls?]
  let cur = value;
  const label = h('span.ell');
  const b = h('button', { type: 'button' }, label, icon('chevron', 16, 2.2, 'chev'));
  const wrap = h('div.select', null, b);
  const paint = () => { const it = items.find(x => x[0] === cur); label.textContent = it ? it[1].trim() : ''; };
  b.addEventListener('click', () => {
    b.classList.add('open');
    const list = h('div', null, items.map(([v, l, cls]) => h('div.item' + (v === cur ? '.on' : '') + (cls ? '.' + cls : ''), {
      onclick: () => { cur = v; paint(); closePopover(); b.classList.remove('open'); onChange && onChange(v); },
    }, l)));
    const p = popover(b, list, { width: b.offsetWidth });
    const on = p.querySelector('.on'); if (on) on.scrollIntoView({ block: 'center' });
    const obs = new MutationObserver(() => { if (!p.isConnected) { b.classList.remove('open'); obs.disconnect(); } });
    obs.observe(document.body, { childList: true });
  });
  Object.defineProperty(wrap, 'value', { get: () => cur });
  paint();
  return wrap;
}

// ---------------------------------------------------------------- calendar + date field
export function calendar(value, max, onPick) {
  let view = new Date(value.getFullYear(), value.getMonth(), 1);
  const root = h('div.cal');
  const today = D.dateOnly(new Date());
  const draw = () => {
    root.innerHTML = '';
    const title = h('span', null, D.monthName(view.getMonth()) + ' ' + view.getFullYear());
    // DOM order follows reading direction: the "back" button sits on the leading side
    root.append(h('div.cal-head', null,
      ibtn(L.en ? 'prev' : 'next', '', () => { view = new Date(view.getFullYear(), view.getMonth() - 1, 1); draw(); }, 16, 'sm'),
      title,
      ibtn(L.en ? 'next' : 'prev', '', () => { view = new Date(view.getFullYear(), view.getMonth() + 1, 1); draw(); }, 16, 'sm')));
    const grid = h('div.cal-grid');
    const start = 6;   // week starts Saturday
    const AR = ['أحد', 'اثنين', 'ثلاثاء', 'أربعاء', 'خميس', 'جمعة', 'سبت'];
    for (let i = 0; i < 7; i++) { const d = (start + i) % 7; grid.append(h('div.dn', null, L.en ? D.dayShort(d) : AR[d])); }
    const first = (view.getDay() - start + 7) % 7;
    for (let i = 0; i < first; i++) grid.append(h('span'));
    const dim = D.daysInMonth(view.getFullYear(), view.getMonth());
    for (let d = 1; d <= dim; d++) {
      const dt = new Date(view.getFullYear(), view.getMonth(), d);
      const b = h('button', { type: 'button', onclick: () => onPick(dt) }, d);
      if (+dt === +today) b.classList.add('today');
      if (+dt === +D.dateOnly(value)) b.classList.add('on');
      if (max && dt > max) b.disabled = true;
      grid.append(b);
    }
    root.append(grid);
  };
  draw();
  return root;
}
export function dateField(value, max, onChange) {
  let cur = D.dateOnly(value);
  const label = h('span');
  const b = h('button', { type: 'button' }, label, icon('calendar', 17, 2));
  const wrap = h('div.select', null, b);
  const paint = () => label.textContent = D.pretty(cur);
  b.addEventListener('click', () => {
    popover(b, calendar(cur, max, d => { cur = d; paint(); closePopover(); onChange && onChange(d); }), { width: 316 });
  });
  Object.defineProperty(wrap, 'value', { get: () => cur });
  paint();
  return wrap;
}

// ---------------------------------------------------------------- modal
let modalEl = null, modalDefault = null;
export function modal(content, { width = 460, danger = false, defaultBtn = null } = {}) {
  closeModal(true);
  const m = h('div.modal' + (danger ? '.danger' : ''), { style: { width: width + 'px' } }, content);
  const o = h('div.overlay', { onpointerdown: e => { if (e.target === o) closeModal(); } }, m);
  document.body.append(o);
  modalEl = o; modalDefault = defaultBtn;
  const f = m.querySelector('input'); if (f) setTimeout(() => { f.focus(); f.select && f.select(); }, 60);
  return m;
}
export function closeModal(instant) {
  closePopover();
  if (!modalEl) return;
  const o = modalEl; modalEl = null; modalDefault = null;
  if (instant) { o.remove(); return; }
  o.classList.add('out');
  setTimeout(() => o.remove(), 180);
}
export const modalOpen = () => !!modalEl;
document.addEventListener('keydown', e => {
  if (e.key === 'Escape') { if (openPop) closePopover(); else if (modalEl) closeModal(); }
  else if (e.key === 'Enter' && modalEl && modalDefault && !(e.target instanceof HTMLTextAreaElement)) { e.preventDefault(); modalDefault.click(); }
});

// ---------------------------------------------------------------- toast
let toastBox = null;
// action: { label, fn } adds a button (e.g. Undo) and keeps the toast up longer
export function toast(msg, error = false, action = null) {
  if (!toastBox) { toastBox = h('div.toasts'); document.body.append(toastBox); }
  toastBox.innerHTML = '';
  const t = h('div.toast' + (error ? '.err' : '') + (action ? '.has-act' : ''), null, h('span', null, msg));
  let timer;
  const hide = () => { clearTimeout(timer); t.classList.add('out'); setTimeout(() => t.remove(), 350); };
  if (action) {
    const b = h('button.toast-act', { type: 'button', onclick: () => { hide(); action.fn(); } }, action.label);
    t.append(b);
    t.addEventListener('pointerenter', () => clearTimeout(timer));
    t.addEventListener('pointerleave', () => { timer = setTimeout(hide, 2500); });
  }
  toastBox.append(t);
  timer = setTimeout(hide, action ? 7000 : error ? 3600 : 2800);
}

// ---------------------------------------------------------------- motion helpers
export function stagger(el, i, step = 45) { el.classList.add('in'); el.style.setProperty('--d', Math.min(i, 12) * step + 'ms'); return el; }
export function countUp(el, to, fmt, ms = 900) {
  const start = performance.now();
  const step = now => {
    const k = Math.min(1, (now - start) / ms);
    const e = 1 - Math.pow(1 - k, 3);
    el.textContent = fmt(to * e);
    if (k < 1) requestAnimationFrame(step);
  };
  requestAnimationFrame(step);
}
export function shake(el) { el.classList.remove('shake'); void el.offsetWidth; el.classList.add('shake'); el.focus(); }

// green check that bursts at a point (used when a payment is recorded)
export function checkBurst(x, y) {
  const s = document.createElementNS(SVG, 'svg');
  s.setAttribute('viewBox', '0 0 64 64'); s.setAttribute('class', 'check-burst');
  s.style.left = x + 'px'; s.style.top = y + 'px';
  s.innerHTML = '<circle cx="32" cy="32" r="18"/><path d="M 23,32 L 29.5,38.5 L 41,26"/>' +
    [0, 45, 90, 135, 180, 225, 270, 315].map(a => `<line class="spark" x1="32" y1="8" x2="32" y2="2" transform="rotate(${a} 32 32)"/>`).join('');
  document.body.append(s);
  setTimeout(() => s.classList.add('out'), 700);
  setTimeout(() => s.remove(), 1300);
}
