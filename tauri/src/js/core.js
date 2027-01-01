// Core logic: language, dates, recurrence, money, data model, storage normalization, search.
// Data format is the same JSON as the Windows v3 app (PascalCase keys, Version 3), so backups move both ways.

// ===================================================================== language
export const L = { en: false };
export const T = (ar, en) => (L.en ? en : ar);

// ===================================================================== palette (ARGB ints, as stored by v3)
export const PAL = [0xFF6C8CFF, 0xFF34D399, 0xFFA78BFA, 0xFFF472B6, 0xFFFB923C, 0xFF22D3EE, 0xFFFBBF24, 0xFF94A3B8].map(x => x | 0);
const PAL_V2 = [0xFF2563EB, 0xFF16A34A, 0xFF7C3AED, 0xFFDB2777, 0xFFEA580C, 0xFF0D9488, 0xFFCA8A04, 0xFF475569].map(x => x | 0);
// stored group colors stay as they were; on screen each one shows as its matching ticket-paper color
const PAPER = { '6C8CFF': '5FA8E6', '34D399': '58C08A', 'A78BFA': 'B79AE8', 'F472B6': 'F08FB0', 'FB923C': 'F59A4C', '22D3EE': '4CC3C7', 'FBBF24': 'DCC75E', '94A3B8': 'A9B5AE' };
export function hex(argb) { const c = ((argb >>> 0) & 0xFFFFFF).toString(16).padStart(6, '0').toUpperCase(); return '#' + (PAPER[c] || c); }

export function uid() {
  try { return crypto.randomUUID().replace(/-/g, ''); }
  catch { return Array.from({ length: 32 }, () => Math.floor(Math.random() * 16).toString(16)).join(''); }
}

// ===================================================================== dates
const MONTHS = ['يناير', 'فبراير', 'مارس', 'أبريل', 'مايو', 'يونيو', 'يوليو', 'أغسطس', 'سبتمبر', 'أكتوبر', 'نوفمبر', 'ديسمبر'];
const DAYS = ['الأحد', 'الاثنين', 'الثلاثاء', 'الأربعاء', 'الخميس', 'الجمعة', 'السبت'];
const MONTHS_EN = ['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December'];
const DAYS_EN = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];
const p2 = n => String(n).padStart(2, '0');

export const REC_CODES = ['once', 'weekly', 'monthly', 'quarterly', 'semiannual', 'yearly', 'days'];
const REC_AR = ['مرة واحدة', 'أسبوعي', 'شهري', 'كل 3 شهور', 'كل 6 شهور', 'سنوي', 'كل كام يوم'];
const REC_EN = ['One time', 'Weekly', 'Monthly', 'Every 3 months', 'Every 6 months', 'Yearly', 'Every few days'];
export const CURRENCIES = ['ليرة', 'دولار', 'يورو', 'بيتكوين'];
const CURRENCIES_EN = ['Lira', 'USD', 'EUR', 'BTC'];
export const BTC = 'بيتكوين';

