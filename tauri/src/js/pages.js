// Pages and dialogs.
import { D, T, L, Store, Finder, CURRENCIES, BTC, PAL, hex, due, newGroup } from './core.js';
import { h, txt, icon, btn, ibtn, link, pills, toggleRow, segmented, select, dateField, popover, menuItem, modal, closeModal, toast, stagger, countUp, shake } from './ui.js';
import { C, VERSION } from './ctx.js';
import { native, isApp } from './backend.js';
import * as Sound from './sound.js';

// ===================================================================== shared bits
export function header(pre, title, sub, ...actions) {
  return h('div.head', null,
    h('div.grow', null,
      pre ? h('div.h-pre', null, pre) : null,
      h('div.h1', null, title),
      sub ? h('div.h-sub', null, sub) : null),
    actions.length ? h('div.row', null, actions) : null);
}
function crumbs(current, parent) {
  return h('div.crumbs', null,
    link(T('الرئيسية', 'Home'), () => C.goHome()),
    parent ? [txt('›'), link(parent.Name, () => C.openGroup(parent.Id))] : null,
    txt('›'), txt(current));
}
export const empty = text => h('div.empty', null, text);
const section = text => h('div.section', null, text);

function statusPill(s, now, cls = 'status') {
  const color = D.statusColor(s, now);
  const el = h('span.' + cls, { style: { color, background: `color-mix(in srgb, ${color} 14%, transparent)` } }, D.shortStatus(s, now));
  if (D.statusKey(s, now) === 'late') el.classList.add('pulse');
  return el;
}
function payBtn(s, small) {
  const b = btn(T('تم الدفع', 'Paid'), 'green' + (small ? ' small' : ''), () => C.askPay(s, b));
  return b;
}
// the group a subscription belongs to, in the group's own color
export const gtag = g => g ? h('span.gtag', { dir: 'auto', title: Store.pathOf(g), vars: { '--gc': Store.colorOf(g) } }, Store.pathOf(g)) : null;
function badge(d) { return h('div.badge', null, h('b', null, d.getDate()), h('small', null, D.monthShort(d.getMonth()))); }

// full card used on group / search pages
export function subCard(s, now, showPath, anim) {
  const d = due(s);
  const color = D.statusColor(s, now);
  const g = Store.groupOf(s);
  const box = h('div.card.sub', { 'data-sub': s.Id, vars: { '--gc': Store.colorOf(g) } }, badge(d));
  const card = h('div.sub-in');
  box.append(card);
  const info = h('div', { style: { minWidth: 0 } },
    h('div.name.ell', null, s.Name),
    h('div.chips', null,
      h('span.chip', null, D.cycleName(s)),
      s.AutoRenew ? h('span.chip.auto', null, T('بيتجدد تلقائي', 'Auto-renews')) : null,
      gtag(g)),
    s.Notes ? h('div.notes.ell', { title: s.Notes }, s.Notes.split('\n')[0]) : null);
  const money = h('div.money', null, h('b', null, D.money(s.Amount, s.Currency)), h('span', { style: { color } }, D.shortStatus(s, now)));
  const acts = h('div.acts', null,
    !s.AutoRenew ? payBtn(s, true) : null,
    ibtn('download', T('تصدير Excel للاشتراك ده', 'Export this one to Excel'), () => C.exportExcel({ subId: s.Id })),
    ibtn('edit', T('تعديل', 'Edit'), () => C.edit(s)),
    ibtn('trash', T('حذف', 'Delete'), () => C.deleteSub(s)));
  card.append(h('div.top', null, info, money, acts));
  if (s.Recurrence !== 'once') {
    const fill = h('i', { style: { background: color } });
    card.append(h('div.bar', null, fill));
    const w = (D.progress(s, now) * 100).toFixed(1) + '%';
    if (anim) requestAnimationFrame(() => requestAnimationFrame(() => fill.style.width = w));
    else { fill.style.transition = 'none'; fill.style.width = w; }
  }
  card.append(h('div.bottom', null, h('span', null, D.leftText(s, now)), h('span', null, T('الميعاد: ', 'Due: ') + D.dayMonth(d) + ' • ' + D.time12(d))));
  return box;
}

// ===================================================================== Home
const collapsed = new Set(), expanded = new Set();

