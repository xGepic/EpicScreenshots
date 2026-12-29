// EpicScreenshots website: what the page shows at each point of the scroll. The 3D scene (scene.js) asks `frame` for it once per frame.
import { WIN, PAGE, CHAT, REGION, canvas, drawWall, drawBrowser, drawChat, drawFlat, makeCapture } from './screen.js';

const $ = (s, r = document) => r.querySelector(s), $$ = (s, r = document) => [...r.querySelectorAll(s)];
const html = document.documentElement;
const clamp = v => Math.min(1, Math.max(0, v));
const sstep = (a, b, x) => { x = clamp((x - a) / (b - a)); return x * x * (3 - 2 * x); };

const TOOLS = [['box', 'Highlight Box'], ['arrow', 'Arrow'], ['text', 'Text Box'], ['number', 'Number'], ['spotlight', 'Spotlight'], ['blur', 'Blur Box']];
const TITLE = { de: 'EpicScreenshots: eine Taste, ein Bereich, ein Bild', en: 'EpicScreenshots: one key, one region, one picture' };
const [RX, RY, RW, RH] = REGION;
const S = innerWidth < 760 ? 1 : 2;   // the Capture's pixels per screen pixel: it is shown larger than it was cut

// What the scroll makes of the two scenes. `h` and `e` run from 0 to 1 through the frozen screen and the Editor.
export function scenes(h, e) {
  const k = clamp((e - .05) / .9) * 7, a = {};
  TOOLS.forEach(([id], j) => a[id] = clamp((k - j) / .75));
  return {
    pressed: h > .07 && h < .16, frozen: h >= .11,
    dim: h < .11 ? 0 : .12 + .43 * clamp((h - .26) / .06),   // everything outside the Region goes dark once the drag starts
    hover: h >= .11 && h < .26,                                 // the Window Area under the crosshair is outlined
    t: clamp((h - .28) / .32),                                  // how far the Region is dragged
    lift: sstep(.66, .96, h),                                   // the Capture leaves the screen
    step: h < .2 ? 0 : h < .62 ? 1 : 2,
    a, tool: Math.min(5, Math.floor(k)), row: Math.min(6, Math.floor(k)), flat: clamp((k - 6) / .75),
    count: (a.box > 0) + (a.arrow > 0) + (a.text > 0) + (a.number > 0) + (a.number > .5) + (a.spotlight > 0) + (a.blur > 0) + (a.blur > .5)
  };
}

// The layers of the frozen screen, each on a canvas of its own, and the Capture's two.
const layer = ([x, y, w, h]) => { const [c, cx] = canvas(w, h); cx.translate(-x, -y); return { c, x: cx }; };
const layers = { wall: layer([0, 0, 1920, 1080]), browser: layer(WIN), chat: layer(CHAT) };
drawWall(layers.wall.x);
const [baseC, baseX] = canvas(RW, RH, S), [overC, overX] = canvas(RW, RH, S);
export const ver = { base: 0, over: 0, chat: 0, browser: 0 };   // counts each repaint, so the scene knows which texture to send again
let cap, dots = 0, keys = {}, frozen = false;

function paintChat() {
  layers.chat.x.clearRect(...CHAT); drawChat(layers.chat.x, html.lang === 'de', dots); ver.chat++;
}

function paint() {
  const de = html.lang === 'de';
  layers.browser.x.clearRect(...WIN); drawBrowser(layers.browser.x, de); ver.browser++;
  paintChat();
  cap = makeCapture(de, S);
  drawFlat($('.screen .flat').getContext('2d'), de, html.classList.contains('gl'));   // under the 3D scene: the scroll's start, so nothing changes when it takes over
  // without the 3D scene the page shows the finished Capture
  const all = scenes(1, 1).a;
  cap.base(baseX, all); cap.over(overX, all);
  for (const c of $$('[data-shot]')) { c.width = RW * S; c.height = RH * S; const x = c.getContext('2d'); x.drawImage(baseC, 0, 0); x.drawImage(overC, 0, 0); }
  keys = {};
}

const pins = Object.fromEntries($$('[data-pin]').map(el => [el.dataset.pin, el]));
// How far a scene is scrolled through: its stage stays put while the scene passes behind it.
const progress = el => { const r = el.getBoundingClientRect(), s = el.firstElementChild.getBoundingClientRect(); return clamp((s.top - r.top) / (r.height - s.height || 1)); };
const hud = $('#hud'), screenEl = $('[data-screen]'), app = $('.app'), statusHero = $('[data-status="hero"]'), statusEditor = $('[data-status="editor"]');
const once = (key, value, fn) => { if (keys[key] !== value) { keys[key] = value; fn(); } };   // touches the page only when something changed
const size = (w, h) => `<b>${Math.round(w)} × ${Math.round(h)}</b>`;
const pct = (v, of) => v / of * 100 + '%';
let sh, se;