export const D = {
  parse(s) {
    const m = /^(\d{4})-(\d{2})-(\d{2}) (\d{2}):(\d{2})$/.exec(s || '');
    return m ? new Date(+m[1], +m[2] - 1, +m[3], +m[4], +m[5]) : null;
  },
  str(d) { return `${d.getFullYear()}-${p2(d.getMonth() + 1)}-${p2(d.getDate())} ${p2(d.getHours())}:${p2(d.getMinutes())}`; },
  dayKey(d) { return `${d.getFullYear()}-${p2(d.getMonth() + 1)}-${p2(d.getDate())}`; },
  dateOnly(d) { return new Date(d.getFullYear(), d.getMonth(), d.getDate()); },
  addDays(d, n) { return new Date(d.getFullYear(), d.getMonth(), d.getDate() + n, d.getHours(), d.getMinutes()); },
  addMinutes(d, n) { return new Date(d.getTime() + n * 60000); },
  daysInMonth(y, m) { return new Date(y, m + 1, 0).getDate(); },
  addMonths(d, m) {   // like .NET AddMonths: clamps to month end
    const t = new Date(d.getFullYear(), d.getMonth() + m, 1);
    const day = Math.min(d.getDate(), D.daysInMonth(t.getFullYear(), t.getMonth()));
    return new Date(t.getFullYear(), t.getMonth(), day, d.getHours(), d.getMinutes());
  },
  addMonthsAnchor(d, m, anchor) {
    const t = D.addMonths(d, m);
    const day = Math.min(anchor > 0 ? anchor : d.getDate(), D.daysInMonth(t.getFullYear(), t.getMonth()));
    return new Date(t.getFullYear(), t.getMonth(), day, d.getHours(), d.getMinutes());
  },
  calDays(due, now) { return Math.round((D.dateOnly(due) - D.dateOnly(now)) / 86400000); },

  monthName(m) { return L.en ? MONTHS_EN[m] : MONTHS[m]; },
  monthShort(m) { return L.en ? MONTHS_EN[m].slice(0, 3) : MONTHS[m]; },
  dayName(d) { return L.en ? DAYS_EN[d] : DAYS[d]; },
  dayShort(d) { return L.en ? DAYS_EN[d].slice(0, 3) : DAYS[d]; },
  pretty(d) {
    return L.en ? `${DAYS_EN[d.getDay()]}, ${MONTHS_EN[d.getMonth()]} ${d.getDate()}, ${d.getFullYear()}`
      : `${DAYS[d.getDay()]} ${d.getDate()} ${MONTHS[d.getMonth()]} ${d.getFullYear()}`;
  },
  short(d) {
    return L.en ? `${MONTHS_EN[d.getMonth()].slice(0, 3)} ${d.getDate()}, ${d.getFullYear()}` : `${d.getDate()} ${MONTHS[d.getMonth()]} ${d.getFullYear()}`;
  },
  dayMonth(d) {
    return L.en ? `${DAYS_EN[d.getDay()].slice(0, 3)}, ${MONTHS_EN[d.getMonth()].slice(0, 3)} ${d.getDate()}` : `${DAYS[d.getDay()]} ${d.getDate()} ${MONTHS[d.getMonth()]}`;
  },
  time12(d) {
    let h = d.getHours() % 12; if (h === 0) h = 12;
    return `${h}:${p2(d.getMinutes())}` + (L.en ? (d.getHours() < 12 ? ' AM' : ' PM') : (d.getHours() < 12 ? ' ص' : ' م'));
  },
  hhmm(d) { return `${p2(d.getHours())}:${p2(d.getMinutes())}`; },

  // -------- counted words (Egyptian Arabic plural rules as in v3)
  daysText(n) {
    if (L.en) return n === 1 ? '1 day' : n + ' days';
    if (n === 1) return 'يوم'; if (n === 2) return 'يومين';
    return n >= 3 && n <= 10 ? n + ' أيام' : n + ' يوم';
  },
  subsText(n) {
    if (L.en) return n === 0 ? 'No subscriptions' : n === 1 ? '1 subscription' : n + ' subscriptions';
    if (n === 0) return 'مفيش اشتراكات'; if (n === 1) return 'اشتراك واحد'; if (n === 2) return 'اشتراكين';
    return n >= 3 && n <= 10 ? n + ' اشتراكات' : n + ' اشتراك';
  },
  datesText(n) {
    if (L.en) return n === 1 ? '1 payment' : n + ' payments';
    if (n === 1) return 'ميعاد واحد'; if (n === 2) return 'ميعادين';
    return n >= 3 && n <= 10 ? n + ' مواعيد' : n + ' ميعاد';
  },
  groupsText(n) {
    if (L.en) return n === 1 ? '1 sub-group' : n + ' sub-groups';
    if (n === 1) return 'جروب فرعي واحد'; if (n === 2) return 'جروبين فرعيين';
    return n >= 3 && n <= 10 ? n + ' جروبات فرعية' : n + ' جروب فرعي';
  },

  // -------- money
  normCurrency(c) {
    c = (c || '').trim();
    const u = c.toUpperCase();
    if (c === '$' || u === 'USD') return 'دولار';
    if (c === '€' || u === 'EUR') return 'يورو';
    if (u === 'BTC' || c === '₿') return BTC;
    if (c === '') return CURRENCIES[0];
    if (['ليره', 'ليرة تركية', 'ليره تركيه', '₺'].includes(c) || ['TRY', 'TL', 'LIRA'].includes(u)) return 'ليرة';
    if (['دولار امريكي', 'دولار أمريكي', 'دولارات'].includes(c)) return 'دولار';
    return c;
  },
  curName(c) {
    if (!L.en) return c;
    const i = CURRENCIES.indexOf(c);
    return i >= 0 ? CURRENCIES_EN[i] : c;
  },
  num(a, cur) {
    return Number(a || 0).toLocaleString('en-US', { maximumFractionDigits: cur === BTC ? 8 : 2 });
  },
  money(a, cur) { return D.num(a, cur) + ' ' + D.curName(cur); },
  latin(s) {
    let out = '';
    for (const ch of (s || '').trim()) {
      const c = ch.charCodeAt(0);
      if (c >= 0x660 && c <= 0x669) out += String.fromCharCode(48 + c - 0x660);
      else if (c >= 0x6F0 && c <= 0x6F9) out += String.fromCharCode(48 + c - 0x6F0);
      else if (ch === '٫') out += '.';
      else if (ch === '٬' || ch === ',') { /* thousands separator */ }
      else out += ch;
    }
    return out;
  },
  amount(s) {
    const v = D.latin(s);
    if (!/^\d*\.?\d+$|^\d+\.$/.test(v)) return null;
    const n = parseFloat(v);
    return isFinite(n) && n >= 0 ? n : null;
  },
  time(s) {   // "10", "10:30", "9.15" -> [h, m]
    const v = D.latin(s).replace('.', ':');
    const m = /^(\d{1,2})(?::(\d{2}))?$/.exec(v);
    if (!m) return null;
    const h = +m[1], mi = m[2] ? +m[2] : 0;
    return h < 24 && mi < 60 ? [h, mi] : null;
  },

  // -------- recurrence
  cycleName(s) {
    if (s.Recurrence === 'days') {
      const n = Math.max(1, s.CycleDays);
      if (L.en) return n === 1 ? 'Every day' : 'Every ' + n + ' days';
      return n === 1 ? 'كل يوم' : 'كل ' + D.daysText(n);
    }
    const i = REC_CODES.indexOf(s.Recurrence);
    return i >= 0 ? (L.en ? REC_EN[i] : REC_AR[i]) : s.Recurrence;
  },
  monthlyFactor(s) {
    switch (s.Recurrence) {
      case 'weekly': return 52 / 12;
      case 'monthly': return 1;
      case 'quarterly': return 1 / 3;
      case 'semiannual': return 1 / 6;
      case 'yearly': return 1 / 12;
      case 'days': return 30.44 / Math.max(1, s.CycleDays);
      default: return 0;
    }
  },
  // monthly totals per currency: [{cur, value}]
  totalsRaw(subs) {
    const map = new Map();
    for (const s of subs) {
      if (!s.Active || D.monthlyFactor(s) <= 0) continue;
      map.set(s.Currency, (map.get(s.Currency) || 0) + s.Amount * D.monthlyFactor(s));
    }
    const order = c => { const i = CURRENCIES.indexOf(c); return i < 0 ? 99 : i; };
    return [...map.entries()].sort((a, b) => order(a[0]) - order(b[0]))
      .map(([cur, v]) => ({ cur, value: cur === BTC ? Math.round(v * 1e8) / 1e8 : Math.round(v) }));
  },
  totals(subs) { return D.totalsRaw(subs).map(t => D.money(t.value, t.cur)); },
  totalsText(subs) { const t = D.totals(subs); return t.length ? t.join(' + ') : '0'; },
  sumText(subs) {   // plain sum of amounts per currency (most common first)
    const map = new Map();
    for (const s of subs) { const e = map.get(s.Currency) || { n: 0, v: 0 }; e.n++; e.v += s.Amount; map.set(s.Currency, e); }
    return [...map.entries()].sort((a, b) => b[1].n - a[1].n).map(([c, e]) => D.money(Math.round(e.v * 1e8) / 1e8, c)).join(' + ');
  },

  advance(d, rec, anchor) {
    switch (rec) {
      case 'weekly': return D.addDays(d, 7);
      case 'monthly': return D.addMonthsAnchor(d, 1, anchor);
      case 'quarterly': return D.addMonthsAnchor(d, 3, anchor);
      case 'semiannual': return D.addMonthsAnchor(d, 6, anchor);
      case 'yearly': return D.addMonthsAnchor(d, 12, anchor);
      default: return d;
    }
  },
  // automatic renewal: always from the due date
  advanceAuto(s, due) {
    return s.Recurrence === 'days' ? D.addDays(due, Math.max(1, s.CycleDays)) : D.advance(due, s.Recurrence, s.AnchorDay);
  },
  // manual "paid": day cycles count from the actual payment day, the rest from the due date
  nextAfterPay(s, paid) {
    let due = D.parse(s.NextDue);
    if (s.Recurrence === 'days') {
      const h = due ? due.getHours() : 10, m = due ? due.getMinutes() : 0;
      const p = D.dateOnly(paid);
      return new Date(p.getFullYear(), p.getMonth(), p.getDate() + Math.max(1, s.CycleDays), h, m);
    }
    if (!due) due = paid;
    return D.advance(due, s.Recurrence, s.AnchorDay);
  },
  prevDue(s) {
    const d = D.parse(s.NextDue);
    if (!d) return null;
    switch (s.Recurrence) {
      case 'days': return D.addDays(d, -Math.max(1, s.CycleDays));
      case 'weekly': return D.addDays(d, -7);
      case 'monthly': return D.addMonths(d, -1);
      case 'quarterly': return D.addMonths(d, -3);
      case 'semiannual': return D.addMonths(d, -6);
      case 'yearly': return D.addMonths(d, -12);
      default: return null;
    }
  },
  progress(s, now) {
    const prev = D.prevDue(s), due = D.parse(s.NextDue);
    if (!due) return 0;
    if (!prev || due <= prev) return now >= due ? 1 : 0;
    return Math.max(0, Math.min(1, (now - prev) / (due - prev)));
  },

  // -------- status text
  renewText(due, now) {
    const cal = D.calDays(due, now);
    if (cal >= 2) return T('يتجدد بعد ', 'Renews in ') + D.daysText(cal);
    if (cal === 1) return T('يتجدد بكرة', 'Renews tomorrow');
    return T('يتجدد النهارده', 'Renews today');
  },
  status(due, now) {
    if (due - now <= 0) {
      const late = D.calDays(now, due);
      if (late <= 0) return T('ميعاد الدفع النهارده! (الساعة ', 'Due today! (at ') + D.time12(due) + ')';
      return L.en ? D.daysText(late) + ' overdue!' : 'متأخر ' + D.daysText(late) + ' عن ميعاده!';
    }
    const cal = D.calDays(due, now);
    if (cal === 0) return T('النهارده الساعة ', 'Today at ') + D.time12(due);
    if (cal === 1) return T('بكرة الساعة ', 'Tomorrow at ') + D.time12(due);
    return T('بعد ', 'In ') + D.daysText(cal) + ' — ' + D.dayMonth(due);
  },
  shortStatus(s, now) {
    const due = D.parse(s.NextDue);
    if (s.AutoRenew) return D.renewText(due, now);
    if (due <= now) {
      const late = D.calDays(now, due);
      if (late <= 0) return T('ميعاده النهارده!', 'Due today!');
      return L.en ? D.daysText(late) + ' late' : 'متأخر ' + D.daysText(late);
    }
    const cal = D.calDays(due, now);
    if (cal === 0) return T('النهارده ', 'Today ') + D.time12(due);
    if (cal === 1) return T('بكرة', 'Tomorrow');
    return T('بعد ', 'In ') + D.daysText(cal);
  },
  leftText(s, now) {
    const due = D.parse(s.NextDue);
    if (due <= now) {
      const late = D.calDays(now, due);
      if (late <= 0) return T('ميعاده النهارده', 'Due today');
      return L.en ? D.daysText(late) + ' past due' : 'عدّى ميعاده بـ ' + D.daysText(late);
    }
    const cal = D.calDays(due, now);
    let left = L.en ? (cal === 0 ? 'Hours left' : D.daysText(cal) + ' left') : (cal === 0 ? 'فاضل ساعات' : 'فاضل ' + D.daysText(cal));
    if (s.Recurrence === 'days') left += T(' من ', ' of ') + s.CycleDays;
    return left;
  },
  statusColor(s, now) {
    if (s.AutoRenew) return 'var(--auto)';
    const t = D.parse(s.NextDue) - now;
    if (t <= 0) return 'var(--red)';
    if (t <= 2 * 86400000) return 'var(--orange)';
    if (t <= 7 * 86400000) return 'var(--amber)';
    return 'var(--ok)';
  },
  statusKey(s, now) {
    if (s.AutoRenew) return 'auto';
    const t = D.parse(s.NextDue) - now;
    return t <= 0 ? 'late' : t <= 2 * 86400000 ? 'soon' : t <= 7 * 86400000 ? 'week' : 'ok';
  },
};

