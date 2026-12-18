import * as THREE from 'three';
const at = (m, x, y, z) => { m.position.set(x, y, z); return m; };
const mat = (c) => new THREE.MeshLambertMaterial({ color: c, flatShading: true });

function catHeadphones() {
  const g = new THREE.Group(); const pink = 0xff7ab8, dark = 0xd04f8c;
  const band = new THREE.Mesh(new THREE.TorusGeometry(1.5, 0.12, 6, 10, Math.PI), mat(pink));
  band.position.y = 0.0; g.add(band);
  for (const s of [-1, 1]) {
    const cup = new THREE.Mesh(new THREE.CylinderGeometry(0.5, 0.5, 0.4, 8), mat(dark));
    cup.rotation.z = Math.PI / 2; cup.position.set(s * 1.5, 0, 0); g.add(cup);
    const pad = new THREE.Mesh(new THREE.CylinderGeometry(0.38, 0.38, 0.45, 8), mat(pink));
    pad.rotation.z = Math.PI / 2; pad.position.set(s * 1.5, 0, 0); g.add(pad);
    const ear = new THREE.Mesh(new THREE.ConeGeometry(0.4, 0.8, 3), mat(pink));
    ear.position.set(s * 0.85, 1.35, 0); ear.rotation.z = s * -0.25; g.add(ear);
    const inner = new THREE.Mesh(new THREE.ConeGeometry(0.2, 0.5, 3), mat(0xffc2dd));
    inner.position.set(s * 0.85, 1.3, 0.12); inner.rotation.z = s * -0.25; g.add(inner);
  }
  g.position.y = -0.2; return g;
}
function topHat() {
  const g = new THREE.Group();
  g.add(at(new THREE.Mesh(new THREE.CylinderGeometry(1.2, 1.2, 0.1, 10), mat(0x111111)), 0, 0.85, 0));
  g.add(at(new THREE.Mesh(new THREE.CylinderGeometry(0.75, 0.8, 1.1, 10), mat(0x111111)), 0, 1.45, 0));
  g.add(at(new THREE.Mesh(new THREE.CylinderGeometry(0.81, 0.81, 0.2, 10), mat(0xaa2233)), 0, 1.0, 0));
  return g;
}
function sunglasses() {
  const g = new THREE.Group();
  for (const s of [-1, 1]) g.add(at(new THREE.Mesh(new THREE.BoxGeometry(0.62, 0.38, 0.12), mat(0x050505)), s * 0.45, 0, 0.05));
  g.add(new THREE.Mesh(new THREE.BoxGeometry(0.3, 0.07, 0.1), mat(0x050505)));
  return g;
}

/** Item registry. wear: toggles a mesh in a slot. use: runs an action on the pet API. */
export const ITEMS = [
  { id: 'catphones', name: '🎧 Pink cat headphones', type: 'wear', slot: 'headSlot', exclusive: 'head', build: catHeadphones, say: 'Meow? 🎵' },
  { id: 'tophat', name: '🎩 Top hat', type: 'wear', slot: 'headSlot', exclusive: 'head', build: topHat, say: 'Dapper.' },
  { id: 'shades', name: '😎 Sunglasses', type: 'wear', slot: 'eyesSlot', exclusive: 'eyes', build: sunglasses, say: 'Cool.' },
  { id: 'poke', name: '👉 Poke', type: 'use', run: (p) => { p.react('squish'); p.say('Oof!'); } },
  { id: 'feather', name: '🪶 Feather', type: 'use', run: (p) => { p.react('giggle'); p.say('Hehehe!'); } },
  { id: 'ball', name: '⚾ Throw ball', type: 'use', run: (p) => { p.throwBall(); } },
];
