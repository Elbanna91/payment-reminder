// Calendar page and spending chart page.
import { D, T, L, Store, hex, PAL } from './core.js';
import { h, icon, btn, ibtn, pills, segmented, stagger } from './ui.js';
import { C } from './ctx.js';
import { header, empty, subCard, gtag } from './pages.js';

const NS = 'http://www.w3.org/2000/svg';
const sv = (tag, attrs, ...kids) => {
  const e = document.createElementNS(NS, tag);
  for (const k in attrs || {}) e.setAttribute(k, attrs[k]);
  for (const k of kids.flat()) if (k != null) e.append(k);
  return e;
};

// every due date of a subscription between from and to (dates), starting at its next due date
export function occurrences(s, from, to) {
  const out = [];
  let d = D.parse(s.NextDue);
  if (!d || !s.Active) return out;
  for (let i = 0; i < 800 && d <= to; i++) {
    if (d >= from) out.push(d);
    if (s.Recurrence === 'once') break;
    const n = D.advanceAuto(s, d);
    if (!(n > d)) break;
    d = n;
  }
  return out;
}

const monthTitle = d => D.monthName(d.getMonth()) + ' ' + d.getFullYear();
const sumByCur = list => {
  const m = new Map();
  for (const x of list) m.set(x.cur, (m.get(x.cur) || 0) + x.amount);
  return [...m.entries()].sort((a, b) => b[1] - a[1]).map(([c, v]) => D.money(Math.round(v * 1e8) / 1e8, c));
};

// ===================================================================== Calendar
export class CalendarPage {
  constructor() {
    this.key = 'calendar';
    const n = new Date();
    this.month = new Date(n.getFullYear(), n.getMonth(), 1);
    this.sel = D.dayKey(n);
  }
  go(delta) {
    this.month = new Date(this.month.getFullYear(), this.month.getMonth() + delta, 1);
    const n = new Date();
    this.sel = this.month.getFullYear() === n.getFullYear() && this.month.getMonth() === n.getMonth()
      ? D.dayKey(n) : D.dayKey(this.month);
    C.refresh(false);
  }
  build(anim) {
    const now = new Date();
    const m0 = this.month, y = m0.getFullYear(), m = m0.getMonth();
    const from = new Date(y, m, 1), to = new Date(y, m + 1, 0, 23, 59, 59);
    const days = new Map();   // dayKey -> { due: [{s, d}], paid: [history] }
    const day = k => { if (!days.has(k)) days.set(k, { due: [], paid: [] }); return days.get(k); };
    const dueList = [];
    for (const s of Store.active()) for (const d of occurrences(s, from, to)) {
      day(D.dayKey(d)).due.push({ s, d });
      dueList.push({ amount: s.Amount, cur: s.Currency });
    }
    for (const p of Store.data.History) {
      const d = D.parse(p.PaidAt);
      if (d && d >= from && d <= to) day(D.dayKey(d)).paid.push(p);
    }
    const totals = sumByCur(dueList);

    const body = h('div.page-body');
    body.append(header(null, T('التقويم', 'Calendar'),
      totals.length ? T('مستحق في الشهر ده: ', 'Due this month: ') + totals.join(' + ') : T('مفيش مواعيد في الشهر ده', 'Nothing due this month'),
      ibtn('prev', T('الشهر اللي فات', 'Previous month'), () => this.go(-1), 16),
      h('div.mcal-title', null, monthTitle(m0)),
      ibtn('next', T('الشهر الجاي', 'Next month'), () => this.go(1), 16),
      btn(T('النهارده', 'Today'), 'ghost', () => { const n = new Date(); this.month = new Date(n.getFullYear(), n.getMonth(), 1); this.sel = D.dayKey(n); C.refresh(false); })));

    body.append(h('div.legend', null, Store.tops().map(g => gtag(g))));
    // week starts on Saturday in Arabic, Sunday in English
    const first = L.en ? 0 : 6;
    const grid = h('div.mcal');
    for (let i = 0; i < 7; i++) grid.append(h('div.mcal-wd', null, D.dayShort((first + i) % 7)));
    const lead = (from.getDay() - first + 7) % 7;
    for (let i = 0; i < lead; i++) grid.append(h('div.mcal-day.out'));
    const today = D.dayKey(now);
    for (let n = 1; n <= to.getDate(); n++) {
      const d = new Date(y, m, n), k = D.dayKey(d), info = days.get(k);
      const cell = h('div.mcal-day' + (k === today ? '.today' : '') + (k === this.sel ? '.sel' : '') + (d < D.dateOnly(now) ? '.past' : ''),
        { onclick: () => { this.sel = k; C.refresh(false); } },
        h('div.mcal-n', null, n));
      if (info) {
        const items = [...info.due.map(x => ({ name: x.s.Name, path: Store.pathOf(Store.groupOf(x.s)), color: Store.colorOf(Store.groupOf(x.s)), late: x.d < now && !x.s.AutoRenew })),
          ...info.paid.map(p => ({ name: p.Name, paid: true }))];
        items.slice(0, 3).forEach(it => cell.append(h('div.mcal-ev' + (it.paid ? '.paid' : '') + (it.late ? '.late' : ''), { title: it.name + (it.path ? ' — ' + it.path : ''), vars: { '--gc': it.color || 'transparent' } },
          it.paid ? icon('check', 13, 3) : null, h('span', { dir: 'auto' }, it.name))));
        if (items.length > 3) cell.append(h('div.mcal-more', null, T('+ ' + (items.length - 3) + ' كمان', '+ ' + (items.length - 3) + ' more')));
      }
      grid.append(cell);
    }
    body.append(anim ? stagger(grid, 0, 0) : grid);

    // the selected day
    const sd = D.parse(this.sel + ' 00:00') || from;
    const info = days.get(this.sel);
    body.append(h('div.section', { style: { marginTop: '28px' } }, D.dayMonth(sd)));
    if (!info) { body.append(empty(T('مفيش مواعيد في اليوم ده.', 'Nothing on this day.'))); return body; }
    const list = h('div.cards');
    const seen = new Set();
    info.due.forEach(({ s, d }, i) => {
      if (seen.has(s.Id)) return; seen.add(s.Id);
      const isNext = D.dayKey(D.parse(s.NextDue)) === this.sel;
      const c = isNext ? subCard(s, now, true, false)
        : h('div.card.sub.mcal-future', null, h('div.top', null,
          h('div', null, h('div.name.ell', null, s.Name), h('div.chips', null, gtag(Store.groupOf(s)), h('span.dim', { style: { fontSize: '13.5px' } }, T('دورة جاية', 'a later cycle')))),
          h('div.money', null, h('b', null, D.money(s.Amount, s.Currency)), h('span.dim', null, D.time12(d)))));
      list.append(anim ? stagger(c, i, 40) : c);
    });
    info.paid.forEach(p => list.append(h('div.card.sub.mcal-paid', null, h('div.top', null,
      h('div', null, h('div.name.ell', null, p.Name), h('div', { style: { fontSize: '14.5px', marginTop: '4px', color: 'var(--ok)' } }, T('اتدفع ✓', 'Paid ✓') + (p.Auto ? T(' (تلقائي)', ' (auto)') : ''))),
      h('div.money', null, h('b', null, D.money(p.Amount, p.Currency)), h('span.dim', null, D.time12(D.parse(p.PaidAt))))))));
    body.append(list);
    return body;
  }
}

