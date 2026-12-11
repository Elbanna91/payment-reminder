// Excel export: choose what (everything / a group / one subscription), the period, the layout and the sheets.
import { D, T, L, Store, BTC } from './core.js';
import { h, btn, pills, select, dateField, modal, closeModal, toast } from './ui.js';
import { native, isApp } from './backend.js';
import { buildXlsx, S } from './xlsx.js';

const p2 = n => String(n).padStart(2, '0');
const money = (v, cur) => cur === BTC ? { v: Math.round(v * 1e8) / 1e8 } : { v: Math.round(v * 100) / 100, s: S.num };
const head = list => list.map(v => ({ v, s: S.head }));

function subsOfScope(scope) {
  if (scope === 'all') return Store.data.Subs;
  const g = Store.g(scope);
  if (!g) return [];
  const ids = Store.idsDeep(g);
  return Store.data.Subs.filter(s => ids.includes(s.GroupId));
}
function placeOf(subId) {
  const s = Store.data.Subs.find(x => x.Id === subId);
  const g = s ? Store.groupOf(s) : null;
  const top = Store.top(g);
  return { top: top ? top.Name : (s ? '' : T('(اشتراك محذوف)', '(deleted subscription)')), sub: g && g.ParentId ? g.Name : '', topId: top ? top.Id : '', gid: g ? g.Id : '' };
}
function periodRange(kind, from, to) {
  const now = new Date();
  if (kind === 'month') return [new Date(now.getFullYear(), now.getMonth(), 1), null];
  if (kind === '3m') return [new Date(now.getFullYear(), now.getMonth() - 2, 1), null];
  if (kind === 'year') return [new Date(now.getFullYear(), 0, 1), null];
  if (kind === 'custom') return [D.dateOnly(from), new Date(to.getFullYear(), to.getMonth(), to.getDate(), 23, 59, 59)];
  return [null, null];
}

// everything the report needs, from the user's choices
function collect(o) {
  const [from, to] = periodRange(o.period, o.from, o.to);
  let subs = subsOfScope(o.scope);
  if (o.subId) subs = subs.filter(s => s.Id === o.subId);
  const ids = new Set(subs.map(s => s.Id));
  const pays = Store.data.History
    .filter(p => (o.scope === 'all' && !o.subId) || ids.has(p.SubId))
    .map(p => ({ p, d: D.parse(p.PaidAt), due: D.parse(p.DueDate), at: placeOf(p.SubId) }))
    .filter(x => x.d && (!from || x.d >= from) && (!to || x.d <= to))
    .sort((a, b) => a.d - b.d);
  return { from, to, subs: subs.filter(s => s.Active), pays };
}

function totalsByCur(items, val) {
  const m = new Map();
  for (const it of items) { const [cur, v] = val(it); m.set(cur, (m.get(cur) || 0) + v); }
  return [...m.entries()];
}

function paymentsSheet(name, pays) {
  const rows = [head([T('تاريخ الدفع', 'Paid on'), T('الاشتراك', 'Subscription'), T('الجروب', 'Group'), T('الجروب الفرعي', 'Sub-group'),
    T('المبلغ', 'Amount'), T('العملة', 'Currency'), T('كان مستحق', 'Was due'), T('النوع', 'Type')])];
  for (const x of pays) rows.push([x.d, x.p.Name, x.at.top, x.at.sub, money(x.p.Amount, x.p.Currency), D.curName(x.p.Currency), x.due ? { v: D.dateOnly(x.due), s: S.date } : '',
    x.p.Auto ? T('تجديد تلقائي', 'Auto-renewed') : T('يدوي', 'Manual')]);
  if (pays.length) {
    rows.push([]);
    totalsByCur(pays, x => [x.p.Currency, x.p.Amount]).forEach(([cur, v], i) =>
      rows.push([{ v: i ? '' : T('الإجمالي', 'Total'), s: S.bold }, { v: '', s: S.bold }, { v: '', s: S.bold }, { v: T('عدد المدفوعات: ', 'Payments: ') + pays.length, s: S.bold },
        cur === BTC ? { v: Math.round(v * 1e8) / 1e8, s: S.bold } : { v: Math.round(v * 100) / 100, s: S.boldNum }, { v: D.curName(cur), s: S.bold }, { v: '', s: S.bold }, { v: '', s: S.bold }]));
  } else rows.push([{ v: T('مفيش مدفوعات في الفترة دي', 'No payments in this period'), s: S.muted }]);
  return { name, rtl: !L.en, freeze: 1, cols: [16, 28, 18, 18, 14, 10, 14, 14], rows };
}

