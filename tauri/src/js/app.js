// Controller: startup, navigation, sidebar, actions, reminders, alerts, tray.
import { D, T, L, Store, due, emptyData, newSub, newGroup, PAL, CURRENT_VERSION } from './core.js';
import { h, icon, ibtn, link, toast, closeModal, modalOpen, checkBurst, toggleRow, btn, modal } from './ui.js';
import { C } from './ctx.js';
import { logo } from './brand.js';
import { CalendarPage, SpendPage } from './views.js';
import { HomePage, GroupPage, EditPage, SettingsPage, HistoryPage, SearchPage, payDialog, bulkPayDialog, confirmDialog, groupDialog, groupMenu } from './pages.js';
import { exportDialog } from './export.js';
import { loadData, saveData, listen, emit, native, isApp } from './backend.js';
import { renderAlerts, ALERT_CSS } from './alertview.js';
import * as Sound from './sound.js';

const $ = s => document.querySelector(s);
const st = { stack: [], current: null, alerts: [], tray: '', ticks: 0 };

// ===================================================================== persistence
let saveTimer = null;
C.save = () => {
  clearTimeout(saveTimer);
  saveTimer = setTimeout(() => saveData(JSON.stringify(Store.data)).catch(e => toast(T('مقدرتش أحفظ: ', 'Could not save: ') + e, true)), 120);
};
C.changed = () => { C.save(); C.refreshAll(); updateTray(); };

// ===================================================================== navigation
function show(page, anim = true) {
  const main = $('#main');
  const old = main.querySelector('.page:not(.leave)');
  const oldFooter = main.querySelector('.footer');
  const el = h('div.page' + (page.footer ? '.with-footer' : ''));
  el.append(page.build(anim));
  if (old) {
    if (anim) { old.classList.add('leave'); setTimeout(() => old.remove(), 220); } else old.remove();
  }
  if (oldFooter) oldFooter.remove();
  if (anim) el.classList.add('enter');
  main.append(el);
  if (page.footer) main.append(h('div.footer', null, page.footer()));
  page.el = el;
  st.current = page;
  if (!(page instanceof SearchPage)) clearSearch();
  refreshSidebar();
}
C.navigate = p => { st.stack.push(p); show(p); };
C.back = () => {
  if (st.stack.length > 1) { st.stack.pop(); show(st.stack[st.stack.length - 1]); }
  else C.goHome();
};
C.goHome = () => { st.stack = []; C.navigate(new HomePage()); };
C.openSingle = p => { st.stack = [new HomePage()]; C.navigate(p); };
C.openGroup = id => {
  closeModal();
  if (st.current instanceof GroupPage && st.current.gid === id) { C.refresh(true); return; }
  st.stack = [new HomePage()];
  C.navigate(new GroupPage(id));
};
// re-render the current page in place (keeps scroll)
C.refresh = (anim = false) => {
  const p = st.current;
  if (!p || !p.el || p.noRefresh) return;
  const top = p.el.scrollTop;
  p.el.replaceChildren(p.build(anim));
  p.el.scrollTop = top;
};
C.refreshAll = () => { refreshSidebar(); C.refresh(false); };

