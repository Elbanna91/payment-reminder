// Alert sounds. Built-in tones are synthesized (no audio files to ship, same on Windows and Ubuntu);
// a custom sound file (wav/mp3/ogg) can also be chosen.
import { native, isApp } from './backend.js';
import { T } from './core.js';

let ctx = null, loopTimer = null, stopTimer = null, fileAudio = null, fileUrl = null;

function ac() {
  if (!ctx) ctx = new (window.AudioContext || window.webkitAudioContext)();
  if (ctx.state === 'suspended') ctx.resume();
  return ctx;
}

function tone(c, t0, freq, dur, { type = 'sine', gain = 0.22, attack = 0.008, partials = [] } = {}) {
  const out = c.createGain();
  out.gain.setValueAtTime(0.0001, t0);
  out.gain.exponentialRampToValueAtTime(gain, t0 + attack);
  out.gain.exponentialRampToValueAtTime(0.0001, t0 + dur);
  out.connect(c.destination);
  for (const [mult, g] of [[1, 1], ...partials]) {
    const o = c.createOscillator(), og = c.createGain();
    o.type = type; o.frequency.setValueAtTime(freq * mult, t0);
    og.gain.value = g;
    o.connect(og); og.connect(out);
    o.start(t0); o.stop(t0 + dur + 0.05);
  }
}

// each returns its length in seconds
const SYNTH = {
  chime(c, t) {
    const bell = { partials: [[2, 0.35], [3.01, 0.15]] };
    tone(c, t, 784, 1.1, bell); tone(c, t + 0.22, 1047, 1.3, bell); tone(c, t + 0.44, 1319, 1.6, bell);
    return 2.2;
  },
  bell(c, t) {
    const b = { partials: [[2.76, 0.4], [5.4, 0.2], [8.93, 0.08]], gain: 0.25 };
    tone(c, t, 660, 2.0, b); tone(c, t + 0.9, 660, 2.0, b);
    return 2.6;
  },
  digital(c, t) {
    for (let i = 0; i < 4; i++) tone(c, t + i * 0.16, 1760, 0.1, { type: 'square', gain: 0.07, attack: 0.004 });
    for (let i = 0; i < 4; i++) tone(c, t + 0.9 + i * 0.16, 1760, 0.1, { type: 'square', gain: 0.07, attack: 0.004 });
    return 1.9;
  },
  soft(c, t) {
    const m = { partials: [[4, 0.12]], gain: 0.28 };
    [523, 659, 784, 659].forEach((f, i) => tone(c, t + i * 0.18, f, 0.55, m));
    return 1.6;
  },
  alarm(c, t) {
    for (let i = 0; i < 6; i++) tone(c, t + i * 0.25, i % 2 ? 880 : 1175, 0.2, { type: 'triangle', gain: 0.18 });
    return 1.8;
  },
};

export const SOUNDS = () => [
  ['synth:chime', T('رنّة هادية', 'Chime')],
  ['synth:bell', T('جرس', 'Bell')],
  ['synth:soft', T('نغمة ناعمة', 'Soft melody')],
  ['synth:digital', T('ساعة ديجيتال', 'Digital watch')],
  ['synth:alarm', T('منبّه', 'Alarm')],
];

export function isSynth(v) { return !v || v.startsWith('synth:'); }

export function stop() {
  clearTimeout(loopTimer); clearTimeout(stopTimer); loopTimer = stopTimer = null;
  if (fileAudio) { fileAudio.pause(); fileAudio = null; }
}

async function fileSrc(path) {
  if (!isApp) return null;
  const buf = await native.readBytes(path);
  if (fileUrl) URL.revokeObjectURL(fileUrl);
  fileUrl = URL.createObjectURL(new Blob([buf]));
  return fileUrl;
}

// loop = keep repeating (up to a minute) until stop()
export async function play(value, loop) {
  stop();
  if (!isSynth(value)) {
    try {
      const src = await fileSrc(value);
      if (src) {
        fileAudio = new Audio(src);
        fileAudio.loop = !!loop;
        await fileAudio.play();
        if (loop) stopTimer = setTimeout(stop, 60000);
        return;
      }
    } catch (e) { console.warn('sound file failed, using chime', e); }
    value = 'synth:chime';
  }
  const fn = SYNTH[(value || 'synth:chime').slice(6)] || SYNTH.chime;
  const c = ac();
  const once = () => {
    const len = fn(c, c.currentTime + 0.05);
    if (loop) loopTimer = setTimeout(once, (len + 0.9) * 1000);
  };
  once();
  if (loop) stopTimer = setTimeout(stop, 60000);
}

// warm the audio context on the first click so later alerts are allowed to play
window.addEventListener('pointerdown', () => { try { ac(); } catch { } }, { once: true });