// ===================================================================== Spending chart
export class SpendPage {
  constructor() { this.key = 'spend'; this.mode = 'plan'; this.span = 6; this.cur = null; }
  months() {
    const n = new Date(), out = [];
    for (let i = 0; i < this.span; i++) {
      const k = this.mode === 'paid' ? i - this.span + 1 : i;
      out.push(new Date(n.getFullYear(), n.getMonth() + k, 1));
    }
    return out;
  }
  // rows: { month index, group (top), amount, cur }
  rows(months) {
    const rows = [];
    const idx = d => months.findIndex(m => m.getFullYear() === d.getFullYear() && m.getMonth() === d.getMonth());
    if (this.mode === 'paid') {
      const subs = new Map(Store.data.Subs.map(s => [s.Id, s]));
      for (const p of Store.data.History) {
        const d = D.parse(p.PaidAt); if (!d) continue;
        const i = idx(d); if (i < 0) continue;
        const s = subs.get(p.SubId);
        rows.push({ i, g: s ? Store.top(Store.groupOf(s)) : null, amount: p.Amount, cur: p.Currency });
      }
    } else {
      const from = months[0], last = months[months.length - 1];
      const to = new Date(last.getFullYear(), last.getMonth() + 1, 0, 23, 59, 59);
      for (const s of Store.active()) for (const d of occurrences(s, from, to))
        rows.push({ i: idx(d), g: Store.top(Store.groupOf(s)), amount: s.Amount, cur: s.Currency });
    }
    return rows.filter(r => r.i >= 0);
  }
  build(anim) {
    const body = h('div.page-body');
    const months = this.months();
    const all = this.rows(months);
    const curs = [...new Set(all.map(r => r.cur))].sort((a, b) => all.filter(r => r.cur === b).length - all.filter(r => r.cur === a).length);
    if (!curs.includes(this.cur)) this.cur = curs[0] || null;
    const rows = all.filter(r => r.cur === this.cur);

    body.append(header(null, T('المصروفات', 'Spending'),
      this.mode === 'paid' ? T('اللي دفعته فعلًا كل شهر، من سجل المدفوعات', 'What you actually paid each month, from your payment history')
        : T('اللي هتدفعه كل شهر، محسوب من مواعيد اشتراكاتك', 'What you will pay each month, worked out from your due dates')));

    const ctrl = h('div.chart-ctrl', null,
      segmented([['plan', T('الجاي', 'Coming')], ['paid', T('اللي اتدفع', 'Paid')]], this.mode, v => { this.mode = v; C.refresh(false); }),
      pills([['3', T('3 شهور', '3 months')], ['6', T('6 شهور', '6 months')], ['12', T('سنة', '1 year')]], [String(this.span)], false, v => { if (v) { this.span = +v; C.refresh(false); } }),
      curs.length > 1 ? pills(curs.map(c => [c, D.curName(c)]), [this.cur], false, v => { if (v) { this.cur = v; C.refresh(false); } }) : null);
    body.append(ctrl);

    if (!rows.length) {
      body.append(empty(this.mode === 'paid'
        ? T('لسه مفيش مدفوعات متسجلة في الفترة دي. كل ما تدوس "تم الدفع" الرسم هيكبر.', 'No payments recorded in this period yet. Every time you click "Paid" the chart grows.')
        : T('مفيش مواعيد في الفترة دي.', 'Nothing due in this period.')));
      return body;
    }

    // group totals, biggest first; groups beyond 7 fold into "other"
    const gsum = new Map();
    for (const r of rows) { const id = r.g ? r.g.Id : ''; gsum.set(id, (gsum.get(id) || 0) + r.amount); }
    let order = [...gsum.entries()].sort((a, b) => b[1] - a[1]).map(([id]) => id);
    const keep = new Set(order.slice(0, order.length > 8 ? 7 : 8));
    const keyOf = r => { const id = r.g ? r.g.Id : ''; return keep.has(id) ? id : '*'; };
    if (order.length > 8) order = [...order.slice(0, 7), '*'];
    const gname = id => id === '*' ? T('باقي الجروبات', 'Other groups') : id === '' ? T('من غير جروب', 'No group') : (Store.g(id) || {}).Name || '?';
    const gcolor = id => id === '*' || id === '' ? '#A9B5AE' : hex((Store.g(id) || {}).ColorArgb || PAL[7]);

    const cols = months.map(() => new Map());
    for (const r of rows) { const k = keyOf(r); cols[r.i].set(k, (cols[r.i].get(k) || 0) + r.amount); }
    const colTotal = cols.map(c => [...c.values()].reduce((a, b) => a + b, 0));
    body.append(this.chart(months, cols, colTotal, order, gname, gcolor));

    // legend + table in one: who takes how much
    const total = colTotal.reduce((a, b) => a + b, 0);
    const tbl = h('div.card.chart-legend');
    tbl.append(h('div.lg-row.lg-head', null, h('span', null, T('الجروب', 'Group')), h('span', null, T('الإجمالي', 'Total')), h('span', null, T('في الشهر', 'Per month')), h('span', null, T('النسبة', 'Share'))));
    for (const id of order) {
      const v = [...cols].reduce((a, c) => a + (c.get(id) || 0), 0);
      if (!v) continue;
      tbl.append(h('div.lg-row', null,
        h('span.lg-name', null, h('i', { style: { background: gcolor(id) } }), gname(id)),
        h('b', null, D.money(Math.round(v * 100) / 100, this.cur)),
        h('span.dim', null, D.money(Math.round(v / months.length * 100) / 100, this.cur)),
        h('span.dim', null, Math.round(v / total * 100) + '%')));
    }
    tbl.append(h('div.lg-row.lg-foot', null, h('span', null, T('المجموع', 'Total')), h('b', null, D.money(Math.round(total * 100) / 100, this.cur)),
      h('span.dim', null, D.money(Math.round(total / months.length * 100) / 100, this.cur)), h('span')));
    body.append(anim ? stagger(tbl, 1, 80) : tbl);
    return body;
  }
  chart(months, cols, colTotal, order, gname, gcolor) {
    const W = 960, H = 300, padT = 16, padB = 34, padS = 64;
    const rtl = !L.en;
    const max = Math.max(...colTotal) || 1;
    // nice axis steps
    const raw = max / 4, mag = Math.pow(10, Math.floor(Math.log10(raw))), stepN = [1, 2, 2.5, 5, 10].find(x => x * mag >= raw) * mag;
    const top = Math.ceil(max / stepN) * stepN;
    const plotW = W - padS - 16, plotH = H - padT - padB;
    const y = v => padT + plotH - (v / top) * plotH;
    const slot = plotW / months.length, bw = Math.min(46, slot * 0.56);
    const x0 = i => { const j = rtl ? months.length - 1 - i : i; return (rtl ? 16 : padS) + j * slot + (slot - bw) / 2; };
    const axisX = rtl ? W - padS + 10 : padS - 10;
    const svg = sv('svg', { viewBox: `0 0 ${W} ${H}`, class: 'chart-svg', role: 'img' });
    const fmt = v => D.num(v >= 1000 ? Math.round(v) : Math.round(v * 100) / 100, this.cur);
    for (let v = 0; v <= top + 1e-9; v += stepN) {
      svg.append(sv('line', { x1: rtl ? 16 : padS, x2: rtl ? W - padS : W - 16, y1: y(v), y2: y(v), class: v === 0 ? 'ax-base' : 'ax-grid' }));
      svg.append(sv('text', { x: axisX, y: y(v) + 4, 'text-anchor': rtl ? 'start' : 'end', class: 'ax-t' }, fmt(v)));
    }
    const now = new Date();
    months.forEach((m, i) => {
      const cx = x0(i) + bw / 2;
      const cur = m.getFullYear() === now.getFullYear() && m.getMonth() === now.getMonth();
      svg.append(sv('text', { x: cx, y: H - 10, 'text-anchor': 'middle', class: 'ax-t' + (cur ? ' ax-now' : '') },
        D.monthShort(m.getMonth()) + (m.getMonth() === 0 || i === 0 ? ' ' + String(m.getFullYear()).slice(2) : '')));
      // stacked segments, biggest group at the bottom, 2px gap between them
      let acc = 0;
      const segs = order.filter(id => cols[i].get(id));
      segs.forEach((id, j) => {
        const v = cols[i].get(id);
        const yt = y(acc + v), yb = y(acc);
        const hgt = Math.max(0, yb - yt - (j > 0 ? 2 : 0));
        const last = j === segs.length - 1, r = Math.min(4, hgt / 2, bw / 2);
        const xx = x0(i), yy = yt, bot = yt + hgt;
        const d = last
          ? `M${xx},${bot} V${yy + r} Q${xx},${yy} ${xx + r},${yy} H${xx + bw - r} Q${xx + bw},${yy} ${xx + bw},${yy + r} V${bot} Z`
          : `M${xx},${bot} V${yy} H${xx + bw} V${bot} Z`;
        svg.append(sv('path', { d, fill: gcolor(id), class: 'bar-seg' }));
        acc += v;
      });
      if (colTotal[i]) svg.append(sv('text', { x: cx, y: y(colTotal[i]) - 7, 'text-anchor': 'middle', class: 'ax-v' }, fmt(colTotal[i])));
      // a hit area the full height of the column, for the tooltip
      const hit = sv('rect', { x: x0(i) - (slot - bw) / 2, y: padT, width: slot, height: plotH, class: 'bar-hit', 'data-i': i });
      svg.append(hit);
    });

    const wrap = h('div.card.chart-card');
    const tip = h('div.chart-tip');
    wrap.append(svg, tip);
    svg.addEventListener('mousemove', e => {
      const t = e.target.closest('.bar-hit');
      svg.querySelectorAll('.bar-hit.on').forEach(x => x !== t && x.classList.remove('on'));
      if (!t) { tip.classList.remove('on'); return; }
      t.classList.add('on');
      const i = +t.dataset.i, m = months[i];
      tip.replaceChildren(h('div.tip-h', null, monthTitle(m)),
        ...order.filter(id => cols[i].get(id)).reverse().map(id => h('div.tip-r', null, h('i', { style: { background: gcolor(id) } }), h('span', null, gname(id)), h('b', null, fmt(cols[i].get(id))))),
        h('div.tip-r.tip-t', null, h('span', null, T('المجموع', 'Total')), h('b', null, D.money(Math.round(colTotal[i] * 100) / 100, this.cur))));
      const box = wrap.getBoundingClientRect();
      tip.classList.add('on');
      let left = e.clientX - box.left + 14;
      if (left + tip.offsetWidth > box.width - 8) left = e.clientX - box.left - tip.offsetWidth - 14;
      tip.style.left = Math.max(8, left) + 'px';
      tip.style.top = Math.max(8, e.clientY - box.top - tip.offsetHeight / 2) + 'px';
    });
    svg.addEventListener('mouseleave', () => { tip.classList.remove('on'); svg.querySelectorAll('.bar-hit.on').forEach(x => x.classList.remove('on')); });
    return wrap;
  }
}