export class HomePage {
  constructor() { this.key = 'home'; }
  build(anim) {
    const now = new Date();
    const subs = Store.active();
    const body = h('div.page-body');
    const isLate = s => !s.AutoRenew && due(s) <= now;
    const late = subs.filter(isLate).length;
    const week = subs.filter(s => !isLate(s) && due(s) <= D.addDays(now, 7)).length;
    const title = late && week ? late + T(' متأخر و', ' overdue, ') + week + T(' الأسبوع ده', ' due this week')
      : late ? late + T(' متأخر، ومفيش جديد الأسبوع ده', ' overdue, nothing new this week')
        : week ? D.datesText(week) + T(' الأسبوع ده', ' this week') : T('مفيش حاجة عليك الأسبوع ده', 'Nothing due this week');
    body.append(header(D.pretty(now), title, null, btn(T('اشتراك جديد', 'New subscription'), 'primary', () => C.addNew(null), 'plus')));

    // monthly total ticket + a roll of the next 14 days (click a day to see only its tickets)
    const total = h('div.total', null, h('div.label', null, T('بتدفع كل شهر تقريبًا', 'You pay about, each month')));
    const sums = h('div'), totals = D.totalsRaw(subs);
    if (!totals.length) sums.append(h('div.val', null, '0'));
    totals.forEach((t, k) => {
      const v = h('div.val'); sums.append(v);
      const fmt = x => D.money(t.cur === BTC ? x : Math.round(x), t.cur);
      if (anim) countUp(v, t.value, fmt, 700 + k * 120); else v.textContent = fmt(t.value);
    });
    total.append(sums);
    const roll = h('div.roll');
    const cell = (key, cls, label, ...kids) => roll.append(h('button' + cls + (this.pick === key ? '.on' : ''), {
      type: 'button', title: label, 'aria-label': label, 'aria-pressed': String(this.pick === key), onclick: () => { this.pick = this.pick === key ? null : key; C.refresh(false); },
    }, kids));
    cell('late', '.late' + (late ? '' : '.none'), T('المتأخر: ', 'Overdue: ') + late, h('b', null, late), h('small', null, T('متأخر', 'overdue')));
    for (let n = 0; n < 14; n++) {
      const day = D.addDays(D.dateOnly(now), n), k = D.dayKey(day);
      const items = subs.filter(s => D.dayKey(due(s)) === k);
      cell(k, n ? '' : '.today', D.dayMonth(day) + ': ' + D.subsText(items.length),
        h('small', null, n ? D.dayShort(day.getDay()).replace(/^ال/, '') : T('اليوم', 'Today')), h('b', null, day.getDate()),
        h('div.stack', null, items.length > 8 ? h('em', { dir: 'ltr' }, '+' + (items.length - 8)) : null, items.slice(0, 8).map(s => h('i', { style: { background: Store.colorOf(Store.groupOf(s)) } }))));
    }
    const hero = h('div.hero', null, total, roll);
    body.append(anim ? stagger(hero, 0) : hero);

    const byGroup = Store.data.Settings.HomeView !== 'date';
    body.append(h('div.row', { style: { marginBottom: '14px' } },
      h('div.section.grow', { style: { margin: 0 } }, this.pick === 'late' ? T('المتأخر', 'Overdue') : this.pick ? D.dayMonth(D.parse(this.pick + ' 00:00')) : T('اللي جاي قريب', 'Coming up')),
      this.pick ? link(T('رجّع الكل', 'Show all'), () => { this.pick = null; C.refresh(false); }) : null,
      subs.length ? segmented([['group', T('حسب الجروب', 'By group')], ['date', T('حسب التاريخ', 'By date')]], byGroup ? 'group' : 'date',
        v => { Store.data.Settings.HomeView = v; C.save(); C.refresh(true); }) : null));

    if (!subs.length) { body.append(stagger(empty(T('لسه مفيش اشتراكات. دوس "+ اشتراك جديد" وابدأ.', 'No subscriptions yet. Click "+ New subscription" to start.')), 0)); return body; }
    let i = 0;
    const picked = this.pick === 'late' ? subs.filter(isLate) : this.pick ? subs.filter(s => D.dayKey(due(s)) === this.pick) : null;
    if (picked && !picked.length) { body.append(empty(this.pick === 'late' ? T('مفيش حاجة متأخرة.', 'Nothing is overdue.') : T('مفيش مواعيد في اليوم ده.', 'Nothing on this day.'))); return body; }
    if (!byGroup) {
      for (const s of [...(picked || subs)].sort((a, b) => due(a) - due(b)).slice(0, picked ? 99 : 12)) body.append(anim ? stagger(this.dateRow(s, now), i++) : this.dateRow(s, now));
      return body;
    }
    const horizon = D.addDays(D.dateOnly(now), 15);
    const near = picked || subs.filter(s => due(s) < horizon);
    if (!near.length) { body.append(empty(T('مفيش مواعيد في الأسبوعين الجايين.', 'Nothing due in the next two weeks.'))); return body; }
    const groups = new Map();
    for (const s of near) {
      const t = Store.top(Store.groupOf(s));
      const k = t ? t.Id : '';
      if (!groups.has(k)) groups.set(k, { top: t, items: [] });
      groups.get(k).items.push(s);
    }
    const list = [...groups.values()].map(x => (x.items.sort((a, b) => due(a) - due(b)), x)).sort((a, b) => due(a.items[0]) - due(b.items[0]));
    for (const g of list) body.append(anim ? stagger(this.groupBlock(g.top, g.items, now), i++, 80) : this.groupBlock(g.top, g.items, now));
    body.append(h('div.dim', { style: { fontSize: '14.5px', margin: '2px 4px' } }, T('بيظهر هنا المتأخر واللي ميعاده خلال أسبوعين.', 'Showing overdue items and anything due in the next two weeks.')));
    return body;
  }

  groupBlock(top, items, now) {
    const gid = top ? top.Id : '';
    const color = top ? Store.colorOf(top) : hex(PAL[7]);
    const isClosed = collapsed.has(gid);
    const chev = icon('chevron', 15, 2.5, 'chev' + (isClosed ? ' closed' : ''));
    const late = items.filter(s => !s.AutoRenew && due(s) <= now).length;
    const soon = items.filter(s => !s.AutoRenew && due(s) > now && due(s) <= D.addDays(now, 3)).length;
    const pill = (text, color) => h('span.pill', { style: { color, background: `color-mix(in srgb, ${color} 15%, transparent)` } }, text);
    const head = h('div.gblock-head', null,
      h('div', { style: { display: 'grid', placeItems: 'center', color: 'var(--muted2)' } }, chev),
      h('div', { style: { minWidth: 0 } },
        h('div.gblock-title', null, h('span.ell', null, top ? top.Name : T('بدون جروب', 'No group'))),
        h('div.gblock-sub.ell', null, D.subsText(items.length) + ' • ' + D.sumText(items))),
      h('div.row.pills-mini', { style: { gap: 0 } }, late ? pill(late + ' ' + T('متأخر', 'overdue'), 'var(--red)') : null, soon ? pill(soon + ' ' + T('خلال 3 أيام', 'in 3 days'), 'var(--orange)') : null),
      h('div.row', { style: { marginInlineStart: '14px', gap: '16px' } },
        payable(items).length > 1 ? link(T('ادفع كذا مرة واحدة', 'Pay several'), () => C.payMany(items, (top ? top.Name : '') + T(' — اللي جاي قريب', ' — coming up'))) : null,
        link(T('فتح الجروب', 'Open group'), () => gid && C.openGroup(gid))));

    const inner = h('div', { style: { paddingBottom: '6px' } });
    const parts = new Map();
    for (const s of items) { if (!parts.has(s.GroupId)) parts.set(s.GroupId, []); parts.get(s.GroupId).push(s); }
    const ordered = [...parts.entries()].sort((a, b) => (a[0] === gid ? -1 : b[0] === gid ? 1 : due(a[1][0]) - due(b[1][0])));
    const multi = ordered.length > 1 || (ordered.length === 1 && ordered[0][0] !== gid);
    for (const [pg, list] of ordered) {
      if (multi) {
        const sg = Store.g(pg);
        const own = pg === gid || !sg;
        inner.append(h('div.sublabel' + (own ? '' : '.click'), { onclick: own ? null : () => C.openGroup(sg.Id), title: own ? null : T('فتح ', 'Open ') + sg.Name },
          own ? T('في الجروب نفسه', 'Directly in this group') : sg.Name, h('span.dim', null, list.length + '  •  ' + D.sumText(list)),
          !own && payable(list).length > 1 ? h('span', { style: { marginInlineStart: 'auto' } }, link(T('ادفعهم مع بعض', 'Pay these together'), () => C.payMany(list, Store.pathOf(sg)))) : null));
      }
      const pk = gid + '/' + pg;
      const limit = expanded.has(pk) ? Infinity : 4;
      list.slice(0, limit).forEach(s => inner.append(this.line(s, now)));
      if (list.length > limit) {
        const rest = list.slice(limit);
        const more = h('div.more', null, link(T('+ عرض ', '+ Show ') + rest.length + T(' كمان', ' more'), () => {
          expanded.add(pk);
          rest.forEach((s, k) => { const ln = this.line(s, now); stagger(ln, k, 35); more.before(ln); });
          more.remove();
        }));
        inner.append(more);
      }
    }
    const coll = h('div.collapse' + (isClosed ? '.closed' : ''), null, inner);
    head.addEventListener('click', () => {
      const close = !collapsed.has(gid);
      close ? collapsed.add(gid) : collapsed.delete(gid);
      chev.classList.toggle('closed', close);
      coll.classList.toggle('closed', close);
    });
    return h('div.gblock', { vars: { '--gc': color } }, head, coll);
  }