// ===================================================================== model factories
export function newGroup(o = {}) {
  return Object.assign({ Id: uid(), Name: '', ColorArgb: PAL[0], ParentId: null, DefaultCycle: '', Expanded: true }, o);
}
export function newSub(o = {}) {
  const d = new Date(); d.setHours(10, 0, 0, 0);
  const due = D.addDays(d, 7);
  return Object.assign({
    Id: uid(), Name: '', Amount: 0, Currency: CURRENCIES[0], Category: '', GroupId: null, AutoRenew: false, Notes: '',
    NextDue: D.str(due), AnchorDay: due.getDate(), Recurrence: 'monthly', CycleDays: 28,
    Reminders: [7, 3, 1, 0], Fired: [], SnoozeUntil: null, LastOverdueNotice: null, Active: true,
  }, o);
}
function newSettings() {
  return { Sound: null, RepeatSound: true, AutoStart: false, InstallAsked: true, TrayHintShown: false, ShowTotals: true, Lang: null, HomeView: null, Theme: 'dark', Zoom: 1 };
}
export function emptyData() { return { Version: 0, Groups: [], Subs: [], History: [], Settings: newSettings() }; }

// ===================================================================== store
export const CURRENT_VERSION = 3;
export const Store = {
  data: emptyData(),
  dir: '',

  // .NET JavaScriptSerializer writes numbers fine, but be defensive about strings / nulls
  normalize(d) {
    const old = d.Version | 0;
    d.Subs = Array.isArray(d.Subs) ? d.Subs : [];
    d.History = Array.isArray(d.History) ? d.History : [];
    d.Groups = Array.isArray(d.Groups) ? d.Groups : [];
    d.Settings = Object.assign(newSettings(), d.Settings || {});
    if (d.Groups.length === 0) {
      ['التليفون', 'نمشي', 'السيرفرات'].forEach((n, i) => d.Groups.push(newGroup({ Name: n, ColorArgb: PAL[i], DefaultCycle: n === 'التليفون' ? 'd28' : '' })));
    }
    const key = n => { n = (n || '').trim(); if (n.startsWith('ال')) n = n.slice(2); return n.slice(0, 4); };
    for (const g of d.Groups) {
      if (!g.Id) g.Id = uid();
      g.Name = g.Name || '';
      g.DefaultCycle = g.DefaultCycle || '';
      g.ColorArgb = (g.ColorArgb | 0) || PAL[0];
      if (g.Expanded === undefined) g.Expanded = true;
      if (old < 3) {
        const i = PAL_V2.indexOf(g.ColorArgb);
        if (i >= 0) g.ColorArgb = PAL[i];
        if (!g.ParentId && g.DefaultCycle === '' && key(g.Name) === key('تليفون')) g.DefaultCycle = 'd28';
      }
    }
    const byId = id => d.Groups.find(x => x.Id === id);
    for (const g of d.Groups) {
      if (!g.ParentId) { g.ParentId = null; continue; }
      const p = byId(g.ParentId);
      if (!p || p === g) { g.ParentId = null; continue; }
      if (p.ParentId) g.ParentId = p.ParentId === g.Id ? null : p.ParentId;   // two levels only
    }
    for (const g of d.Groups) if (g.ParentId) { const p = byId(g.ParentId); if (!p || p.ParentId) g.ParentId = null; }
    for (const s of d.Subs) {
      s.Reminders = Array.isArray(s.Reminders) ? s.Reminders.map(Number) : [];
      s.Fired = Array.isArray(s.Fired) ? s.Fired : [];
      if (!s.Id) s.Id = uid();
      if (!REC_CODES.includes(s.Recurrence)) s.Recurrence = 'monthly';
      s.CycleDays = (s.CycleDays | 0) >= 1 ? s.CycleDays | 0 : 28;
      s.Name = s.Name || ''; s.Category = s.Category || ''; s.Notes = s.Notes || '';
      s.Amount = Number(s.Amount) || 0;
      s.AnchorDay = s.AnchorDay | 0;
      s.Active = s.Active !== false;
      s.AutoRenew = !!s.AutoRenew;
      s.Currency = D.normCurrency(s.Currency);
      if (s.Recurrence === 'once') s.AutoRenew = false;
      if (!D.parse(s.NextDue)) { const n = newSub(); s.NextDue = n.NextDue; }
      if (!s.GroupId || !byId(s.GroupId)) {
        const cat = s.Category.trim();
        let g;
        if (cat) {
          g = d.Groups.find(x => x.Name === cat) || d.Groups.find(x => key(x.Name) === key(cat));
          if (!g) { g = newGroup({ Name: cat, ColorArgb: PAL[d.Groups.length % PAL.length] }); d.Groups.push(g); }
        } else {
          g = d.Groups.find(x => x.Name === 'عام');
          if (!g) { g = newGroup({ Name: 'عام', ColorArgb: PAL[7] }); d.Groups.push(g); }
        }
        s.GroupId = g.Id;
      }
    }
    for (const p of d.History) { p.Currency = D.normCurrency(p.Currency); p.Amount = Number(p.Amount) || 0; }
    d.Version = CURRENT_VERSION;
    return d;
  },

  g(id) { return id ? this.data.Groups.find(g => g.Id === id) || null : null; },
  tops() { return this.data.Groups.filter(g => !g.ParentId); },
  kids(id) { return this.data.Groups.filter(g => g.ParentId === id); },
  top(g) { if (!g || !g.ParentId) return g; return this.g(g.ParentId) || g; },
  colorOf(g) { const t = this.top(g); return hex(t ? t.ColorArgb : PAL[7]); },
  pathOf(g) {
    if (!g) return '';
    const p = g.ParentId ? this.g(g.ParentId) : null;
    return p ? p.Name + ' › ' + g.Name : g.Name;
  },
  groupOf(s) { return this.g(s.GroupId); },
  idsDeep(g) { return [g.Id, ...this.kids(g.Id).map(k => k.Id)]; },
  subsIn(g, deep) {
    if (!g) return [];
    const ids = deep ? this.idsDeep(g) : [g.Id];
    return this.data.Subs.filter(s => s.Active && ids.includes(s.GroupId));
  },
  defaultCycleFor(gid) { const t = this.top(this.g(gid)); return t ? t.DefaultCycle || '' : ''; },
  active() { return this.data.Subs.filter(s => s.Active); },
};