// ===================================================================== sidebar
let searchInput, searchX, navHome, navCal, navSpend, navHistory, navSettings, eyeBtn, tree;
function buildSidebar() {
  const side = $('#side');
  side.innerHTML = '';
  const nav = (ico, label, cls, fn) => { const n = h('div.nav' + (cls ? '.' + cls : ''), { onclick: fn }, icon(ico, 18, 2), h('span', null, label)); return n; };
  navHome = nav('home', T('الرئيسية', 'Home'), '', () => C.goHome());
  searchInput = h('input', { placeholder: T('بحث…  (Ctrl+F)', 'Search…  (Ctrl+F)'), spellcheck: false });
  searchX = ibtn('close', T('مسح البحث', 'Clear search'), () => { searchInput.value = ''; onSearch(); searchInput.focus(); }, 12, 'sm x');
  searchX.style.display = 'none';
  searchInput.addEventListener('input', onSearch);
  searchInput.addEventListener('keydown', e => { if (e.key === 'Escape' && !modalOpen()) { searchInput.value = ''; onSearch(); e.stopPropagation(); } });
  eyeBtn = h('button.btn.ghost.small', { type: 'button', title: T('إظهار الإجمالي الشهري لكل جروب', 'Show the monthly total for each group'), onclick: () => { Store.data.Settings.ShowTotals = !Store.data.Settings.ShowTotals; C.save(); refreshSidebar(); } },
    icon('eye', 14, 2), T('الإجمالي', 'Totals'));
  eyeBtn.style.padding = '4px 9px';
  tree = h('div.tree');
  navCal = nav('calendar', T('التقويم', 'Calendar'), 'small', () => C.openSingle(new CalendarPage()));
  navSpend = nav('chart', T('المصروفات', 'Spending'), 'small', () => C.openSingle(new SpendPage()));
  navHistory = nav('list', T('سجل المدفوعات', 'Payment history'), 'small', () => C.openSingle(new HistoryPage()));
  navSettings = nav('gear', T('الإعدادات', 'Settings'), 'small', () => C.openSingle(new SettingsPage()));
  side.append(
    h('div.logo', null, logo(), h('span', null, T('مواعيد الدفع', 'Payment Reminder'))),
    navHome,
    h('div.search', null, icon('search', 16, 2.2, 'ic'), searchInput, searchX),
    h('div.groups-head', null, h('span.grow', null, T('الجروبات', 'Groups')), eyeBtn,
      ibtn('plus', T('جروب جديد', 'New group'), () => C.addGroup(null), 15, 'sm')),
    tree,
    h('div.side-bottom', null, navCal, navSpend, navHistory, navSettings));
  searchX.style.color = 'var(--muted2)';
}
function refreshSidebar() {
  if (!tree) return;
  const p = st.current;
  let key = p ? p.key : 'home';
  if (p instanceof EditPage) key = p.s.GroupId || '';
  navHome.classList.toggle('sel', key === 'home');
  navCal.classList.toggle('sel', key === 'calendar');
  navSpend.classList.toggle('sel', key === 'spend');
  navHistory.classList.toggle('sel', key === 'history');
  navSettings.classList.toggle('sel', key === 'settings');
  const totals = Store.data.Settings.ShowTotals;
  eyeBtn.style.background = totals ? 'var(--pill-on)' : '';
  eyeBtn.style.color = totals ? 'var(--accent-text)' : 'var(--muted2)';
  const scroll = tree.scrollTop;
  tree.innerHTML = '';
  const tops = Store.tops();
  for (const g of tops) tree.append(groupNode(g, key, totals));
  if (!tops.length) tree.append(h('div.dim', { style: { fontSize: '14.5px', margin: '4px 12px' } }, T('مفيش جروبات. دوس + عشان تعمل أول جروب.', 'No groups. Click + to create your first group.')));
  tree.scrollTop = scroll;
}
function groupNode(g, key, totals) {
  const kids = Store.kids(g.Id);
  const subs = Store.subsIn(g, true);
  const chev = icon('chevron', 14, 2.5, 'chev' + (g.Expanded ? '' : ' closed'));
  const chevBtn = h('button.ibtn.sm', { type: 'button', title: T('فتح وقفل', 'Expand / collapse'), style: { visibility: kids.length ? 'visible' : 'hidden' } }, chev);
  const menu = h('button.ibtn.sm', { type: 'button', title: T('خيارات الجروب', 'Group options') }, icon('dots', 18, 2));
  menu.addEventListener('click', e => { e.stopPropagation(); groupMenu(g, menu); });
  const row = h('div.gnode' + (key === g.Id ? '.sel' : ''), { onclick: () => C.openGroup(g.Id) },
    chevBtn,
    h('div', { style: { minWidth: 0 } },
      h('div.gname', null, h('i.dot', { style: { background: Store.colorOf(g) } }), h('span', null, g.Name)),
      totals ? h('div.gtotal', null, D.totalsText(subs) + T(' / شهرياً', ' / month')) : null),
    h('span.count', null, subs.length), menu);
  const wrap = h('div', { style: { marginBottom: '2px' } }, row);
  if (kids.length) {
    const box = h('div.kids' + (g.Expanded ? '' : '.closed'), null, h('div', null, kids.map(k => kidNode(k, key, totals))));
    wrap.append(box);
    chevBtn.addEventListener('click', e => {
      e.stopPropagation();
      g.Expanded = !g.Expanded; C.save();
      chev.classList.toggle('closed', !g.Expanded);
      box.classList.toggle('closed', !g.Expanded);
    });
  }
  return wrap;
}
function kidNode(k, key, totals) {
  const subs = Store.subsIn(k, false);
  return h('div.kid' + (key === k.Id ? '.sel' : ''), { onclick: () => C.openGroup(k.Id) },
    h('div', { style: { minWidth: 0 } }, h('div.ell', null, k.Name), totals ? h('div.gtotal', null, D.totalsText(subs) + T(' / شهرياً', ' / month')) : null),
    h('span.count', null, subs.length),
    ibtn('close', T('حذف الجروب الفرعي', 'Delete sub-group'), () => C.deleteGroup(k), 12, 'sm'));
}