  line(s, now) {
    const d = due(s);
    const meta = D.cycleName(s) + (s.AutoRenew ? ' • ' + T('بيتجدد تلقائي', 'Auto-renews') : '') + (s.Notes ? ' • ' + s.Notes.split('\n')[0] : '');
    return h('div.line', { 'data-sub': s.Id, vars: { '--gc': Store.colorOf(Store.groupOf(s)) }, onclick: () => C.edit(s), title: T('تعديل', 'Edit') },
      badge(d),
      h('div.info', null, h('div.name-row', null, h('div.name.ell', { dir: 'auto' }, s.Name)), h('div.name-row', null, gtag(Store.groupOf(s)), h('div.meta.ell', null, meta))),
      h('div.amt', null, D.money(s.Amount, s.Currency)),
      statusPill(s, now),
      s.AutoRenew ? h('span') : payBtn(s, true));
  }

  dateRow(s, now) {
    const d = due(s), g = Store.groupOf(s);
    return h('div.card.drow', { 'data-sub': s.Id, vars: { '--gc': Store.colorOf(g) }, onclick: () => C.openGroup(s.GroupId) },
      badge(d),
      h('div.info', null, h('div.name-row', null, h('div.name.ell', { dir: 'auto' }, s.Name)), h('div.name-row', null, gtag(g), h('div.meta.ell', null, D.cycleName(s)))),
      h('div.amt', null, D.money(s.Amount, s.Currency)),
      statusPill(s, now),
      !s.AutoRenew && d <= D.addDays(now, 7) ? payBtn(s, false) : h('span'));
  }
}

// ===================================================================== Group
export class GroupPage {
  constructor(gid) { this.gid = gid; this.key = gid; }
  build(anim) {
    const body = h('div.page-body');
    const g = Store.g(this.gid);
    if (!g) { body.append(empty(T('الجروب ده مبقاش موجود.', 'This group no longer exists.'))); return body; }
    const now = new Date();
    const parent = g.ParentId ? Store.g(g.ParentId) : null;
    body.append(crumbs(g.Name, parent));
    const deep = Store.subsIn(g, true);
    const color = Store.colorOf(g);
    let stats = D.subsText(deep.length);
    const tot = D.totals(deep);
    if (tot.length) stats += ' • ' + tot.join(' + ') + T(' / شهرياً', ' / month');
    if (g.DefaultCycle === 'd28') stats += T(' • الجديد هنا كل 28 يوم', ' • new items: every 28 days');
    body.append(h('div.row.ghead', { style: { marginBottom: '24px', gap: '14px' } },
      h('div.gtile', { style: { background: color }, vars: { '--gc': color } }),
      h('div.grow', null, h('div.h1', { style: { margin: 0, fontSize: '28px' } }, g.Name), h('div.h-sub', null, stats)),
      payable(deep).length > 1 ? btn(T('دفع مجمّع', 'Pay several'), 'ghost', () => C.payMany(g.ParentId ? Store.subsIn(g, false) : deep, Store.pathOf(g)), 'check') : null,
      btn(T('Excel', 'Excel'), 'ghost', () => C.exportExcel({ gid: g.Id }), 'download'),
      btn(T('تعديل', 'Edit'), 'ghost', () => C.editGroup(g), 'edit'),
      btn(T('حذف', 'Delete'), 'danger-ghost', () => C.deleteGroup(g), 'trash'),
      btn(T('+ اشتراك هنا', '+ Add here'), 'primary', () => C.addNew(g.Id))));
    let i = 0;
    if (!g.ParentId) {
      const kids = Store.kids(g.Id);
      if (kids.length) body.append(h('div.muted2', { style: { fontSize: '15px', fontWeight: 600, marginBottom: '10px' } }, T('الجروبات الفرعية', 'Sub-groups')));
      const tiles = h('div.tiles');
      for (const k of kids) {
        const ks = Store.subsIn(k, false), kt = D.totals(ks).join(' + ');
        const t = h('div.card.lift.tile', { onclick: () => C.openGroup(k.Id) }, h('div.t.ell', null, k.Name), h('div.s.ell', null, D.subsText(ks.length) + (kt ? ' • ' + kt : '')));
        tiles.append(anim ? stagger(t, i++) : t);
      }
      const add = h('div.card.tile.add', { onclick: () => C.addGroup(g.Id), style: { minHeight: kids.length ? '74px' : '48px', width: 'auto' } }, icon('plus', 15, 2.2), T('جروب فرعي جوّه ', 'Sub-group in ') + g.Name);
      tiles.append(anim ? stagger(add, i++) : add);
      body.append(tiles);
    }
    const list = (g.ParentId ? Store.subsIn(g, false) : deep).sort((a, b) => due(a) - due(b));
    body.append(section(T('الاشتراكات', 'Subscriptions')));
    if (!list.length) body.append(empty(T('مفيش اشتراكات هنا لسه.', 'No subscriptions here yet.')));
    for (const s of list) { const c = subCard(s, now, s.GroupId !== g.Id, anim); body.append(anim ? stagger(c, i++) : c); }
    return body;
  }
}