export const due = s => D.parse(s.NextDue);

// ===================================================================== search
export const Finder = {
  // lower-case, drop Arabic diacritics/tatweel, unify alef/yaa/taa-marbuta forms, Arabic digits -> Latin
  norm(s) {
    let out = '';
    for (let ch of (s || '').toLowerCase()) {
      const c = ch.charCodeAt(0);
      if ((c >= 0x64B && c <= 0x652) || c === 0x640 || c === 0x670) continue;
      if ('أإآٱ'.includes(ch)) ch = 'ا';
      else if (ch === 'ة') ch = 'ه';
      else if (ch === 'ى' || ch === 'ئ') ch = 'ي';
      else if (ch === 'ؤ') ch = 'و';
      else if (c >= 0x660 && c <= 0x669) ch = String.fromCharCode(48 + c - 0x660);
      else if (c >= 0x6F0 && c <= 0x6F9) ch = String.fromCharCode(48 + c - 0x6F0);
      else if (ch === '٫') ch = '.';
      out += ch;
    }
    return out;
  },
  tokens(q) { return Finder.norm(q).split(/\s+/).filter(Boolean); },
  all(hay, toks) { return toks.length > 0 && toks.every(t => hay.includes(t)); },
  cur(c) { const i = CURRENCIES.indexOf(c); return c + ' ' + (i >= 0 ? CURRENCIES_EN[i] : ''); },
  amt(v) { return String(v) + ' ' + Number(v).toLocaleString('en-US', { maximumFractionDigits: 8 }); },
  sub(s, toks) {
    const g = Store.groupOf(s);
    const en = L.en; L.en = true; const c1 = D.cycleName(s); L.en = false; const c2 = D.cycleName(s); L.en = en;
    return Finder.all(Finder.norm([s.Name, s.Notes, g ? Store.pathOf(g) : '', Finder.amt(s.Amount), Finder.cur(s.Currency), c1, c2].join(' ')), toks);
  },
  group(g, toks) { return Finder.all(Finder.norm(Store.pathOf(g)), toks); },
  pay(p, toks) { return Finder.all(Finder.norm([p.Name, Finder.amt(p.Amount), Finder.cur(p.Currency)].join(' ')), toks); },
};