// ---------------- search
function onSearch() {
  const q = searchInput.value.trim();
  searchX.style.display = searchInput.value ? '' : 'none';
  const sp = st.current instanceof SearchPage ? st.current : null;
  if (!q) { if (sp) C.goHome(); return; }
  if (sp) { sp.q = q; sp.el.replaceChildren(sp.build(false)); sp.el.scrollTop = 0; }
  else C.openSingle(new SearchPage(q));
}
function clearSearch() { if (searchInput && searchInput.value) { searchInput.value = ''; searchX.style.display = 'none'; } }
C.focusSearch = () => { searchInput.focus(); searchInput.select(); };

// ===================================================================== undo
// Take a snapshot before a change; the toast's "Undo" button puts it back.
const snapshot = () => JSON.stringify(Store.data);
function undoToast(msg, snap) {
  toast(msg, false, {
    label: T('تراجع', 'Undo'), fn: () => {
      Store.data = Store.normalize(JSON.parse(snap));
      st.stack = st.stack.filter(p => !(p instanceof EditPage));
      if (!st.stack.includes(st.current)) C.goHome();
      st.alerts = st.alerts.filter(id => id === 'info:tray' || Store.data.Subs.some(s => s.Id === id && s.Active));
      sendAlerts();
      C.changed();
      toast(T('اترجع زي ما كان ✓', 'Undone ✓'));
    },
  });
}

// ===================================================================== subscription & group actions
C.addNew = gid => {
  native.showMain();
  if (!Store.data.Groups.length) { Store.data.Groups.push(newGroup({ Name: 'عام', ColorArgb: PAL[0] })); C.save(); }
  if (!gid && st.current instanceof GroupPage) gid = st.current.gid;
  if (!Store.g(gid)) gid = (Store.tops()[0] || Store.data.Groups[0]).Id;
  const s = newSub({ GroupId: gid });
  if (Store.defaultCycleFor(gid) === 'd28') { s.Recurrence = 'days'; s.CycleDays = 28; }
  closeModal();
  C.navigate(new EditPage(s, true));
};
C.edit = s => { native.showMain(); C.navigate(new EditPage(s, false)); };
C.saveEdit = (s, isNew) => {
  if (isNew) Store.data.Subs.push(s);
  closeAlertFor(s.Id);
  C.back();
  C.changed();
  checkReminders();
  toast(isNew ? T('اتضاف "', 'Added "') + s.Name + '" ✓' : T('اتحفظت التعديلات ✓', 'Changes saved ✓'));
};
C.deleteSub = s => confirmDialog(T('حذف "', 'Delete "') + s.Name + T('"؟', '"?'),
  T('الاشتراك هيتشال من القايمة. سجل المدفوعات القديم بتاعه هيفضل موجود.', 'The subscription will be removed. Its past payment history is kept.'),
  T('احذف', 'Delete'), true, () => {
    const snap = snapshot();
    Store.data.Subs = Store.data.Subs.filter(x => x !== s);
    closeAlertFor(s.Id);
    st.stack = st.stack.filter(p => !(p instanceof EditPage && p.s === s));
    if (st.current instanceof EditPage && st.current.s === s) C.back(); else C.changed();
    C.changed();
    undoToast(T('اتحذف "', 'Deleted "') + s.Name + '"', snap);
  });
