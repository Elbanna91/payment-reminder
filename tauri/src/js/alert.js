// Alert popup window: shows cards sent by the main window and sends button clicks back.
import { renderAlerts, ALERT_CSS } from './alertview.js';
import { listen, emit, native } from './backend.js';

const style = document.createElement('style');
style.textContent = ALERT_CSS;
document.head.append(style);
const stack = document.getElementById('stack');

function fit() {
  const h = Math.ceil(stack.scrollHeight) + 4;
  if (stack.children.length) native.alertsShow(h);
}
new ResizeObserver(fit).observe(stack);

listen('alerts:data', p => {
  document.documentElement.dir = p.lang === 'en' ? 'ltr' : 'rtl';
  renderAlerts(stack, p.items, (id, action, mins) => emit('alerts:action', { id, action, mins }));
  if (!p.items.length) setTimeout(() => { if (!stack.querySelector('.al-card:not(.bye)')) native.alertsHide(); }, 320);
  else fit();
});
emit('alerts:ready', {});