function subsSheet(subs) {
  const now = new Date();
  const rows = [head([T('الاسم', 'Name'), T('الجروب', 'Group'), T('الجروب الفرعي', 'Sub-group'), T('المبلغ', 'Amount'), T('العملة', 'Currency'),
    T('بيتجدد', 'Renews'), T('يعادل شهرياً', 'Monthly equivalent'), T('الميعاد الجاي', 'Next due'), T('الحالة', 'Status'), T('ملاحظات', 'Notes')])];
  const sorted = [...subs].sort((a, b) => (placeOf(a.Id).top + placeOf(a.Id).sub).localeCompare(placeOf(b.Id).top + placeOf(b.Id).sub) || D.parse(a.NextDue) - D.parse(b.NextDue));
  for (const s of sorted) {
    const at = placeOf(s.Id), f = D.monthlyFactor(s);
    rows.push([s.Name, at.top, at.sub, money(s.Amount, s.Currency), D.curName(s.Currency), D.cycleName(s) + (s.AutoRenew ? T(' (تلقائي)', ' (auto)') : ''),
      f > 0 ? money(s.Amount * f, s.Currency) : '', D.parse(s.NextDue), D.shortStatus(s, now), (s.Notes || '').split('\n')[0]]);
  }
  const tot = D.totalsRaw(subs);
  if (tot.length) {
    rows.push([]);
    tot.forEach((t, i) => rows.push([{ v: i ? '' : T('الالتزام الشهري', 'Monthly commitment'), s: S.bold }, { v: '', s: S.bold }, { v: '', s: S.bold }, { v: '', s: S.bold }, { v: '', s: S.bold }, { v: '', s: S.bold },
      t.cur === BTC ? { v: t.value, s: S.bold } : { v: Math.round(t.value * 100) / 100, s: S.boldNum }, { v: D.curName(t.cur), s: S.bold }, { v: '', s: S.bold }, { v: '', s: S.bold }]));
  }
  return { name: T('الاشتراكات', 'Subscriptions'), rtl: !L.en, freeze: 1, cols: [26, 18, 18, 13, 10, 20, 16, 17, 20, 30], rows };
}