C.askPay = (s, origin) => payDialog(s, origin);
function applyPaid(s, paid) {
  const next = D.nextAfterPay(s, paid);
  Store.data.History.push({ SubId: s.Id, Name: s.Name, Amount: s.Amount, Currency: s.Currency, DueDate: s.NextDue, PaidAt: D.str(paid), Auto: false });
  if (s.Recurrence === 'once') s.Active = false; else s.NextDue = D.str(next);
  s.Fired = []; s.SnoozeUntil = null; s.LastOverdueNotice = null;
  closeAlertFor(s.Id);
  return next;
}
function celebrate(origins) {
  let delay = 0;
  for (const origin of origins) {
    if (!origin || !origin.isConnected) continue;
    const r = origin.getBoundingClientRect();
    checkBurst(r.left + r.width / 2, r.top + r.height / 2);
    const row = origin.closest('[data-sub]');
    if (row) row.classList.add('paid-flash');
    delay = 750;
  }
  return delay;
}
C.markPaid = (s, paid, origin) => {
  const snap = snapshot();
  const once = s.Recurrence === 'once';
  const next = applyPaid(s, paid);
  closeModal();
  C.save(); updateTray();
  // celebrate on the button / row that was clicked, then refresh the lists
  setTimeout(() => C.refreshAll(), celebrate([origin]));
  undoToast(once ? T('اتسجل الدفع ✓', 'Payment recorded ✓') : T('اتسجل الدفع ✓  الميعاد الجاي: ', 'Payment recorded ✓  Next due: ') + D.dayMonth(next), snap);
};
C.markPaidMany = (list, paid) => {
  if (!list.length) return;
  const snap = snapshot();
  const rows = list.map(s => document.querySelector(`#main [data-sub="${CSS.escape(s.Id)}"] .btn.green`) || document.querySelector(`#main [data-sub="${CSS.escape(s.Id)}"]`));
  for (const s of list) applyPaid(s, paid);
  closeModal();
  C.save(); updateTray();
  setTimeout(() => C.refreshAll(), celebrate(rows.slice(0, 8)));
  undoToast(T('اتسجل دفع ', 'Recorded ') + D.subsText(list.length) + ' ✓', snap);
};
C.payMany = (list, title) => bulkPayDialog(list, title);
C.snooze = (s, until) => { s.SnoozeUntil = D.str(until); closeAlertFor(s.Id); C.changed(); };
C.addGroup = pid => groupDialog(null, pid);
C.exportExcel = pre => exportDialog(pre);
C.editGroup = g => groupDialog(g, null);
C.deleteGroup = g => {
  const kids = Store.kids(g.Id), ids = Store.idsDeep(g);
  const subs = Store.data.Subs.filter(s => ids.includes(s.GroupId));
  const active = subs.filter(x => x.Active).length;
  const parts = [];
  if (active) parts.push(D.subsText(active));
  if (kids.length) parts.push(D.groupsText(kids.length));
  const text = !parts.length ? T('الجروب فاضي، هيتحذف على طول.', 'The group is empty and will be deleted right away.')
    : T('هيتحذف الجروب ومعاه ', 'This deletes the group along with ') + parts.join(T(' و', ' and ')) + T('. الحاجة دي مش هترجع تاني.', '. This cannot be undone.');
  confirmDialog(T('حذف "', 'Delete "') + g.Name + T('"؟', '"?'), text, T('احذف', 'Delete'), true, () => {
    const snap = snapshot();
    for (const s of subs) closeAlertFor(s.Id);
    Store.data.Subs = Store.data.Subs.filter(s => !ids.includes(s.GroupId));
    Store.data.Groups = Store.data.Groups.filter(x => !ids.includes(x.Id));
    st.stack = st.stack.filter(p => !ids.includes(p.key) && !(p instanceof EditPage && ids.includes(p.s.GroupId)));
    if (!st.stack.includes(st.current)) C.goHome(); else C.changed();
    C.changed();
    undoToast(T('اتحذف الجروب "', 'Deleted group "') + g.Name + '"', snap);
  });
};

