// EpicScreenshots website: the 3D scene. The frozen screen comes apart into its windows, and the Capture, a thin sheet,
// follows the page's slots as you scroll. 1 world unit = 1 CSS px at z = 0. Nothing is lit: like the app, depth is tone and dimming.
import * as THREE from './vendor/three.module.min.js';
import { SCREEN, WIN, CHAT, REGION } from './screen.js';

const FOV = 30, DEPTH = .016, FLOAT = .03;   // the sheet's thickness, and how far the marks hover above it, in sheet widths
const [RX, RY, RW, RH] = REGION, R = RH / RW;
const damp = (dt, k) => 1 - Math.exp(-dt * k);
const sstep = (a, b, x) => { x = Math.min(1, Math.max(0, (x - a) / (b - a))); return x * x * (3 - 2 * x); };

export function start({ canvas, layers, shot, ver, slots, screenEl, frame }) {
  const renderer = new THREE.WebGLRenderer({ canvas, alpha: true, antialias: true });
  renderer.setPixelRatio(Math.min(devicePixelRatio, 2));
  const scene = new THREE.Scene(), cam = new THREE.PerspectiveCamera(FOV, 1, 50, 20000);
  const tex = c => { const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = renderer.capabilities.getMaxAnisotropy(); return t; };
  // Everything is drawn in a fixed order instead of by depth: the scene has few parts, and each lies wholly above the one before.
  const mat = o => new THREE.MeshBasicMaterial({ depthTest: false, transparent: true, ...o });
  let order = 0;
  const put = (parent, o) => { o.renderOrder = order++; parent.add(o); return o; };

  // The screen, in its own pixels around its centre, with y up.
  const desk = new THREE.Group();
  const plane = ([x, y, w, h], l) => {
    const m = put(desk, new THREE.Mesh(new THREE.PlaneGeometry(w, h), mat({ map: tex(l.c) })));
    m.position.set(x + w / 2 - SCREEN[0] / 2, SCREEN[1] / 2 - y - h / 2, 0);
    return m;
  };
  const wall = plane([0, 0, ...SCREEN], layers.wall), win = plane(WIN, layers.browser), chat = plane(CHAT, layers.chat);
  // The Region's outline stays on the window the Capture was cut from.
  const outline = put(desk, new THREE.LineLoop(
    new THREE.BufferGeometry().setFromPoints([[0, 0], [1, 0], [1, -1], [0, -1]].map(([x, y]) => new THREE.Vector3(x, y, 0))),
    new THREE.LineBasicMaterial({ color: '#388BFD', depthTest: false, transparent: true })));

  // The Capture: a sheet one unit wide. Its edges are tones, lighter on top and right, as if lit from there.
  const slab = new THREE.Group(), baseTex = tex(shot.base), overTex = tex(shot.over);
  const sheet = put(slab, new THREE.Mesh(new THREE.BoxGeometry(1, R, 1),
    [mat({ color: '#B9C2CD' }), mat({ color: '#7C8794' }), mat({ color: '#E4E9EF' }), mat({ color: '#5F6A77' }), mat({ map: baseTex }), mat({ color: '#1B212B' })]));
  const marks = put(slab, new THREE.Mesh(new THREE.PlaneGeometry(1, R), mat({ map: overTex })));
  scene.add(desk, slab);

  let W = 1, H = 1;
  function resize() {
    W = canvas.clientWidth; H = canvas.clientHeight;
    renderer.setSize(W, H, false);
    cam.aspect = W / H; cam.position.z = H / 2 / Math.tan(FOV * Math.PI / 360); cam.updateProjectionMatrix();
  }
  addEventListener('resize', resize); resize();

  // A tilted sheet looks off-centre, because its near edge is drawn larger. This moves it until its outline on screen is centred on its slot.
  const turn = new THREE.Euler(), corner = new THREE.Vector3();
  function centre(o) {
    const D = cam.position.z, cx = o.p.x, cy = o.p.y;
    let x0 = Infinity, x1 = -Infinity, y0 = Infinity, y1 = -Infinity;
    for (const [a, b] of [[-.5, -.5], [.5, -.5], [.5, .5], [-.5, .5]]) {
      corner.set(a * o.w, b * o.w * R, 0).applyEuler(turn.set(o.rx, o.ry, 0)).add(o.p);
      const k = D / (D - corner.z);
      x0 = Math.min(x0, corner.x * k); x1 = Math.max(x1, corner.x * k); y0 = Math.min(y0, corner.y * k); y1 = Math.max(y1, corner.y * k);
    }
    o.p.x += cx - (x0 + x1) / 2; o.p.y += cy - (y0 + y1) / 2;
    return o;
  }

  const seen = {}, textures = { base: baseTex, over: overTex, chat: chat.material.map, browser: win.material.map };
  let uS, last = performance.now();
  renderer.setAnimationLoop(now => {
    const dt = Math.min((now - last) / 1000, .1); last = now;
    const s = frame(dt);
    for (const k in textures) if (seen[k] !== ver[k]) { seen[k] = ver[k]; textures[k].needsUpdate = true; }

    // The screen sits in its box on the page. Once the Region is dragged it leans back and its windows rise off the wallpaper.
    const r = screenEl.getBoundingClientRect(), px = r.width / SCREEN[0];
    desk.visible = r.bottom > -H && r.top < 2 * H;
    const small = W < 760;   // on a phone the text and the status line sit right against the screen, so it shrinks further and stays in its box
    desk.position.set(r.left + r.width / 2 - W / 2, H / 2 - (r.top + r.height / 2) + r.height * (small ? .02 : .08) * s.lift, 0);
    desk.scale.setScalar(px * (1 - (small ? .36 : .16) * s.lift));
    desk.rotation.set(-.62 * s.lift, -.3 * s.lift, .05 * s.lift);
    win.position.z = 90 * s.lift; chat.position.z = 170 * s.lift;
    for (const m of [wall, win, chat]) m.material.color.setScalar(1 - s.dim);
    outline.visible = s.t > 0;
    outline.position.set(RX - SCREEN[0] / 2, SCREEN[1] / 2 - RY, win.position.z); outline.scale.set(RW * s.t, RH * s.t, 1);
    desk.updateMatrixWorld();

    // Where each slot wants the sheet: centre, width, turn, thickness and how far the marks hover.
    const hero = {
      cy: r.top + r.height / 2, w: RW * s.t * px, rx: desk.rotation.x, ry: desk.rotation.y, rz: desk.rotation.z, depth: s.lift, float: 0,
      p: new THREE.Vector3(RX + RW * s.t / 2 - SCREEN[0] / 2, SCREEN[1] / 2 - RY - RH * s.t / 2, win.position.z + 1 + (small ? 300 : 460) * sstep(.2, 1, s.lift)).applyMatrix4(desk.matrixWorld)
    };
    const ts = [hero, ...slots.map(el => {
      const b = el.getBoundingClientRect(), d = el.dataset, live = 'thin' in d ? 1 : 1 - s.flat;   // Copy flattens the picture; in the chat it stays flat
      return centre({
        cy: b.top + b.height / 2, w: b.width * (+d.fit || 1), rx: d.rx * live, ry: (+d.ry + ('thin' in d ? 0 : (.5 - s.e) * .16)) * live, rz: 0,
        depth: 'thin' in d ? .15 : 1 - .85 * s.flat, float: 'thin' in d ? 0 : live,
        p: new THREE.Vector3(b.left + b.width / 2 - W / 2, H / 2 - (b.top + b.height / 2), d.lift * live + 2)
      });
    })];

    // The sheet stays in its slot and scrolls with the page; it flies on just before the next slot enters the viewport.
    let i = 0; while (i < ts.length - 2 && ts[i + 1].cy <= H / 2) i++;
    const u = i + sstep(0, 1, (H * 1.25 - ts[i + 1].cy) / (H * .4));
    uS = uS === undefined ? u : uS + (u - uS) * damp(dt, 6);
    const a = Math.min(Math.floor(uS), ts.length - 2), f = uS - a, A = ts[a], Z = ts[a + 1], arc = Math.sin(f * Math.PI), mix = k => A[k] + (Z[k] - A[k]) * f;

    slab.visible = s.t > 0;
    slab.position.lerpVectors(A.p, Z.p, f); slab.position.z += arc * 160;
    slab.scale.setScalar(Math.max(mix('w'), .001));
    slab.rotation.set(mix('rx') - arc * .25, mix('ry') + arc * .5, mix('rz'));
    const depth = DEPTH * Math.max(mix('depth'), .01);
    sheet.scale.z = depth; marks.position.z = depth / 2 + FLOAT * mix('float');
    marks.visible = s.marks;
    // while the Region is being dragged the sheet shows only the part dragged so far, from the top left corner
    const part = Math.max(s.t, .001);
    baseTex.repeat.set(part, part); baseTex.offset.set(0, 1 - part);
    renderer.render(scene, cam);
  });
}