// ===================================================================== Add / edit subscription
const CYCLES = () => [
  ['monthly', T('شهري', 'Monthly')], ['d28', T('كل 28 يوم', 'Every 28 days')], ['yearly', T('سنوي', 'Yearly')], ['days', T('كل X يوم', 'Every X days')],
  ['weekly', T('أسبوعي', 'Weekly')], ['quarterly', T('كل 3 شهور', 'Every 3 months')], ['semiannual', T('كل 6 شهور', 'Every 6 months')], ['once', T('مرة واحدة', 'One time')],
];
export class EditPage {
  constructor(s, isNew) { this.s = s; this.isNew = isNew; this.key = 'edit'; this.noRefresh = true; this.narrow = true; }
  footer() {
    return h('div.inner', null,
      btn(T('حفظ', 'Save'), 'primary big', () => this.save()),
      btn(T('إلغاء', 'Cancel'), 'ghost', () => C.back()),
      h('div.grow'),
      this.isNew ? null : btn(T('حذف الاشتراك', 'Delete subscription'), 'danger-ghost', () => C.deleteSub(this.s), 'trash'));
  }
  build(anim) {
    const S = this.s;
    const body = h('div.page-body.narrow');
    body.append(crumbs(this.isNew ? T('اشتراك جديد', 'New subscription') : T('تعديل', 'Edit'), null));
    body.append(h('div.h1.ell', { style: { marginBottom: '22px', fontSize: '28px' } }, this.isNew ? T('اشتراك جديد', 'New subscription') : T('تعديل: ', 'Edit: ') + S.Name));
    const field = (label, ...el) => h('div.field', null, h('label.label', null, label), el);
    const card = h('div.card.form-card');

    this.tName = h('input.input', { value: S.Name, maxlength: 120 });
    card.append(field(T('الاسم', 'Name'), this.tName));

    const opts = [];
    for (const t of Store.tops()) { opts.push([t.Id, t.Name]); for (const k of Store.kids(t.Id)) opts.push([k.Id, t.Name + ' › ' + k.Name, 'kidopt']); }
    let cycleTouched = false;
    this.dGroup = select(opts, S.GroupId, v => {
      if (this.isNew && !cycleTouched) { this.pCyc.set(Store.defaultCycleFor(v) === 'd28' ? 'd28' : 'monthly'); this.updateCycle(); }
    });
    card.append(field(T('الجروب', 'Group'), this.dGroup));

    const amt = S.Amount === 0 && this.isNew ? '' : String(+S.Amount.toFixed(S.Currency === BTC ? 8 : 2));
    this.tAmount = h('input.input', { value: amt, inputmode: 'decimal', dir: 'ltr', style: { textAlign: L.en ? 'left' : 'right' } });
    this.pCur = pills(CURRENCIES.map(c => [c, D.curName(c)]), [S.Currency], false);
    card.append(h('div', { style: { display: 'grid', gridTemplateColumns: '200px 1fr', gap: '18px' } },
      field(T('المبلغ', 'Amount'), this.tAmount), field(T('العملة', 'Currency'), this.pCur)));

    const code = S.Recurrence === 'days' ? (S.CycleDays === 28 ? 'd28' : 'days') : S.Recurrence;
    this.pCyc = pills(CYCLES(), [code], false, () => { cycleTouched = true; this.updateCycle(); });
    this.tDays = h('input.input', { value: S.Recurrence === 'days' && S.CycleDays !== 28 ? S.CycleDays : 30, style: { width: '90px', textAlign: 'center' }, inputmode: 'numeric' });
    this.daysBox = h('div.row', { style: { margin: '10px 0 0' } }, txt(T('كل', 'Every'), 'muted'), this.tDays, txt(T('يوم (بتتحسب من يوم الدفع)', 'days (counted from the payment day)'), 'muted'));
    this.hint = h('div.hint');
    card.append(field(T('بيتكرر', 'Repeats'), this.pCyc, this.daysBox, this.hint));

    const d = due(S) || D.addDays(D.dateOnly(new Date()), 7);
    this.fDate = dateField(d, null);
    this.tTime = h('input.input', { value: D.hhmm(due(S) ? d : new Date(2000, 0, 1, 10, 0)), dir: 'ltr', style: { textAlign: 'center' }, title: T('الساعة بنظام 24 ساعة، مثلاً 10:00 أو 21:30', '24-hour time, e.g. 10:00 or 21:30') });
    card.append(field(this.isNew ? T('أول ميعاد دفع', 'First due date') : T('ميعاد الدفع الجاي', 'Next due date'),
      h('div', { style: { display: 'grid', gridTemplateColumns: '1fr 130px', gap: '12px' } }, this.fDate, this.tTime)));

    this.tgAuto = toggleRow(T('بيتجدد تلقائي', 'Auto-renews'), T('مش هتحتاج تدوس "تم الدفع" كل مرة — بيتسجل لوحده', 'No need to click "Paid" each time — it is recorded automatically'), S.AutoRenew);
    card.append(h('div.field', null, this.tgAuto));

    this.pRem = pills([['7', T('قبلها بأسبوع', 'A week before')], ['3', T('قبلها بـ 3 أيام', '3 days before')], ['1', T('قبلها بيوم', 'A day before')], ['0', T('في نفس الميعاد', 'At due time')]],
      S.Reminders.map(String), true);
    card.append(field(T('نبّهني', 'Remind me'), this.pRem));

    this.tNotes = h('textarea.input', { value: S.Notes });
    card.append(field(T('ملاحظات (اختياري)', 'Notes (optional)'), this.tNotes));

    body.append(anim ? stagger(card, 1) : card);
    this.updateCycle();
    if (this.isNew) setTimeout(() => this.tName.focus(), 80);
    return body;
  }
  updateCycle() {
    const c = this.pCyc.value || 'monthly';
    this.daysBox.style.display = c === 'days' ? '' : 'none';
    const hints = {
      d28: T('الـ 28 يوم بتبدأ تتحسب من يوم ما تدوس "تم الدفع" — ولو نسيت تسجّل في نفس اليوم، تقدر تختار اليوم اللي دفعت فيه فعلاً.', 'The 28 days start counting from when you click "Paid" — if you forgot to record it that day, you can pick the day you actually paid.'),
      days: T('زي الـ 28 يوم: العدّ بيبدأ من يوم الدفع اللي بتسجله.', 'Like the 28-day cycle: counting starts from the payment day you record.'),
      monthly: T('بيتجدد في نفس اليوم من كل شهر.', 'Renews on the same day every month.'),
      once: T('بعد ما تدفع هيتشال من القايمة ويتسجل في سجل المدفوعات.', 'Once paid, it is removed from the list and saved in the payment history.'),
    };
    this.hint.textContent = hints[c] || '';
    this.hint.style.display = hints[c] ? '' : 'none';
    if (c === 'once') { this.tgAuto.on = false; this.tgAuto.setEnabled(false); } else this.tgAuto.setEnabled(true);
  }
  save() {
    const S = this.s;
    const name = this.tName.value.trim();
    if (!name) { toast(T('اكتب اسم الاشتراك الأول', 'Enter a subscription name first'), true); return shake(this.tName); }
    const amount = D.amount(this.tAmount.value);
    if (amount === null) { toast(T('المبلغ مش مظبوط — اكتب رقم بس', 'Invalid amount — numbers only'), true); return shake(this.tAmount); }
    const cyc = this.pCyc.value || 'monthly';
    let days = 28;
    if (cyc === 'days') {
      days = parseInt(D.latin(this.tDays.value), 10);
      if (!(days >= 1 && days <= 400)) { toast(T('عدد الأيام لازم يبقى رقم من 1 لـ 400', 'Days must be a number from 1 to 400'), true); return shake(this.tDays); }
    }
    const tm = D.time(this.tTime.value);
    if (!tm) { toast(T('الساعة مش مظبوطة (مثال: 10:00 أو 21:30)', 'Invalid time (e.g. 10:00 or 21:30)'), true); return shake(this.tTime); }
    if (!Store.g(this.dGroup.value)) { toast(T('اختار جروب للاشتراك', 'Choose a group'), true); return; }
    const dt = this.fDate.value;
    const d = new Date(dt.getFullYear(), dt.getMonth(), dt.getDate(), tm[0], tm[1]);
    const oldDue = S.NextDue;
    S.Name = name; S.Amount = amount; S.Currency = this.pCur.value || CURRENCIES[0]; S.GroupId = this.dGroup.value;
    if (cyc === 'd28') { S.Recurrence = 'days'; S.CycleDays = 28; }
    else if (cyc === 'days') { S.Recurrence = 'days'; S.CycleDays = days; }
    else S.Recurrence = cyc;
    S.AutoRenew = cyc !== 'once' && this.tgAuto.on;
    S.Reminders = this.pRem.values.map(Number).sort((a, b) => b - a);
    S.Notes = this.tNotes.value.trim();
    S.NextDue = D.str(d); S.AnchorDay = d.getDate();
    if (this.isNew || S.NextDue !== oldDue) { S.Fired = []; S.SnoozeUntil = null; S.LastOverdueNotice = null; }
    C.saveEdit(S, this.isNew);
  }
}