function summarySheet(data, scopeName, periodName) {
  const { pays, subs } = data;
  const rows = [
    [{ v: T('تقرير المصروفات', 'Expense report'), s: S.title }],
    [{ v: T('يشمل: ', 'Covers: ') + scopeName, s: S.muted }],
    [{ v: T('الفترة: ', 'Period: ') + periodName, s: S.muted }],
    [{ v: T('اتعمل: ', 'Created: ') + D.short(new Date()), s: S.muted }],
    [],
  ];
  const sectionTitle = t => rows.push([{ v: t, s: S.title }]);

  sectionTitle(T('المدفوع حسب الجروب', 'Paid by group'));
  rows.push(head([T('الجروب', 'Group'), T('الجروب الفرعي', 'Sub-group'), T('العملة', 'Currency'), T('عدد المدفوعات', 'Payments'), T('الإجمالي', 'Total')]));
  const byGroup = new Map();
  for (const x of pays) {
    const k = x.at.top + '\u0001' + x.at.sub + '\u0001' + x.p.Currency;
    const e = byGroup.get(k) || { top: x.at.top, sub: x.at.sub, cur: x.p.Currency, n: 0, v: 0 };
    e.n++; e.v += x.p.Amount; byGroup.set(k, e);
  }
  const g = [...byGroup.values()].sort((a, b) => a.top.localeCompare(b.top) || a.sub.localeCompare(b.sub) || a.cur.localeCompare(b.cur));
  for (const e of g) rows.push([e.top, e.sub, D.curName(e.cur), e.n, money(e.v, e.cur)]);
  if (!g.length) rows.push([{ v: T('مفيش مدفوعات في الفترة دي', 'No payments in this period'), s: S.muted }]);
  rows.push([]);

  sectionTitle(T('المدفوع حسب الشهر', 'Paid by month'));
  rows.push(head([T('الشهر', 'Month'), T('العملة', 'Currency'), T('عدد المدفوعات', 'Payments'), T('الإجمالي', 'Total')]));
  const byMonth = new Map();
  for (const x of pays) {
    const key = x.d.getFullYear() + '-' + p2(x.d.getMonth() + 1);
    const k = key + '\u0001' + x.p.Currency;
    const e = byMonth.get(k) || { key, label: D.monthName(x.d.getMonth()) + ' ' + x.d.getFullYear(), cur: x.p.Currency, n: 0, v: 0 };
    e.n++; e.v += x.p.Amount; byMonth.set(k, e);
  }
  const m = [...byMonth.values()].sort((a, b) => a.key.localeCompare(b.key) || a.cur.localeCompare(b.cur));
  for (const e of m) rows.push([e.label, D.curName(e.cur), e.n, money(e.v, e.cur)]);
  if (!m.length) rows.push([{ v: '—', s: S.muted }]);
  rows.push([]);

  sectionTitle(T('أكتر حاجات صرفت عليها', 'Top spending'));
  rows.push(head([T('الاشتراك', 'Subscription'), T('الجروب', 'Group'), T('العملة', 'Currency'), T('عدد المدفوعات', 'Payments'), T('الإجمالي', 'Total')]));
  const bySub = new Map();
  for (const x of pays) {
    const k = x.p.SubId + '\u0001' + x.p.Currency;
    const e = bySub.get(k) || { name: x.p.Name, place: x.at.sub ? x.at.top + ' › ' + x.at.sub : x.at.top, cur: x.p.Currency, n: 0, v: 0 };
    e.n++; e.v += x.p.Amount; bySub.set(k, e);
  }
  const perCur = new Map();
  for (const e of bySub.values()) { if (!perCur.has(e.cur)) perCur.set(e.cur, []); perCur.get(e.cur).push(e); }
  let any = false;
  for (const [, list] of [...perCur.entries()].sort((a, b) => a[0].localeCompare(b[0])))
    for (const e of list.sort((a, b) => b.v - a.v).slice(0, 5)) { rows.push([e.name, e.place, D.curName(e.cur), e.n, money(e.v, e.cur)]); any = true; }
  if (!any) rows.push([{ v: '—', s: S.muted }]);
  rows.push([]);

  sectionTitle(T('الالتزامات الشهرية الحالية', 'Current monthly commitments'));
  rows.push(head([T('العملة', 'Currency'), T('الإجمالي الشهري (تقريباً)', 'Monthly total (approx.)'), T('عدد الاشتراكات', 'Subscriptions')]));
  const tot = D.totalsRaw(subs);
  for (const t of tot) rows.push([D.curName(t.cur), money(t.value, t.cur), subs.filter(s => s.Currency === t.cur && D.monthlyFactor(s) > 0).length]);
  if (!tot.length) rows.push([{ v: '—', s: S.muted }]);
  return { name: T('ملخص', 'Summary'), rtl: !L.en, cols: [26, 22, 14, 16, 16], rows };
}