// ===================================================================== theme + text size
const lightMQ = window.matchMedia('(prefers-color-scheme: light)');
C.applyTheme = () => {
  const t = Store.data.Settings.Theme || 'dark';
  const light = t === 'light' || (t === 'system' && lightMQ.matches);
  document.documentElement.classList.toggle('light', light);
  document.documentElement.style.colorScheme = light ? 'light' : 'dark';
};
lightMQ.addEventListener('change', () => { if (Store.data && Store.data.Settings.Theme === 'system') C.applyTheme(); });
const ZOOMS = [0.8, 0.9, 1, 1.1, 1.25, 1.4, 1.6];
C.ZOOMS = ZOOMS;
C.applyZoom = () => {
  const z = Store.data.Settings.Zoom || 1;
  if (isApp) native.setZoom(z); else document.documentElement.style.zoom = z;
};
C.setZoom = z => {
  z = Math.min(ZOOMS[ZOOMS.length - 1], Math.max(ZOOMS[0], z));
  if (z === (Store.data.Settings.Zoom || 1)) return;
  Store.data.Settings.Zoom = z; C.save(); C.applyZoom();
  toast(T('حجم الخط: ', 'Text size: ') + Math.round(z * 100) + '%');
  if (st.current instanceof SettingsPage) C.refresh(false);
};
const stepZoom = dir => {
  const z = Store.data.Settings.Zoom || 1;
  const i = ZOOMS.findIndex(x => Math.abs(x - z) < 0.001);
  const j = i < 0 ? ZOOMS.indexOf(1) : i + dir;
  if (j >= 0 && j < ZOOMS.length) C.setZoom(ZOOMS[j]);
};

// ===================================================================== language
function applyDir() {
  L.en = Store.data.Settings.Lang === 'en';
  document.documentElement.dir = L.en ? 'ltr' : 'rtl';
  document.documentElement.lang = L.en ? 'en' : 'ar';
  native.setTitle(T('مواعيد الدفع', 'Payment Reminder'));
}
C.applyLanguage = () => {
  applyDir();
  buildSidebar();
  C.openSingle(new SettingsPage());
  st.tray = '';
  updateTray();
  sendAlerts();
  toast(T('اتغيرت اللغة للعربي ✓', 'Language changed to English ✓'));
};

// ===================================================================== reminders & auto-renew (same rules as v3)
function checkReminders() {
  const now = new Date();
  const today = D.dayKey(now);
  let changed = false, renewed = false;
  const toAlert = [];
  for (const s of Store.active()) {
    let d = due(s);
    if (!d) continue;
    if (s.AutoRenew && s.Recurrence !== 'once' && now >= d) {
      let guard = 0;
      while (now >= d && guard++ < 500) {
        Store.data.History.push({ SubId: s.Id, Name: s.Name, Amount: s.Amount, Currency: s.Currency, DueDate: s.NextDue, PaidAt: s.NextDue, Auto: true });
        d = D.advanceAuto(s, d);
        s.NextDue = D.str(d);
      }
      s.Fired = []; s.SnoozeUntil = null; s.LastOverdueNotice = null;
      closeAlertFor(s.Id);
      changed = renewed = true;
    }
    let alert = false;
    if (s.SnoozeUntil) {
      if (now < D.parse(s.SnoozeUntil)) continue;
      s.SnoozeUntil = null; changed = alert = true;
    }
    for (const r of s.Reminders) {
      const key = s.NextDue + '|' + r;
      if (s.Fired.includes(key)) continue;
      if (now >= D.addDays(d, -r)) {
        s.Fired.push(key); changed = true;
        if (now < d) alert = true;
      }
    }
    if (!s.AutoRenew && now >= d && s.LastOverdueNotice !== today) { s.LastOverdueNotice = today; changed = alert = true; }
    if (alert) toAlert.push(s);
  }
  if (changed) C.save();
  if (toAlert.length) {
    for (const s of toAlert) { st.alerts = st.alerts.filter(x => x !== s.Id); st.alerts.push(s.Id); }
    sendAlerts();
    Sound.play(Store.data.Settings.Sound, Store.data.Settings.RepeatSound);
  }
  if (toAlert.length || renewed) C.refreshAll();
  updateTray();
}

