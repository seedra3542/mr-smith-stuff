import * as THREE from 'three';
import { buildMrSmith } from './model.js';
import { ITEMS } from './items.js';

const W = 260, H = 260, FEET = { x: 130, y: 236 };
const api = window.petAPI || {
  screenInfo: async () => ({ workArea: { x: 0, y: 0, width: 1280, height: 720 }, size: [W, H] }),
  moveWindow() {}, setClickThrough() {}, cursor: async () => ({ x: 0, y: 0 }), quit() {},
};

// ---------- scene: orthographic camera tilted ~40deg down so face + body are visible
const canvas = document.getElementById('c');
const renderer = new THREE.WebGLRenderer({ canvas, alpha: true, antialias: true });
renderer.setPixelRatio(window.devicePixelRatio);
renderer.setSize(W, H);
renderer.setClearColor(0x000000, 0);
const scene = new THREE.Scene();
const PX_PER_UNIT = 16, TILT = THREE.MathUtils.degToRad(26);
const cam = new THREE.OrthographicCamera(-W / 2 / PX_PER_UNIT, W / 2 / PX_PER_UNIT, H / 2 / PX_PER_UNIT, -H / 2 / PX_PER_UNIT, 0.1, 100);
const camTarget = new THREE.Vector3(0, (FEET.y - H / 2) / PX_PER_UNIT / Math.cos(TILT), 0);
cam.position.copy(camTarget).add(new THREE.Vector3(0, Math.sin(TILT), Math.cos(TILT)).multiplyScalar(30));
cam.lookAt(camTarget);
scene.add(new THREE.AmbientLight(0xffffff, 1.5));
const sun = new THREE.DirectionalLight(0xffffff, 1.6); sun.position.set(-3, 8, 6); scene.add(sun);

const smith = buildMrSmith();
scene.add(smith.root);
const shadow = new THREE.Mesh(new THREE.CircleGeometry(1.2, 12), new THREE.MeshBasicMaterial({ color: 0, transparent: true, opacity: 0.25 }));
shadow.rotation.x = -Math.PI / 2; shadow.position.y = 0.02; scene.add(shadow);

// ---------- state
const P = { x: 400, y: 600, h: 0, vh: 0, vx: 0, vy: 0 }; // feet screen pos + hop height
let mode = 'idle', modeT = 2, target = null, face = 0, reactName = null, reactT = 0, t = 0;
let wa = { x: 0, y: 0, width: 1280, height: 720 };
const bubble = document.getElementById('bubble'); let bubbleTimer;
function say(text, ms = 1800) { bubble.textContent = text; bubble.classList.add('show'); clearTimeout(bubbleTimer); bubbleTimer = setTimeout(() => bubble.classList.remove('show'), ms); }
function react(name, dur = 0.7) { reactName = name; reactT = dur; }

// ---------- items
const worn = {};
function toggleItem(it) {
  const slot = smith[it.slot];
  for (const [id, entry] of Object.entries(worn)) {
    if (id === it.id || entry.item.exclusive === it.exclusive) { slot.remove(entry.obj); delete worn[id]; if (id === it.id) return; }
  }
  const obj = it.build(); slot.add(obj); worn[it.id] = { item: it, obj };
  if (it.say) say(it.say);
}
const balls = [];
function throwBall() {
  const b = new THREE.Mesh(new THREE.IcosahedronGeometry(0.4, 1), new THREE.MeshLambertMaterial({ color: 0xe63946, flatShading: true }));
  b.position.set(6, 9, 3); scene.add(b); balls.push({ m: b, t: 0 });
  say('Huh?', 600);
}
const petAPIForItems = { react, say, throwBall };

// ---------- menu
const menu = document.getElementById('menu');
function buildMenu() {
  menu.innerHTML = '';
  for (const [label, type] of [['Wear', 'wear'], ['Mess with him', 'use']]) {
    const h = document.createElement('h4'); h.textContent = label; menu.append(h);
    const row = document.createElement('div'); row.className = 'row'; menu.append(row);
    for (const it of ITEMS.filter((i) => i.type === type)) {
      const b = document.createElement('button'); b.textContent = it.name; b.dataset.id = it.id;
      if (worn[it.id]) b.classList.add('on');
      b.onclick = () => { it.type === 'wear' ? toggleItem(it) : it.run(petAPIForItems); buildMenu(); if (it.type === 'use') setMenu(false); };
      row.append(b);
    }
  }
  const q = document.createElement('button'); q.className = 'quit'; q.textContent = '✖ Quit'; q.style.marginTop = '6px'; q.onclick = () => api.quit(); menu.append(q);
}
let menuOpen = false;
function setMenu(v) { menuOpen = v; menu.classList.toggle('hidden', !v); if (v) buildMenu(); }

// ---------- input: hover hit-test (click-through), drag = pick up, click = menu
const ray = new THREE.Raycaster(), ndc = new THREE.Vector2();
function overPet(e) {
  ndc.set((e.clientX / W) * 2 - 1, -(e.clientY / H) * 2 + 1);
  ray.setFromCamera(ndc, cam);
  return ray.intersectObject(smith.root, true).length > 0;
}
let clickThrough = true, drag = null;
function setCT(v) { if (v !== clickThrough) { clickThrough = v; api.setClickThrough(v); } }
window.addEventListener('mousemove', (e) => {
  if (drag) {
    const dx = e.screenX - drag.sx, dy = e.screenY - drag.sy;
    if (!drag.moved && Math.hypot(dx, dy) > 4) { drag.moved = true; mode = 'held'; setMenu(false); say('Whoa!'); }
    if (drag.moved) { P.x = drag.px + dx; P.y = drag.py + dy; P.h = 0; }
    return;
  }
  setCT(!(overPet(e) || (menuOpen && menu.contains(e.target))));
});
window.addEventListener('mousedown', (e) => {
  if (e.button !== 0 || !overPet(e)) return;
  drag = { sx: e.screenX, sy: e.screenY, px: P.x, py: P.y, moved: false };
});
window.addEventListener('mouseup', () => {
  if (!drag) return;
  if (drag.moved) { mode = 'idle'; modeT = 1.5; P.vh = 6; P.h = 0.01; say('Put me down!', 1200); }
  else setMenu(!menuOpen);
  drag = null;
});
window.addEventListener('contextmenu', (e) => e.preventDefault());

