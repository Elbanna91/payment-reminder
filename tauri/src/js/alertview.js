// Alert cards (rendered in the always-on-top alert window, or inside the page in browser preview).
import { h, icon, btn, ibtn } from './ui.js';

// items: [{ id, info?, head, color, path, name, line, status, auto, labels:{...} }]
export function renderAlerts(root, items, act) {
  const keep = new Set(items.map(i => i.id));
  for (const el of [...root.children]) {
    if (!keep.has(el.dataset.id) && !el.classList.contains('bye')) {
      el.classList.add('bye');
      setTimeout(() => el.remove(), 320);
    }
  }
  for (const it of items) {
    const old = root.querySelector(`[data-id="${CSS.escape(it.id)}"]:not(.bye)`);
    const card = it.info ? infoCard(it, act) : alertCard(it, act);
    if (old) { card.classList.add('still'); old.replaceWith(card); }
    else root.append(card);
  }
}

function alertCard(it, act) {
  const L = it.labels;
  const buttons = h('div.al-btns');
  const main = () => {
    buttons.innerHTML = '';
    buttons.append(
      it.auto ? btn(L.ok, 'primary small', () => act(it.id, 'close')) : btn(L.paid, 'green small', () => act(it.id, 'paid')),
      btn(L.later, 'ghost small', snooze),
      btn(L.open, 'ghost small', () => act(it.id, 'open')));
  };
  const snooze = () => {
    buttons.innerHTML = '';
    buttons.append(h('span.al-muted', null, L.remind));
    for (const [label, mins] of L.snooze) buttons.append(btn(label, 'ghost small', () => act(it.id, 'snooze', mins)));
    buttons.classList.remove('in'); void buttons.offsetWidth; buttons.classList.add('in');
  };
  main();
  return h('div.al-card', { 'data-id': it.id, vars: { '--c': it.color } },
    h('div.al-top', null,
      h('div.al-bell', null, icon('bell', 16, 2)),
      h('div.al-head', null, h('b', null, it.head), it.path ? h('span', null, '   •   ' + it.path) : null),
      ibtn('close', L.close, () => act(it.id, 'close'), 14, 'sm')),
    h('div.al-name', null, it.name),
    h('div.al-line', null, it.line),
    h('div.al-status', null, it.status),
    buttons);
}

function infoCard(it, act) {
  return h('div.al-card.info', { 'data-id': it.id, vars: { '--c': '#7DA2FF' } },
    h('div.al-top', null,
      h('div.al-bell', null, icon('clock', 16, 2)),
      h('div.al-head', null, h('b', null, it.head)),
      ibtn('close', it.labels.close, () => act(it.id, 'close'), 14, 'sm')),
    h('div.al-line', { style: { marginTop: '10px', lineHeight: 1.6 } }, it.text));
}

export const ALERT_CSS = `
.al-stack { display: flex; flex-direction: column; justify-content: flex-end; gap: 0; padding: 6px 0; }
.al-card { margin: 8px 14px; background: var(--modal); border: 1px solid color-mix(in srgb, var(--c) 55%, transparent); border-radius: 18px; padding: 16px 20px 18px;
  box-shadow: 0 14px 40px #000000AA, 0 0 0 1px #00000033; animation: alIn .6s var(--spring) both; position: relative; overflow: hidden; }
.al-card::before { content: ""; position: absolute; inset-inline-start: 0; top: 0; bottom: 0; width: 4px; background: var(--c); }
.al-card.still { animation: none; }
.al-card.bye { animation: alOut .3s ease both; }
@keyframes alIn { from { opacity: 0; transform: translateX(calc(var(--dirx, 1) * -70px)) scale(.96); } }
@keyframes alOut { to { opacity: 0; transform: translateX(calc(var(--dirx, 1) * -50px)); } }
[dir=ltr] .al-card { --dirx: -1; }
[dir=rtl] .al-card { --dirx: 1; }
.al-top { display: flex; align-items: center; gap: 10px; }
.al-bell { width: 30px; height: 30px; border-radius: 9px; display: grid; place-items: center; color: var(--c); background: color-mix(in srgb, var(--c) 18%, transparent); animation: ring 1.6s ease .5s 2; flex: none; }
@keyframes ring { 0%, 100% { transform: rotate(0); } 10%, 30%, 50% { transform: rotate(-14deg); } 20%, 40% { transform: rotate(14deg); } 60% { transform: rotate(0); } }
.al-head { flex: 1; min-width: 0; font-size: 13.5px; color: var(--muted); white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
.al-head b { color: var(--c); font-weight: 600; }
.al-name { font-size: 20px; font-weight: 700; margin: 12px 0 2px; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
.al-line { color: var(--muted); font-size: 13.5px; }
.al-status { color: var(--c); font-weight: 600; font-size: 14px; margin: 6px 0 14px; }
.al-btns { display: flex; flex-wrap: wrap; gap: 8px; align-items: center; }
.al-btns.in { animation: fadeUp .35s var(--ease) both; }
.al-muted { color: var(--muted); font-size: 13px; margin-inline-end: 2px; }
`;