// ===================================================================== Settings
export class SettingsPage {
  constructor() { this.key = 'settings'; this.narrow = true; }
  build(anim) {
    const st = Store.data.Settings;
    const body = h('div.page-body.narrow');
    body.append(h('div.h1', { style: { marginBottom: '22px', fontSize: '28px' } }, T('الإعدادات', 'Settings')));
    let i = 0;
    const box = (title, ...items) => { const b = h('div.card.box', null, h('h3', null, title), items); body.append(anim ? stagger(b, i++, 70) : b); return b; };

    box(T('اللغة', 'Language'), pills([['ar', 'العربية'], ['en', 'English']], [st.Lang], false, v => {
      if (v && v !== st.Lang) { st.Lang = v; C.save(); C.applyLanguage(); }
    }));

    box(T('الشكل', 'Appearance'),
      h('label.label', null, T('الألوان', 'Colors')),
      pills([['dark', T('غامق', 'Dark')], ['light', T('فاتح', 'Light')], ['system', T('زي الويندوز', 'Match Windows')]], [st.Theme || 'dark'], false, v => {
        if (v && v !== st.Theme) { st.Theme = v; C.save(); C.applyTheme(); }
      }),
      h('label.label', { style: { marginTop: '16px' } }, T('حجم الخط', 'Text size')),
      h('div.row', { style: { flexWrap: 'wrap', gap: '10px' } },
        pills(C.ZOOMS.map(z => [String(z), Math.round(z * 100) + '%']), [String(st.Zoom || 1)], false, v => { if (v) C.setZoom(+v); })),
      h('div.dim', { style: { fontSize: '14.5px', marginTop: '10px' } }, T('أو استخدم Ctrl و + / − ، و Ctrl و 0 يرجّعه للطبيعي', 'Or use Ctrl and + / −, and Ctrl+0 to reset')));

    const sounds = Sound.SOUNDS();
    if (st.Sound && !Sound.isSynth(st.Sound)) sounds.unshift([st.Sound, st.Sound.split(/[\\/]/).pop() + T(' (ملف خاص)', ' (custom file)')]);
    const cur = st.Sound || 'synth:chime';
    const dd = select(sounds, cur, v => { st.Sound = v; C.save(); Sound.play(v, false); toast(T('اتغير صوت التنبيه', 'Alert sound changed')); });
    const test = btn(T('تجربة', 'Test'), 'ghost', () => Sound.play(dd.value, false), 'play');
    const file = btn(T('ملف...', 'File...'), 'ghost', async () => {
      const p = await native.pickOpen(T('اختار ملف صوت', 'Choose a sound file'), T('ملفات صوت', 'Sound files'), ['wav', 'mp3', 'ogg', 'm4a']);
      if (p) { st.Sound = p; C.save(); C.refresh(false); toast(T('اتغير صوت التنبيه', 'Alert sound changed')); Sound.play(p, false); }
    });
    if (!isApp) file.disabled = true;
    const repeat = toggleRow(T('كرّر الصوت لحد ما ترد على التنبيه', 'Repeat the sound until you respond'), T('لحد دقيقة بالكتير', 'Up to one minute'), st.RepeatSound, on => { st.RepeatSound = on; C.save(); });
    repeat.style.marginTop = '14px';
    box(T('التنبيهات', 'Alerts'), h('label.label', null, T('صوت التنبيه', 'Alert sound')),
      h('div', { style: { display: 'grid', gridTemplateColumns: '1fr auto auto', gap: '10px' } }, dd, test, file), repeat);

    const auto = toggleRow(T('شغّل البرنامج مع الجهاز', 'Start with the computer'), T('عشان ميفوتكش أي تنبيه حتى لو نسيت تفتحه', 'So you never miss an alert, even if you forget to open it'), st.AutoStart, async on => {
      try { await native.autostartSet(on); st.AutoStart = on; C.save(); }
      catch (e) { auto.on = !on; toast(T('مقدرتش أغير الإعداد: ', 'Couldn\'t change the setting: ') + e, true); }
    });
    native.autostartGet().then(v => { if (v !== null && isApp) { auto.on = v; if (st.AutoStart !== v) { st.AutoStart = v; C.save(); } } });
    box(T('التشغيل', 'Startup'), auto);

    box(T('البيانات', 'Data'),
      h('div.row', { style: { flexWrap: 'wrap' } },
        btn(T('فتح مجلد البيانات', 'Open data folder'), 'ghost', () => native.openDir(), 'folder'),
        btn(T('نسخة احتياطية', 'Backup'), 'ghost', () => this.exportData(), 'download'),
        btn(T('استرجاع نسخة', 'Restore backup'), 'ghost', () => this.importData(), 'upload'),
        btn(T('تصدير Excel', 'Export to Excel'), 'ghost', () => C.exportExcel({}), 'download')),
      h('div.dim', { style: { fontSize: '14.5px', marginTop: '12px', lineHeight: 1.6 } }, T('بياناتك متخزنة على جهازك بس، في: ', 'Your data is stored only on this computer, in: ') + Store.dir));

    body.append(h('div.dim', { style: { fontSize: '14.5px', margin: '6px 4px' } }, T('مواعيد الدفع — الإصدار ', 'Payment Reminder — version ') + VERSION));
    return body;
  }
  async exportData() {
    const p = await native.pickSave(T('حفظ نسخة احتياطية', 'Save a backup'), 'payment-reminder-backup-' + D.dayKey(new Date()) + '.json');
    if (!p) return;
    try { await native.writeText(p, JSON.stringify(Store.data)); toast(T('اتعملت النسخة الاحتياطية ✓', 'Backup saved ✓')); }
    catch (e) { toast(T('حصلت مشكلة: ', 'Something went wrong: ') + e, true); }
  }
  async importData() {
    const p = await native.pickOpen(T('اختار ملف النسخة', 'Choose the backup file'), 'JSON', ['json']);
    if (!p) return;
    let data;
    try { data = Store.normalize(JSON.parse(await native.readText(p))); }
    catch (e) { toast(T('الملف ده مش نسخة صالحة: ', 'This file is not a valid backup: ') + e, true); return; }
    confirmDialog(T('استرجاع النسخة دي؟', 'Restore this backup?'),
      T('هيتم استبدال كل الاشتراكات والجروبات الحالية باللي في النسخة (', 'All current subscriptions and groups will be replaced by the ones in the backup (') + D.subsText(data.Subs.filter(x => x.Active).length) + ').',
      T('استرجع', 'Restore'), false, () => {
        Store.data.Groups = data.Groups; Store.data.Subs = data.Subs; Store.data.History = data.History;
        C.goHome(); C.changed(); toast(T('تم الاسترجاع ✓', 'Restored ✓'));
      });
  }
}