// ---------- behaviour + animation
function pickTarget() {
  target = { x: wa.x + 80 + Math.random() * (wa.width - 160), y: wa.y + 160 + Math.random() * (wa.height - 200) };
}
function updateBehavior(dt) {
  if (mode === 'held') return;
  if (reactT > 0) { reactT -= dt; if (reactT <= 0) reactName = null; }
  if (P.h > 0 || P.vh > 0) { P.vh -= 30 * dt; P.h += P.vh * dt; if (P.h <= 0) { P.h = 0; P.vh = 0; } }
  modeT -= dt;
  if (mode === 'idle' && modeT <= 0 && !menuOpen) { mode = 'walk'; pickTarget(); }
  if (mode === 'walk') {
    if (menuOpen) { mode = 'idle'; modeT = 1; return; }
    const dx = target.x - P.x, dy = target.y - P.y, d = Math.hypot(dx, dy);
    if (d < 4) { mode = 'idle'; modeT = 2 + Math.random() * 4; }
    else { const sp = 60; P.x += (dx / d) * sp * dt; P.y += (dy / d) * sp * dt; face = dx > 0 ? 0.7 : -0.7; }
  }
}
function animate(dt) {
  t += dt;
  const s = smith, walking = mode === 'walk', held = mode === 'held';
  s.root.rotation.y += (face - s.root.rotation.y) * Math.min(1, dt * 8);
  const w = t * 10;
  s.body.position.y = walking ? Math.abs(Math.sin(w)) * 0.25 : Math.sin(t * 2) * 0.05;
  s.head.position.y = 3.3 + s.body.position.y + (held ? 0 : 0);
  s.torso.rotation.z = walking ? Math.sin(w) * 0.06 : 0;
  s.legL.rotation.x = held ? Math.sin(t * 14) * 0.5 : walking ? Math.sin(w) * 0.7 : 0;
  s.legR.rotation.x = held ? -Math.sin(t * 14) * 0.5 : walking ? -Math.sin(w) * 0.7 : 0;
  s.armL.rotation.x = held ? -2.4 : walking ? -Math.sin(w) * 0.6 : Math.sin(t * 2) * 0.05;
  s.armR.rotation.x = held ? -2.4 : walking ? Math.sin(w) * 0.6 : -Math.sin(t * 2) * 0.05;
  s.armL.position.y = s.armR.position.y = 1.95 + s.body.position.y;
  s.head.rotation.z = held ? Math.sin(t * 6) * 0.15 : 0;
  // blink
  s.eyes.scale.y = (t % 4) < 0.12 ? 0.1 : 1;
  // reactions
  let sq = 1, shake = 0;
  if (reactName === 'squish') sq = 1 - Math.sin((1 - reactT / 0.7) * Math.PI) * 0.35;
  if (reactName === 'giggle') shake = Math.sin(t * 40) * 0.12;
  if (reactName === 'bonk') { sq = 1 - Math.sin((1 - reactT / 0.7) * Math.PI) * 0.25; shake = Math.sin(t * 30) * 0.15; }
  s.root.scale.set(1 / Math.sqrt(sq), sq, 1 / Math.sqrt(sq));
  s.root.rotation.z = shake;
  s.root.position.y = P.h * 0.4;
  shadow.scale.setScalar(Math.max(0.5, 1 - P.h * 0.05));
  // balls
  for (let i = balls.length - 1; i >= 0; i--) {
    const b = balls[i]; b.t += dt;
    if (!b.hit) {
      const k = Math.min(1, b.t / 0.6);
      b.m.position.set(6 * (1 - k), 9 - 5.7 * k, 3 * (1 - k) + 0.8 * k);
      if (k >= 1) { b.hit = true; b.t = 0; react('bonk'); say('Ow!'); }
    } else {
      b.m.position.x -= dt * 5; b.m.position.y = 3.3 + Math.abs(Math.cos(b.t * 6)) * Math.max(0, 2 - b.t * 3) - b.t * 0;
      if (b.t > 0.9) { scene.remove(b.m); balls.splice(i, 1); }
    }
  }
}

// ---------- main loop
async function init() {
  const info = await api.screenInfo(); wa = info.workArea;
  P.x = wa.x + wa.width / 2; P.y = wa.y + wa.height - 40;
  let last = performance.now();
  (function loop(now) {
    const dt = Math.min(0.05, (now - last) / 1000); last = now;
    updateBehavior(dt); animate(dt);
    P.x = Math.min(wa.x + wa.width - 40, Math.max(wa.x + 40, P.x));
    P.y = Math.min(wa.y + wa.height - 10, Math.max(wa.y + 150, P.y));
    api.moveWindow(P.x - FEET.x, P.y - FEET.y);
    renderer.render(scene, cam);
    requestAnimationFrame(loop);
  })(last);
}
window.__pet = { toggleItem: (id) => toggleItem(ITEMS.find((i) => i.id === id)), setMenu, ITEMS, react, setMode: (m) => { mode = m; }, say };
init();
