// HSN logo. Letters are drawn, not typed, so they look the same on every computer.
// The bridge between two stems is always the same S-curve: it is the H's bar, the S's spine and the N's diagonal.
const INK = '#10292A', PAPER = '#FFD23F';
const svg = (vb, label, inner) => {
  const d = document.createElement('div');
  d.innerHTML = `<svg xmlns="http://www.w3.org/2000/svg" viewBox="${vb}" role="img" aria-label="${label}">${inner}</svg>`;
  return d.firstChild;
};
// full logo: three tear-off stubs, one letter each
export const logo = () => svg('0 0 186 64', 'HSN',
  `<path fill="${PAPER}" d="M7,0 H55 a7,7 0 0 0 14,0 H117 a7,7 0 0 0 14,0 H179 a7,7 0 0 1 7,7 V57 a7,7 0 0 1 -7,7 H131 a7,7 0 0 0 -14,0 H69 a7,7 0 0 0 -14,0 H7 a7,7 0 0 1 -7,-7 V7 a7,7 0 0 1 7,-7 Z"/>
  <path fill="none" stroke="${INK}" stroke-width="2" stroke-dasharray="3 4" opacity=".55" d="M62,13 V52 M124,13 V52"/>
  <path fill="none" stroke="${INK}" stroke-width="9.5" d="M19,13 V51 M43,13 V51 M19,32 H43 M106,21.5 C103,15.5 98,14.5 93,14.5 C86,14.5 81.5,18 81.5,23 C81.5,34 106,29 106,41 C106,46.5 101,49.5 94,49.5 C87.500,49.5 82.500,47.5 80,42 M143,13 V51 M167,13 V51 M143,20 C143,35 167,29 167,44"/>`);
// short mark for the app icon and tray: H, S and N in one sign
export const MARK = `<path fill="${PAPER}" d="M10,0 H54 a10,10 0 0 1 10,10 V25 a7,7 0 0 0 0,14 V54 a10,10 0 0 1 -10,10 H10 a10,10 0 0 1 -10,-10 V39 a7,7 0 0 0 0,-14 V10 a10,10 0 0 1 10,-10 Z"/>
  <path fill="none" stroke="${INK}" stroke-width="10" d="M20,12 V52 M44,12 V52 M20,19 C20,37 44,27 44,45"/>`;