// ===================================================================== History
function payHead() {
  return h('div.htable', null, h('div.hhead', null, h('span', null, T('الاشتراك', 'Subscription')), h('span', null, T('المبلغ', 'Amount')), h('span', null, T('كان مستحق', 'Was due')), h('span', null, T('اتدفع', 'Paid on'))));
}
function payRow(p) {
  const d = D.parse(p.DueDate), paid = D.parse(p.PaidAt);
  const sub = Store.data.Subs.find(x => x.Id === p.SubId), g = sub ? Store.groupOf(sub) : null;
  return h('div.htable', null, h('div.card.hrow', null,
    h('div', { style: { minWidth: 0 } }, h('div.name-row', null, h('div.ell', { style: { fontWeight: 600, fontSize: '15px' } }, p.Name), gtag(g))),
    h('span', { style: { fontWeight: 600, fontSize: '15px' } }, D.money(p.Amount, p.Currency)),
    h('span.muted', { style: { fontSize: '14.5px' } }, d ? D.short(d) : ''),
    p.Auto ? h('span', null, h('span.chip.auto', null, T('تجديد تلقائي', 'Auto-renewed'))) : h('span', { style: { color: 'var(--soft-text)', fontSize: '14.5px' } }, paid ? D.short(paid) : '')));
}
export class HistoryPage {
  constructor() { this.key = 'history'; }
  build(anim) {
    const body = h('div.page-body');
    const year = new Date().getFullYear();
    const map = new Map();
    for (const p of Store.data.History) { const d = D.parse(p.PaidAt); if (d && d.getFullYear() === year) map.set(p.Currency, (map.get(p.Currency) || 0) + p.Amount); }
    const totals = [...map.entries()].map(([c, v]) => D.money(Math.round(v * 1e8) / 1e8, c));
    body.append(header(null, T('سجل المدفوعات', 'Payment history'), T('إجمالي المدفوع في ', 'Total paid in ') + year + ': ' + (totals.length ? totals.join(' + ') : T('لسه مفيش', 'nothing yet')),
      btn(T('تصدير Excel', 'Export to Excel'), 'primary', () => C.exportExcel({}), 'download')));
    const items = [...Store.data.History].sort((a, b) => (b.PaidAt || '').localeCompare(a.PaidAt || '')).slice(0, 300);
    if (!items.length) { body.append(empty(T('لسه مفيش مدفوعات متسجلة. لما تدوس "تم الدفع" على أي اشتراك هيظهر هنا.', 'No payments recorded yet. When you click "Paid" on a subscription it shows up here.'))); return body; }
    body.append(payHead());
    items.forEach((p, i) => { const r = payRow(p); body.append(anim && i < 30 ? stagger(r, i, 25) : r); });
    return body;
  }
}

// ===================================================================== Search
export class SearchPage {
  constructor(q) { this.q = q || ''; this.key = 'search'; }
  build(anim) {
    const body = h('div.page-body');
    const now = new Date(), toks = Finder.tokens(this.q);
    const groups = Store.data.Groups.filter(g => Finder.group(g, toks)).sort((a, b) => Store.pathOf(a).localeCompare(Store.pathOf(b)));
    const subs = Store.active().filter(s => Finder.sub(s, toks)).sort((a, b) => due(a) - due(b));
    const pays = Store.data.History.filter(p => Finder.pay(p, toks)).sort((a, b) => (b.PaidAt || '').localeCompare(a.PaidAt || ''));
    const total = groups.length + subs.length;
    const parts = [];
    if (subs.length) parts.push(D.subsText(subs.length));
    if (groups.length) parts.push(D.groupsText(groups.length));
    if (pays.length) parts.push(pays.length + T(' في سجل المدفوعات', ' in payment history'));
    body.append(header(T('بحث', 'Search'), '“' + this.q.trim() + '”', parts.length ? parts.join(' • ') : T('مفيش نتايج', 'No results')));
    if (!total && !pays.length) { body.append(empty(T('مفيش حاجة بالاسم ده. جرّب كلمة تانية، أو جزء من الاسم، أو المبلغ.', 'Nothing matches. Try another word, part of a name, or an amount.'))); return body; }
    let i = 0;
    if (groups.length) {
      body.append(h('div.muted2', { style: { fontSize: '15px', fontWeight: 600, marginBottom: '10px' } }, T('الجروبات', 'Groups')));
      const tiles = h('div.tiles');
      for (const g of groups) {
        const gs = Store.subsIn(g, !g.ParentId), kt = D.totals(gs).join(' + ');
        const t = h('div.card.lift.tile', { style: { width: '250px' }, onclick: () => C.openGroup(g.Id) },
          h('div.row', { style: { gap: '9px' } }, h('i.dot', { style: { background: Store.colorOf(g) } }), h('div.t.ell', null, Store.pathOf(g))),
          h('div.s.ell', { style: { marginInlineStart: '19px' } }, D.subsText(gs.length) + (kt ? ' • ' + kt : '')));
        tiles.append(anim ? stagger(t, i++) : t);
      }
      body.append(tiles);
    }
    if (subs.length) {
      body.append(section(T('الاشتراكات', 'Subscriptions')));
      for (const s of subs) { const c = subCard(s, now, true, anim); body.append(anim ? stagger(c, i++) : c); }
    }
    if (pays.length) {
      body.append(h('div.section', { style: { marginTop: subs.length ? '18px' : 0 } }, T('في سجل المدفوعات', 'In payment history')));
      body.append(payHead());
      pays.slice(0, 50).forEach(p => body.append(payRow(p)));
    }
    return body;
  }
}