// ---------------- alert popup
function alertItem(id) {
  if (id === 'info:tray') return { id, info: true, head: T('البرنامج لسه شغال', 'Still running'), text: T('هيفضل شغال جنب الساعة عشان ينبهك في المواعيد. لو عايز تقفله خالص: كليك يمين على الأيقونة ثم خروج.', 'It keeps running next to the clock to alert you. To quit completely: right-click the icon, then Exit.'), labels: labels() };
  const s = Store.data.Subs.find(x => x.Id === id);
  if (!s || !s.Active) return null;
  const now = new Date(), d = due(s), g = Store.groupOf(s);
  return {
    id, auto: s.AutoRenew, color: ALERT_HEX(D.statusColor(s, now)),
    head: s.AutoRenew ? T('اشتراك هيتجدد', 'Renewing soon') : d <= now ? T('ميعاد دفع!', 'Payment due!') : T('ميعاد دفع قرّب', 'Payment coming up'),
    path: g ? Store.pathOf(g) : '', gc: Store.colorOf(g), name: s.Name,
    line: D.money(s.Amount, s.Currency) + '   •   ' + D.pretty(d) + ' - ' + D.time12(d),
    status: s.AutoRenew ? D.renewText(d, now) + T(' (تلقائي)', ' (auto)') : D.status(d, now),
    labels: labels(),
  };
}
function labels() {
  return {
    paid: T('تم الدفع', 'Paid'), ok: T('تمام', 'OK'), later: T('ذكّرني بعدين', 'Remind me later'), open: T('فتح البرنامج', 'Open app'), close: T('قفل', 'Close'),
    closeAll: T('قفل الكل', 'Close all'), remind: T('فكّرني:', 'Remind me:'), remindAll: T('فكّرني بالكل:', 'Remind me of all:'),
    snooze: [[T('بعد 10 دقايق', 'In 10 min'), 10], [T('بعد ساعة', 'In 1 hour'), 60], [T('بعد 3 ساعات', 'In 3 hours'), 180], [T('بكرة 10 الصبح', 'Tomorrow 10 AM'), -1]],
  };
}
const GROUP_AT = 3;   // this many alerts or more are shown as one card
const ALERT_HEX = c => c.replace('var(--red)', '#FF8A70').replace('var(--orange)', '#FFB057').replace('var(--amber)', '#FFD23F').replace('var(--ok)', '#6FD69A').replace('var(--auto)', '#8CCBF2');
function groupItem(subItems) {
  const now = new Date();
  const subs = subItems.map(i => Store.data.Subs.find(x => x.Id === i.id)).filter(Boolean).sort((a, b) => due(a) - due(b));
  const late = subs.filter(s => !s.AutoRenew && due(s) <= now).length;
  const shown = subs.slice(0, 5);
  return {
    id: 'group', group: true,
    color: late ? '#FF8A70' : ALERT_HEX(D.statusColor(subs[0], now)),
    head: T('عندك ', 'You have ') + D.datesText(subs.length) + (late ? T(' — منهم ', ' — ') + late + T(' متأخر', ' overdue') : ''),
    rows: shown.map(s => ({ id: s.Id, name: s.Name, path: Store.pathOf(Store.groupOf(s)), gc: Store.colorOf(Store.groupOf(s)), money: D.money(s.Amount, s.Currency), status: s.AutoRenew ? D.renewText(due(s), now) : D.shortStatus(s, now), color: ALERT_HEX(D.statusColor(s, now)), auto: s.AutoRenew })),
    more: subs.length > shown.length ? T('+ ', '+ ') + (subs.length - shown.length) + T(' كمان — افتح البرنامج عشان تشوفهم', ' more — open the app to see them') : '',
    labels: labels(),
  };
}
function sendAlerts() {
  let items = st.alerts.map(alertItem).filter(Boolean);
  st.alerts = items.map(i => i.id);
  const subItems = items.filter(i => !i.info);
  if (subItems.length >= GROUP_AT) items = [...items.filter(i => i.info), groupItem(subItems)];
  const payload = { items, lang: L.en ? 'en' : 'ar' };
  if (isApp) {
    if (items.length) native.alertsShow(220).then(() => emit('alerts:data', payload));
    else { emit('alerts:data', payload); native.alertsHide(); }
  } else {
    let box = $('#alerts-preview');
    if (!box) { box = h('div.al-stack#alerts-preview', { style: { position: 'fixed', bottom: '10px', insetInlineEnd: '10px', width: '480px', zIndex: 90 } }); document.body.append(box); }
    renderAlerts(box, items, onAlertAction);
  }
  if (!items.length) Sound.stop();
}
function closeAlertFor(id) {
  if (!st.alerts.includes(id)) return;
  st.alerts = st.alerts.filter(x => x !== id);
  sendAlerts();
}
function onAlertAction(id, action, mins) {
  Sound.stop();
  if (id === 'group') {
    const ids = st.alerts.filter(x => x !== 'info:tray');
    if (action === 'snooze') {
      const now = new Date();
      const until = mins < 0 ? new Date(now.getFullYear(), now.getMonth(), now.getDate() + 1, 10, 0) : D.addMinutes(now, mins);
      for (const x of ids) { const s = Store.data.Subs.find(y => y.Id === x); if (s) s.SnoozeUntil = D.str(until); }
    }
    st.alerts = st.alerts.filter(x => !ids.includes(x));
    sendAlerts();
    if (action === 'open') { native.showMain(); C.goHome(); }
    if (action === 'snooze') C.changed();
    return;
  }
  const s = Store.data.Subs.find(x => x.Id === id);
  if (action === 'close' || !s) { closeAlertFor(id); return; }
  if (action === 'open') { closeAlertFor(id); native.showMain(); return; }
  if (action === 'paid') { closeAlertFor(id); native.showMain(); C.askPay(s, null); return; }
  if (action === 'snooze') {
    const now = new Date();
    const until = mins < 0 ? new Date(now.getFullYear(), now.getMonth(), now.getDate() + 1, 10, 0) : D.addMinutes(now, mins);
    C.snooze(s, until);
  }
}

