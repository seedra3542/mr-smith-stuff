import * as THREE from 'three';

const mat = (color, extra = {}) => new THREE.MeshLambertMaterial({ color, flatShading: true, ...extra });
const C = {
  skin: 0xe8b79a, hair: 0x3b2a20, beard: 0x7a3f22, suit: 0x16161b, shirt: 0x8a8d94,
  tieDark: 0x2b2b30, tieLight: 0xc8c8cc, teeth: 0xffffff, eye: 0x2a1c12, shoe: 0x0a0a0c,
};

function mesh(geo, color, pos = [0, 0, 0], scale = [1, 1, 1]) {
  const m = new THREE.Mesh(geo, mat(color));
  m.position.set(...pos);
  m.scale.set(...scale);
  return m;
}

/**
 * Builds the sample low-poly chibi Mr Smith.
 * Named parts (root, body, head, armL, armR, legL, legR, headSlot, eyesSlot) are the
 * contract: a Blender .glb export should use the same node names (see README).
 */
export function buildMrSmith() {
  const root = new THREE.Group(); root.name = 'root';
  const body = new THREE.Group(); body.name = 'body'; root.add(body);

  // legs (pivot at hip)
  const legs = {};
  for (const [n, x] of [['legL', -0.35], ['legR', 0.35]]) {
    const g = new THREE.Group(); g.name = n; g.position.set(x, 0.95, 0);
    g.add(mesh(new THREE.BoxGeometry(0.5, 0.7, 0.5), C.suit, [0, -0.35, 0]));
    g.add(mesh(new THREE.BoxGeometry(0.56, 0.25, 0.8), C.shoe, [0, -0.78, 0.12]));
    root.add(g); legs[n] = g;
  }

  // torso
  const torso = new THREE.Group(); torso.name = 'torso'; torso.position.y = 0.95; body.add(torso);
  torso.add(mesh(new THREE.BoxGeometry(1.5, 1.2, 0.9), C.suit, [0, 0.6, 0]));
  torso.add(mesh(new THREE.BoxGeometry(0.5, 1.0, 0.05), C.shirt, [0, 0.62, 0.46]));
  // plaid tie
  const tie = new THREE.Group(); tie.name = 'tie'; tie.position.set(0, 0.65, 0.5);
  tie.add(mesh(new THREE.BoxGeometry(0.22, 0.8, 0.05), C.tieDark));
  for (let i = 0; i < 4; i++) tie.add(mesh(new THREE.BoxGeometry(0.22, 0.06, 0.06), C.tieLight, [0, 0.3 - i * 0.2, 0.01]));
  tie.add(mesh(new THREE.BoxGeometry(0.06, 0.8, 0.06), C.tieLight, [0.04, 0, 0.01]));
  torso.add(tie);
  // lapels
  for (const s of [-1, 1]) {
    const l = mesh(new THREE.BoxGeometry(0.3, 0.9, 0.06), C.suit, [s * 0.4, 0.7, 0.47]);
    l.rotation.z = s * -0.15; torso.add(l);
  }

  // arms (pivot at shoulder)
  for (const [n, s] of [['armL', -1], ['armR', 1]]) {
    const g = new THREE.Group(); g.name = n; g.position.set(s * 0.95, 1.95, 0);
    g.add(mesh(new THREE.BoxGeometry(0.36, 0.9, 0.4), C.suit, [0, -0.4, 0]));
    g.add(mesh(new THREE.BoxGeometry(0.3, 0.25, 0.3), C.skin, [0, -0.95, 0]));
    root.add(g); legs[n] = g;
  }

  // head: big chibi head
  const head = new THREE.Group(); head.name = 'head'; head.position.y = 3.3; root.add(head);
  head.add(mesh(new THREE.IcosahedronGeometry(1.35, 1), C.skin, [0, 0, 0], [1.05, 0.92, 0.95]));
  // hair cap (back/top)
  head.add(mesh(new THREE.IcosahedronGeometry(1.4, 1), C.hair, [0, 0.3, -0.2], [1.08, 0.78, 1.0]));
  // beard: big full beard around jaw
  const beard = mesh(new THREE.IcosahedronGeometry(1.2, 1), C.beard, [0, -0.62, 0.22], [1.1, 0.78, 0.92]);
  beard.name = 'beard'; head.add(beard);
  // moustache
  head.add(mesh(new THREE.BoxGeometry(0.8, 0.14, 0.2), C.beard, [0, -0.28, 1.22]));
  // smile (teeth)
  head.add(mesh(new THREE.BoxGeometry(0.5, 0.13, 0.1), C.teeth, [0, -0.46, 1.22]));
  // nose
  head.add(mesh(new THREE.IcosahedronGeometry(0.17, 0), C.skin, [0, -0.1, 1.28]));
  // eyes + brows
  const eyes = new THREE.Group(); eyes.name = 'eyes'; head.add(eyes);
  for (const s of [-1, 1]) {
    const e = mesh(new THREE.BoxGeometry(0.2, 0.2, 0.1), C.eye, [s * 0.45, 0.12, 1.2]); e.name = s < 0 ? 'eyeL' : 'eyeR';
    eyes.add(e);
    const b = mesh(new THREE.BoxGeometry(0.42, 0.09, 0.1), C.hair, [s * 0.45, 0.38, 1.18]); b.rotation.z = s * 0.12;
    head.add(b);
  }
  // ears
  for (const s of [-1, 1]) head.add(mesh(new THREE.IcosahedronGeometry(0.2, 0), C.skin, [s * 1.38, -0.05, 0]));

  const headSlot = new THREE.Group(); headSlot.name = 'headSlot'; headSlot.position.set(0, 0.3, 0); head.add(headSlot);
  const eyesSlot = new THREE.Group(); eyesSlot.name = 'eyesSlot'; eyesSlot.position.set(0, 0.12, 1.28); head.add(eyesSlot);

  return { root, body, torso, head, eyes, headSlot, eyesSlot, armL: legs.armL, armR: legs.armR, legL: legs.legL, legR: legs.legR };
}

/** Swap in a Blender export later: nodes must be named like the procedural parts. */
export async function loadModel(url) {
  const { GLTFLoader } = await import('three/addons/loaders/GLTFLoader.js');
  const gltf = await new GLTFLoader().loadAsync(url);
  const r = gltf.scene, find = (n) => r.getObjectByName(n);
  return { root: r, body: find('body'), torso: find('torso'), head: find('head'), eyes: find('eyes'),
    headSlot: find('headSlot'), eyesSlot: find('eyesSlot'),
    armL: find('armL'), armR: find('armR'), legL: find('legL'), legR: find('legR') };
}