// ===================================================================== Dialogs
export function payDialog(s, origin) {
  const today = D.dateOnly(new Date());
  let other = false;
  const optToday = h('button.opt.on', { type: 'button' }, T('دفعت النهارده (', 'I paid today (') + D.dayMonth(today) + ')');
  const optOther = h('button.opt', { type: 'button' }, T('دفعت في يوم تاني ونسيت أسجّل', 'I paid on another day and forgot to record it'));
  const date = dateField(D.addDays(today, -1), today, () => upd());
  const dateBox = h('div', { style: { display: 'none', marginBottom: '4px' } }, h('div.muted', { style: { fontSize: '14.5px', margin: '2px 0 8px' } }, T('دفعت يوم كام؟', 'Which day did you pay?')), date);
  const info = h('div.infobox');
  const upd = () => {
    optToday.classList.toggle('on', !other); optOther.classList.toggle('on', other);
    dateBox.style.display = other ? '' : 'none';
    const paid = other ? date.value : today;
    const next = D.nextAfterPay(s, paid);
    if (s.Recurrence === 'once') info.textContent = T('ده دفع لمرة واحدة، فهيتشال من القايمة ويتسجل في سجل المدفوعات.', 'This is a one-time payment, so it will be removed from the list and saved in the history.');
    else if (s.Recurrence === 'days') info.textContent = T('الـ ', 'The ') + s.CycleDays + T(' يوم هتتحسب من يوم الدفع (', ' days are counted from the payment day (') + D.dayMonth(paid) + T(')، فالميعاد الجاي: ', '), so the next due date is: ') + D.pretty(next);
    else info.textContent = T('الميعاد الجاي: ', 'Next due date: ') + D.pretty(next);
  };
  optToday.onclick = () => { other = false; upd(); };
  optOther.onclick = () => { other = true; upd(); dateBox.classList.remove('in'); stagger(dateBox, 0); };
  const ok = btn(T('تأكيد', 'Confirm'), 'green', () => {
    const now = new Date();
    const paid = other ? new Date(date.value.getFullYear(), date.value.getMonth(), date.value.getDate(), now.getHours(), now.getMinutes()) : now;
    C.markPaid(s, paid, origin);
  });
  ok.style.padding = '13px';
  modal([
    h('h2', null, T('تأكيد الدفع', 'Confirm payment')),
    h('div.muted.ell', { style: { margin: '6px 0 18px', fontSize: '15px' } }, h('bdi', null, s.Name), ' • ', h('bdi', null, D.money(s.Amount, s.Currency))),
    optToday, optOther, dateBox, info,
    h('div.btns', null, ok, btn(T('إلغاء', 'Cancel'), 'ghost', () => closeModal())),
  ], { width: 470, defaultBtn: ok });
  upd();
}

// pay several subscriptions in one go (e.g. all servers of one account)
export function bulkPayDialog(list, title) {
  const now = new Date(), today = D.dateOnly(now);
  const subs = list.filter(s => s.Active && !s.AutoRenew).sort((a, b) => due(a) - due(b));
  if (!subs.length) return toast(T('مفيش اشتراكات محتاجة دفع هنا', 'Nothing here needs paying'), true);
  const soon = D.addDays(now, 7);
  const sel = new Set(subs.filter(s => due(s) <= soon).map(s => s.Id));
  if (!sel.size) subs.forEach(s => sel.add(s.Id));
  let other = false;
  const box = h('div.blist');
  const count = h('span');
  const allLink = link('', () => { if (sel.size === subs.length) sel.clear(); else subs.forEach(s => sel.add(s.Id)); paint(); });
  const items = subs.map(s => {
    const g = Store.groupOf(s);
    const el = h('div.bitem', { onclick: () => { sel.has(s.Id) ? sel.delete(s.Id) : sel.add(s.Id); paint(); } },
      h('span.bchk', null, icon('check', 13, 3.2)),
      h('div.nm.ell', null, s.Name, h('small.ell', null, (g && g.ParentId ? g.Name + ' • ' : '') + D.shortStatus(s, now))),
      h('span.am', null, D.money(s.Amount, s.Currency)),
      statusDot(s, now));
    el.dataset.id = s.Id;
    box.append(el);
    return el;
  });
  const optToday = h('button.opt.on', { type: 'button' }, T('دفعتهم النهارده (', 'I paid them today (') + D.dayMonth(today) + ')');
  const optOther = h('button.opt', { type: 'button' }, T('دفعتهم في يوم تاني', 'I paid them on another day'));
  const date = dateField(D.addDays(today, -1), today, () => { });
  const dateBox = h('div', { style: { display: 'none', marginBottom: '10px' } }, date);
  const ok = btn('', 'green', () => {
    const chosen = subs.filter(s => sel.has(s.Id));
    if (!chosen.length) return toast(T('اختار اشتراك واحد على الأقل', 'Choose at least one subscription'), true);
    const t = new Date();
    const paid = other ? new Date(date.value.getFullYear(), date.value.getMonth(), date.value.getDate(), t.getHours(), t.getMinutes()) : t;
    C.markPaidMany(chosen, paid);
  });
  ok.style.padding = '13px';
  const paint = () => {
    items.forEach(el => el.classList.toggle('on', sel.has(el.dataset.id)));
    const chosen = subs.filter(s => sel.has(s.Id));
    count.textContent = T('اخترت ', 'Selected ') + chosen.length + T(' من ', ' of ') + subs.length + (chosen.length ? '  •  ' + D.sumText(chosen) : '');
    allLink.textContent = sel.size === subs.length ? T('شيل الكل', 'Clear all') : T('اختار الكل', 'Select all');
    ok.textContent = chosen.length ? T('تأكيد دفع ', 'Confirm paying ') + chosen.length : T('تأكيد', 'Confirm');
    optToday.classList.toggle('on', !other); optOther.classList.toggle('on', other);
    dateBox.style.display = other ? '' : 'none';
  };
  optToday.onclick = () => { other = false; paint(); };
  optOther.onclick = () => { other = true; paint(); };
  modal([
    h('h2', null, T('دفع أكتر من اشتراك', 'Pay several at once')),
    h('div.muted.ell', { style: { margin: '6px 0 14px', fontSize: '15px' } }, title),
    h('div.bhead', null, count, allLink),
    box,
    optToday, optOther, dateBox,
    h('div.dim', { style: { fontSize: '14.5px', margin: '2px 2px 4px', lineHeight: 1.6 } }, T('كل اشتراك هيتسجل في سجل المدفوعات، وميعاده الجاي هيتحسب لوحده.', 'Each one is saved in the payment history and its next due date is worked out.')),
    h('div.btns', null, ok, btn(T('إلغاء', 'Cancel'), 'ghost', () => closeModal())),
  ], { width: 520, defaultBtn: ok });
  paint();
}
function statusDot(s, now) { const c = D.statusColor(s, now); return h('i.dot', { style: { background: c, width: '9px', height: '9px' } }); }
const payable = list => list.filter(s => s.Active && !s.AutoRenew);