// ---------------- tray
const idle = () => document.documentElement.classList.contains('idle');
function updateTray() {
  const next = [...Store.active()].sort((a, b) => due(a) - due(b))[0];
  let tip = T('مواعيد الدفع', 'Payment Reminder');
  if (next) tip += T('\nاللي جاي: ', '\nNext: ') + next.Name + ' - ' + D.shortStatus(next, new Date());
  if (tip.length > 120) tip = tip.slice(0, 119) + '…';
  const sig = tip + L.en;
  if (sig === st.tray) return;
  st.tray = sig;
  native.updateTray(tip, T('فتح مواعيد الدفع', 'Open Payment Reminder'), T('+ اشتراك جديد', '+ New subscription'), T('خروج', 'Exit'));
}

// ===================================================================== first run after moving from v3
function legacyWelcome() {
  const st0 = Store.data.Settings;
  const auto = toggleRow(T('شغّل البرنامج مع الجهاز', 'Start with the computer'), T('زي ما كان في النسخة القديمة', 'Like in the old version'), true);
  const ok = btn(T('تمام', 'OK'), 'primary', async () => {
    closeModal();
    try { await native.autostartSet(auto.on); st0.AutoStart = auto.on; C.save(); } catch { }
  });
  modal([
    h('h2', null, T('أهلاً بيك في النسخة الجديدة 🎉', 'Welcome to the new version 🎉')),
    h('div.muted', { style: { margin: '12px 0 16px', lineHeight: 1.7, fontSize: '15px' } },
      T('بياناتك اتنقلت من النسخة القديمة: ', 'Your data was moved from the old version: ') + D.subsText(Store.active().length) + ' • ' + Store.tops().length + T(' جروب.', ' groups.'),
      h('br'), h('br'),
      T('مهم: اقفل النسخة القديمة عشان التنبيهات متتكررش — كليك يمين على أيقونتها جنب الساعة ← خروج، وشيلها من البرامج لو مش هتحتاجها.', 'Important: close the old version so alerts don\'t repeat — right-click its icon next to the clock → Exit, and uninstall it if you no longer need it.')),
    auto,
    h('div.btns', null, ok),
  ], { width: 500, defaultBtn: ok });
}