// One frame: reads the scroll, updates the page's texts and markers, repaints the Capture if its Annotations moved on.
export function frame(dt, fixed) {
  const h = fixed ? fixed[0] : progress(pins.hero), e = fixed ? fixed[1] : progress(pins.editor), ease = 1 - Math.exp(-dt * 10);
  sh = sh === undefined || fixed ? h : sh + (h - sh) * ease; se = se === undefined || fixed ? e : se + (e - se) * ease;   // a wheel's steps become a glide
  const s = scenes(sh, se), { a } = s;

  once('hero', `${s.step}${s.pressed}`, () => {
    $$('[data-steps="hero"] li').forEach((li, i) => li.classList.toggle('on', i === s.step));
    for (const k of $$('[data-cap]')) k.classList.toggle('down', s.pressed);
  });
  frozen = s.frozen;
  const status = !s.frozen ? `${size(1920, 1080)} px · <i>live</i>`
    : s.t === 0 ? `${size(1920, 1080)} px · <i>frozen</i> · Window Area ${size(PAGE[2], PAGE[3])}`
    : s.t < 1 ? `<i>Region</i> ${size(RW * s.t, RH * s.t)} px` : `<i>Capture</i> ${size(RW, RH)} px`;
  once('status', status, () => statusHero.innerHTML = status);

  // the crosshair: it rests on the page, moves to the Region's corner, then draws the Region
  const on = s.frozen && sh < .64;
  hud.classList.toggle('on', on);
  if (on) {
    const r = screenEl.getBoundingClientRect(), m = sstep(.2, .28, sh);
    const x = s.t > 0 ? RX + RW * s.t : 760 + (RX - 760) * m, y = s.t > 0 ? RY + RH * s.t : 560 + (RY - 560) * m;
    hud.style.cssText = `left:${r.left}px;top:${r.top}px;width:${r.width}px;height:${r.height}px;--x:${pct(x, 1920)};--y:${pct(y, 1080)};` +
      `--fx:${pct(PAGE[0], 1920)};--fy:${pct(PAGE[1], 1080)};--fw:${pct(PAGE[2], 1920)};--fh:${pct(PAGE[3], 1080)}`;
    hud.children[0].hidden = !s.hover; hud.children[3].hidden = s.t === 0;
    hud.children[3].textContent = `${Math.round(RW * s.t)} × ${Math.round(RH * s.t)}`;
  }

  once('editor', `${s.tool}${s.row}${s.count}${s.flat > 0}${s.flat === 1}`, () => {
    const [id, name] = TOOLS[s.tool];
    for (const t of $$('.tool')) t.classList.toggle('on', t.dataset.tool === id);
    for (const g of $$('[data-for]')) g.hidden = !g.dataset.for.split(' ').includes(id);
    $$('[data-steps="editor"] li').forEach((li, i) => li.classList.toggle('on', i === s.row));
    $('[data-copy]').classList.toggle('down', s.flat > 0 && s.flat < 1);
    statusEditor.innerHTML = s.flat === 1 ? `<i>Copied</i> ${size(RW, RH)}`
      : `${size(RW, RH)} px · <b>100%</b> · <b>${s.count}</b> annotation${s.count === 1 ? '' : 's'} · <i>${name}</i>`;
  });
  const q = v => Math.round(v * 60);
  once('base', `${q(a.spotlight)},${q(a.blur)}`, () => { cap.base(baseX, a); ver.base++; });
  once('over', `${q(a.box)},${q(a.arrow)},${q(a.text)},${q(a.number)}`, () => { cap.over(overX, a); ver.over++; });
  return { ...s, e: se, marks: a.box > 0 };
}

function setLang(l) {
  html.lang = l;
  try { localStorage.lang = l; } catch { /* private mode: the choice lasts for this visit */ }
  for (const b of $$('.lang button')) b.setAttribute('aria-pressed', b.dataset.lang === l);
  document.title = TITLE[l];
  app.setAttribute('role', 'img');
  app.setAttribute('aria-label', l === 'de' ? 'Der Editor von EpicScreenshots: sechs Werkzeuge, die Aufnahme und die Statuszeile' : 'The EpicScreenshots editor: six tools, the capture and the status line');
  paint();
  if (!html.classList.contains('gl')) frame(0, [1, .9]);
}
addEventListener('click', e => { const b = e.target.closest('[data-lang]'); if (b) setLang(b.dataset.lang); });

// Self-check of the scroll's stations, local only.
if (location.hostname === 'localhost') {
  console.assert(!scenes(0, 0).frozen && scenes(.12, 0).frozen, 'the key press freezes the screen');
  console.assert(scenes(.28, 0).t === 0 && scenes(.61, 0).t === 1, 'the drag runs from 28 % to 60 % of the first scene');
  console.assert(scenes(1, 0).count === 0 && scenes(1, .82).count === 8, 'six tools leave eight Annotations');
  console.assert(scenes(1, .82).flat === 0 && scenes(1, 1).flat === 1, 'Copy comes after the last tool');
}

// The texts on the canvases need the page's font, so the first painting waits for it.
document.fonts.load('600 18px "Mona Sans"').catch(() => {}).then(() => {
  setLang(html.lang === 'de' ? 'de' : 'en');
  // The 3D scene, where boot.js has chosen it; otherwise the still pictures stay.
  if (!html.classList.contains('gl')) return;
  frame(0, [0, 0]);   // the first step and the status line are there before the scene is
  import('./scene.js').then(m => {
    try { m.start({ canvas: $('#gl'), layers, shot: { base: baseC, over: overC }, ver, slots: $$('[data-slot]'), screenEl, frame }); requestAnimationFrame(() => html.classList.add('lit')); }   // "lit": the 3D pictures are drawn and take over from the still ones
    catch (err) { html.classList.remove('gl'); paint(); frame(0, [1, .9]); throw err; }   // rare: the layout changes once, to the still pictures
    // Until the key is pressed the screen is live: Lena is typing.
    setInterval(() => { if (!frozen && !document.hidden) { dots = (dots + 1) % 3; paintChat(); } }, 420);
  }).catch(err => { html.classList.remove('gl'); paint(); frame(0, [1, .9]); console.warn('3D is off, the still pictures stay:', err); });
});