export function exportDialog(pre = {}) {
  const today = D.dateOnly(new Date());
  let scope = pre.gid && Store.g(pre.gid) ? pre.gid : 'all';
  let subId = '';
  if (pre.subId) { const s = Store.data.Subs.find(x => x.Id === pre.subId); if (s) { scope = s.GroupId || 'all'; subId = s.Id; } }

  const scopeItems = [['all', T('كل حاجة', 'Everything')]];
  for (const g of Store.tops()) {
    scopeItems.push([g.Id, T('جروب: ', 'Group: ') + g.Name]);
    for (const k of Store.kids(g.Id)) scopeItems.push([k.Id, '      ' + g.Name + ' › ' + k.Name]);
  }
  const scopeSel = select(scopeItems, scope, v => { scope = v; subId = ''; buildSubSel(); upd(); });
  const subWrap = h('div', { style: { marginTop: '10px' } });
  const buildSubSel = () => {
    const list = subsOfScope(scope).filter(s => s.Active || Store.data.History.some(p => p.SubId === s.Id))
      .sort((a, b) => a.Name.localeCompare(b.Name));
    const items = [['', T('كل الاشتراكات اللي فيه', 'All its subscriptions')], ...list.map(s => [s.Id, T('اشتراك واحد: ', 'One subscription: ') + s.Name + (s.Active ? '' : T(' (خلص)', ' (ended)'))])];
    if (!items.some(x => x[0] === subId)) subId = '';
    subWrap.replaceChildren(select(items, subId, v => { subId = v; upd(); }));
  };
  buildSubSel();

  const period = pills([['month', T('الشهر ده', 'This month')], ['3m', T('آخر 3 شهور', 'Last 3 months')], ['year', T('السنة دي', 'This year')], ['all', T('كل الفترة', 'All time')], ['custom', T('من تاريخ لتاريخ', 'Date range')]],
    ['year'], false, () => upd());
  let from = new Date(today.getFullYear(), today.getMonth(), 1), to = today;
  const fromF = dateField(from, today, v => { from = v; upd(); });
  const toF = dateField(to, today, v => { to = v; upd(); });
  const range = h('div', { style: { display: 'none', gridTemplateColumns: '1fr 1fr', gap: '10px', marginTop: '10px' } },
    h('div', null, h('div.dim', { style: { fontSize: '12.5px', marginBottom: '6px' } }, T('من', 'From')), fromF),
    h('div', null, h('div.dim', { style: { fontSize: '12.5px', marginBottom: '6px' } }, T('لحد', 'To')), toF));

  const layout = pills([['one', T('متجمّع في جدول واحد', 'All in one table')], ['split', T('كل جروب في شيت لوحده', 'One sheet per group')]], ['one'], false, () => upd());
  const layoutBox = h('div', null, h('label.label', { style: { marginTop: '18px' } }, T('شكل المدفوعات', 'Payments layout')), layout);
  const parts = pills([['sum', T('ملخص', 'Summary')], ['pay', T('المدفوعات', 'Payments')], ['subs', T('الاشتراكات', 'Subscriptions')]], ['sum', 'pay', 'subs'], true, () => upd());
  const info = h('div.infobox');

  const opts = () => ({ scope, subId, period: period.value || 'year', from: from > to ? to : from, to: from > to ? from : to });
  const splitKeys = o => {   // what "one sheet per group" splits by
    if (o.subId) return null;
    if (o.scope === 'all') return 'top';
    const g = Store.g(o.scope);
    return g && !g.ParentId && Store.kids(g.Id).length ? 'sub' : null;
  };
  const upd = () => {
    const o = opts();
    range.style.display = o.period === 'custom' ? 'grid' : 'none';
    layoutBox.style.display = splitKeys(o) && parts.values.includes('pay') ? '' : 'none';
    const d = collect(o);
    const bits = [];
    if (parts.values.includes('pay') || parts.values.includes('sum')) bits.push(T('مدفوعات الفترة دي: ', 'payments in this period: ') + d.pays.length);
    if (parts.values.includes('subs') || parts.values.includes('sum')) bits.push(D.subsText(d.subs.length) + T(' شغالين', ' active'));
    info.textContent = parts.values.length ? T('هيتصدّر: ', 'Will export: ') + bits.join(' • ') : T('اختار حاجة واحدة على الأقل تتصدّر.', 'Choose at least one thing to export.');
  };

  const ok = btn(T('تصدير', 'Export'), 'primary', async () => {
    const o = opts(), want = parts.values;
    if (!want.length) return toast(T('اختار حاجة واحدة على الأقل تتصدّر', 'Choose at least one thing to export'), true);
    const d = collect(o);
    const scopeName = o.subId ? (Store.data.Subs.find(s => s.Id === o.subId) || {}).Name : o.scope === 'all' ? T('كل الاشتراكات', 'All subscriptions') : Store.pathOf(Store.g(o.scope));
    const [pf, pt] = periodRange(o.period, o.from, o.to);
    const periodName = o.period === 'all' ? T('كل الفترة', 'All time') : D.short(pf) + ' — ' + D.short(pt || today);
    const sheets = [];
    if (want.includes('sum')) sheets.push(summarySheet(d, scopeName, periodName));
    if (want.includes('pay')) {
      const by = layout.value === 'split' ? splitKeys(o) : null;
      if (!by) sheets.push(paymentsSheet(T('المدفوعات', 'Payments'), d.pays));
      else {
        const groups = new Map();
        for (const x of d.pays) {
          const k = by === 'top' ? (x.at.top || T('بدون جروب', 'No group')) : (x.at.sub || T('في الجروب نفسه', 'In the group itself'));
          if (!groups.has(k)) groups.set(k, []);
          groups.get(k).push(x);
        }
        if (!groups.size) sheets.push(paymentsSheet(T('المدفوعات', 'Payments'), []));
        for (const [k, list] of [...groups.entries()].sort((a, b) => a[0].localeCompare(b[0]))) sheets.push(paymentsSheet(k, list));
      }
    }
    if (want.includes('subs')) sheets.push(subsSheet(d.subs));
    const bytes = buildXlsx(sheets);
    const fileName = (T('مصاريف', 'expenses') + ' - ' + scopeName + ' - ' + D.dayKey(today)).replace(/[\\/:*?"<>|]+/g, ' ') + '.xlsx';
    if (!isApp) {   // browser preview: plain download
      const a = h('a', { href: URL.createObjectURL(new Blob([bytes], { type: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet' })), download: fileName });
      document.body.append(a); a.click(); a.remove();
      closeModal(); toast(T('اتعمل ملف Excel ✓', 'Excel file created ✓'));
      return;
    }
    let path = await native.pickSave(T('حفظ ملف Excel', 'Save Excel file'), fileName, 'Excel', ['xlsx']);
    if (!path) return;
    if (!/\.xlsx$/i.test(path)) path += '.xlsx';
    try {
      await native.writeBytes(path, bytes);
      closeModal();
      toast(T('اتحفظ ملف Excel ✓', 'Excel file saved ✓'), false, { label: T('افتح الملف', 'Open file'), fn: () => native.openPath(path) });
    } catch (e) { toast(T('مقدرتش أحفظ الملف: ', 'Could not save the file: ') + e, true); }
  }, 'download');

  modal([
    h('h2', null, T('تصدير Excel', 'Export to Excel')),
    h('div.muted', { style: { fontSize: '13.5px', margin: '6px 0 18px' } }, T('ملف فيه شرح مصاريفك: ملخص، والمدفوعات، والاشتراكات.', 'A file explaining your spending: summary, payments and subscriptions.')),
    h('label.label', null, T('عايز تصدّر إيه؟', 'What to export?')), scopeSel, subWrap,
    h('label.label', { style: { marginTop: '18px' } }, T('الفترة', 'Period')), period, range,
    layoutBox,
    h('label.label', { style: { marginTop: '18px' } }, T('الملف يكون فيه', 'Include')), parts,
    info,
    h('div.btns', null, ok, btn(T('إلغاء', 'Cancel'), 'ghost', () => closeModal())),
  ], { width: 560, defaultBtn: ok });
  upd();
}