// ===================================================================== startup
async function init() {
  const style = document.createElement('style'); style.textContent = ALERT_CSS; document.head.append(style);
  const r = await loadData();
  Store.dir = r.dir;
  let data = null;
  try { data = r.json ? JSON.parse(r.json) : null; } catch { try { data = r.backup ? JSON.parse(r.backup) : null; } catch { } }
  const existed = !!data;
  const oldVersion = data ? data.Version | 0 : 0;
  Store.data = Store.normalize(data || emptyData());
  const s0 = Store.data.Settings;
  if (s0.Lang !== 'ar' && s0.Lang !== 'en') s0.Lang = existed || (navigator.language || '').startsWith('ar') ? 'ar' : 'en';
  if (r.legacy) { s0.AutoStart = false; s0.TrayHintShown = false; }
  applyDir();
  C.applyTheme();
  C.applyZoom();
  if (!existed || r.legacy || oldVersion < CURRENT_VERSION) C.save();
  buildSidebar();
  C.goHome();
  updateTray();
  if (r.legacy && existed) setTimeout(legacyWelcome, 700);

  listen('tick', () => {
    checkReminders();
    // while hidden, only check reminders; the lists are redrawn when the window comes back
    if (idle()) { st.stale = true; return; }
    if (++st.ticks % 4 === 0 && !modalOpen() && !(document.activeElement instanceof HTMLInputElement)) C.refreshAll();
  });
  // pause looping animations whenever the window is hidden or in the background
  const setIdle = on => {
    document.documentElement.classList.toggle('idle', on);
    if (!on && st.stale && !modalOpen()) { st.stale = false; C.refreshAll(); }
  };
  setIdle(document.hidden || !document.hasFocus());
  window.addEventListener('focus', () => setIdle(false));
  window.addEventListener('blur', () => setIdle(true));
  document.addEventListener('visibilitychange', () => setIdle(document.hidden || !document.hasFocus()));
  listen('menu-new', () => C.addNew(null));
  listen('main-hidden', () => {
    document.documentElement.classList.add('idle');
    if (Store.data.Settings.TrayHintShown) return;
    Store.data.Settings.TrayHintShown = true; C.save();
    st.alerts = st.alerts.filter(x => x !== 'info:tray'); st.alerts.push('info:tray'); sendAlerts();
    setTimeout(() => closeAlertFor('info:tray'), 9000);
  });
  listen('alerts:ready', () => sendAlerts());
  listen('alerts:action', p => onAlertAction(p.id, p.action, p.mins));
  if (!isApp) setInterval(() => emit('tick'), 15000);
  setTimeout(checkReminders, 1500);

  document.addEventListener('keydown', e => {
    if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'f' && !modalOpen()) { e.preventDefault(); C.focusSearch(); }
    if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'n' && !modalOpen()) { e.preventDefault(); C.addNew(null); }
    if ((e.ctrlKey || e.metaKey) && (e.key === '=' || e.key === '+')) { e.preventDefault(); stepZoom(1); }
    if ((e.ctrlKey || e.metaKey) && e.key === '-') { e.preventDefault(); stepZoom(-1); }
    if ((e.ctrlKey || e.metaKey) && e.key === '0') { e.preventDefault(); C.setZoom(1); }
  });
  document.addEventListener('contextmenu', e => { if (!(e.target instanceof HTMLInputElement || e.target instanceof HTMLTextAreaElement)) e.preventDefault(); });
  window.PR = { C, Store, checkReminders, st };   // handy for debugging in the preview
}
init();