export function confirmDialog(title, text, okText, danger, act) {
  const ok = btn(okText, danger ? 'danger' : 'primary', () => { closeModal(); act(); });
  modal([
    h('h2', null, title),
    h('div', { style: { marginTop: '10px', color: 'var(--muted)', fontSize: '15px', lineHeight: 1.6 } }, text),
    h('div.btns', null, ok, btn(T('إلغاء', 'Cancel'), 'ghost', () => closeModal())),
  ], { width: 440, danger, defaultBtn: ok });
}

export function groupDialog(g, parentId) {
  const isNew = !g;
  const parent = isNew ? Store.g(parentId) : Store.g(g.ParentId);
  const kid = !!parent;
  const title = isNew ? (kid ? T('جروب فرعي جوّه "', 'Sub-group in "') + parent.Name + '"' : T('جروب جديد', 'New group')) : T('تعديل الجروب', 'Edit group');
  const name = h('input.input', { value: isNew ? '' : g.Name, maxlength: 60 });
  let color = isNew ? PAL[Store.tops().length % PAL.length] : g.ColorArgb;
  const content = [h('h2', { style: { marginBottom: '18px' } }, title), h('label.label', null, T('الاسم', 'Name')), name,
    h('div.dim', { style: { fontSize: '14.5px', marginTop: '6px' } }, kid ? T('مثلاً: حساب Hetzner، حساب Contabo', 'e.g. Hetzner account, Contabo account') : T('مثلاً: التليفون، السيرفرات، الاشتراكات', 'e.g. Phone, Servers, Subscriptions'))];
  let cyc = null;
  if (!kid) {
    const sw = h('div.swatches');
    for (const c of PAL) {
      const b = h('button' + (c === color ? '.on' : ''), { type: 'button', onclick: () => { color = c; sw.querySelectorAll('button').forEach(x => x.classList.toggle('on', x === b)); } }, h('i', { style: { background: hex(c) } }));
      sw.append(b);
    }
    cyc = pills([['', T('شهرية', 'Monthly')], ['d28', T('كل 28 يوم (زي خطوط التليفون)', 'Every 28 days (like phone lines)')]], [isNew ? '' : (g.DefaultCycle || '')], false);
    content.push(h('label.label', { style: { marginTop: '18px' } }, T('اللون', 'Color')), sw,
      h('label.label', { style: { marginTop: '18px' } }, T('الاشتراكات الجديدة فيه بتبقى', 'New subscriptions here are')), cyc);
  } else content.push(h('div.muted2', { style: { fontSize: '14.5px', marginTop: '14px' } }, T('الجروب الفرعي بياخد لون ونوع تجديد الجروب الأساسي.', 'A sub-group uses the main group\'s color and renewal type.')));
  const ok = btn(isNew ? T('إنشاء', 'Create') : T('حفظ', 'Save'), 'primary', () => {
    const n = name.value.trim();
    if (!n) { toast(T('اكتب اسم الجروب', 'Enter a group name'), true); return shake(name); }
    let target = g;
    if (isNew) {
      target = newGroup({ Name: n, ParentId: kid ? parent.Id : null, ColorArgb: kid ? parent.ColorArgb : color });
      Store.data.Groups.push(target);
      if (kid) parent.Expanded = true;
    }
    target.Name = n;
    if (!kid) { target.ColorArgb = color; target.DefaultCycle = cyc ? cyc.value || '' : ''; }
    closeModal(); C.changed();
    toast(isNew ? T('اتعمل الجروب "', 'Created group "') + n + '" ✓' : T('اتحفظ ✓', 'Saved ✓'));
  });
  content.push(h('div.btns', null, ok, btn(T('إلغاء', 'Cancel'), 'ghost', () => closeModal())));
  modal(content, { width: 460, defaultBtn: ok });
}

export function groupMenu(g, anchor) {
  const items = [];
  if (!g.ParentId) items.push(menuItem(T('+ جروب فرعي جوّاه', '+ Sub-group inside'), () => C.addGroup(g.Id)));
  items.push(menuItem(T('+ اشتراك جديد هنا', '+ New subscription here'), () => C.addNew(g.Id)));
  if (payable(Store.subsIn(g, true)).length > 1) items.push(menuItem(T('دفع أكتر من اشتراك…', 'Pay several at once…'), () => C.payMany(Store.subsIn(g, true), Store.pathOf(g))));
  items.push(menuItem(T('تصدير Excel…', 'Export to Excel…'), () => C.exportExcel({ gid: g.Id })));
  items.push(menuItem(T('تعديل الجروب', 'Edit group'), () => C.editGroup(g)));
  items.push(menuItem(T('حذف الجروب', 'Delete group'), () => C.deleteGroup(g), 'red'));
  popover(anchor, h('div', null, items), { width: 230 });
}
