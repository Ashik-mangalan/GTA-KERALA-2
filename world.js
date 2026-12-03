// ---------- Static city: roads, bridges, buildings, landmarks, colliders ----------
import * as THREE from 'three';
import { N, BLOCK, ROAD, PITCH, HALF, WATER_ROW, BRIDGE_H, line, blockX, blockZ, clamp, lerp, mulberry32 } from './config.js';

// ===== Collision grid =====
const CELL = 32;
const grid = new Map();
export const colliders = [];
const ck = (cx, cz) => (cx + 512) * 1024 + (cz + 512);
export function addCollider(minx, maxx, minz, maxz, h = 10, tag = 'b') {
  const c = { minx, maxx, minz, maxz, h, tag, stamp: 0 };
  colliders.push(c);
  for (let cx = Math.floor(minx / CELL); cx <= Math.floor(maxx / CELL); cx++)
    for (let cz = Math.floor(minz / CELL); cz <= Math.floor(maxz / CELL); cz++) {
      const k = ck(cx, cz); let a = grid.get(k); if (!a) grid.set(k, (a = [])); a.push(c);
    }
  return c;
}
export const hit = { x: 0, z: 0, hit: false, nx: 0, nz: 0, tag: '' };
let stampCounter = 0;
export function resolveCircle(x, z, r) {
  hit.hit = false; hit.nx = 0; hit.nz = 0; hit.tag = '';
  for (let pass = 0; pass < 2; pass++) {
    const stamp = ++stampCounter;
    const cx0 = Math.floor((x - r) / CELL), cx1 = Math.floor((x + r) / CELL);
    const cz0 = Math.floor((z - r) / CELL), cz1 = Math.floor((z + r) / CELL);
    for (let cx = cx0; cx <= cx1; cx++) for (let cz = cz0; cz <= cz1; cz++) {
      const a = grid.get(ck(cx, cz)); if (!a) continue;
      for (let n = 0; n < a.length; n++) {
        const c = a[n]; if (c.stamp === stamp) continue; c.stamp = stamp;
        const px = clamp(x, c.minx, c.maxx), pz = clamp(z, c.minz, c.maxz);
        const dx = x - px, dz = z - pz, d2 = dx * dx + dz * dz;
        if (d2 >= r * r) continue;
        let nx, nz;
        if (d2 > 1e-9) { const d = Math.sqrt(d2); nx = dx / d; nz = dz / d; x += nx * (r - d); z += nz * (r - d); }
        else {
          const l = x - c.minx, rr = c.maxx - x, t = z - c.minz, b = c.maxz - z, m = Math.min(l, rr, t, b);
          if (m === l) { x = c.minx - r; nx = -1; nz = 0; }
          else if (m === rr) { x = c.maxx + r; nx = 1; nz = 0; }
          else if (m === t) { z = c.minz - r; nx = 0; nz = -1; }
          else { z = c.maxz + r; nx = 0; nz = 1; }
        }
        hit.hit = true; hit.nx = nx; hit.nz = nz; hit.tag = c.tag;
      }
    }
  }
  hit.x = x; hit.z = z; return hit;
}
// is a 3D point inside a solid collider (used by camera collision)
export function pointBlocked(x, y, z) {
  const a = grid.get(ck(Math.floor(x / CELL), Math.floor(z / CELL))); if (!a) return false;
  for (let n = 0; n < a.length; n++) {
    const c = a[n];
    if (c.tag === 'b' && x > c.minx && x < c.maxx && z > c.minz && z < c.maxz && y < c.h) return true;
  }
  return false;
}

// ===== Ground height (bridges) =====
const ZA = () => line(WATER_ROW) + ROAD / 2;
const ZB = () => line(WATER_ROW + 1) - ROAD / 2;
export function groundY(x, z) {
  const za = ZA(), zb = ZB();
  if (z > za && z < zb) {
    const i = Math.round(x / PITCH + N / 2);
    if (i >= 0 && i <= N && Math.abs(x - line(i)) < ROAD / 2) return BRIDGE_H * Math.sin(Math.PI * (z - za) / (zb - za));
  }
  return 0;
}
export const onRoad = (x, z) => {
  const i = Math.round(x / PITCH + N / 2), j = Math.round(z / PITCH + N / 2);
  return Math.abs(x - line(clamp(i, 0, N))) < ROAD / 2 || Math.abs(z - line(clamp(j, 0, N))) < ROAD / 2;
};

// ===== Cached materials / geometry helpers =====
const matCache = new Map();
export function lam(color, o = {}) {
  const k = color + JSON.stringify(o);
  let m = matCache.get(k);
  if (!m) { m = new THREE.MeshLambertMaterial({ color, ...o }); matCache.set(k, m); }
  return m;
}
const geoCache = new Map();
function bgeo(w, h, d) {
  const k = w + ',' + h + ',' + d; let g = geoCache.get(k);
  if (!g) { g = new THREE.BoxGeometry(w, h, d); geoCache.set(k, g); }
  return g;
}
export function B(parent, w, h, d, color, x, y, z, o) {
  const m = new THREE.Mesh(bgeo(w, h, d), lam(color, o));
  m.position.set(x, y + h / 2, z); m.castShadow = true; m.receiveShadow = true;
  parent.add(m); return m;
}
function canvasTex(w, h, draw, srgb = true) {
  const c = document.createElement('canvas'); c.width = w; c.height = h;
  draw(c.getContext('2d'), w, h);
  const t = new THREE.CanvasTexture(c);
  t.wrapS = t.wrapT = THREE.RepeatWrapping;
  if (srgb) t.colorSpace = THREE.SRGBColorSpace;
  return t;
}
function signMesh(text, w, h, bg, fg, px = 56) {
  const t = canvasTex(512, Math.round(512 * h / w), (x, cw, ch) => {
    x.fillStyle = bg; x.fillRect(0, 0, cw, ch);
    x.strokeStyle = fg; x.lineWidth = 6; x.strokeRect(6, 6, cw - 12, ch - 12);
    x.fillStyle = fg; x.font = `bold ${px}px sans-serif`; x.textAlign = 'center'; x.textBaseline = 'middle';
    x.fillText(text, cw / 2, ch / 2 + 3);
  });
  const m = new THREE.Mesh(new THREE.PlaneGeometry(w, h), new THREE.MeshBasicMaterial({ map: t }));
  return m;
}
const dummy = new THREE.Object3D();
const tmpCol = new THREE.Color();
function setInst(mesh, k, x, y, z, sx, sy, sz, ry = 0, color) {
  dummy.position.set(x, y, z); dummy.rotation.set(0, ry, 0); dummy.scale.set(sx, sy, sz); dummy.updateMatrix();
  mesh.setMatrixAt(k, dummy.matrix);
  if (color !== undefined) { tmpCol.setHex(color); mesh.setColorAt(k, tmpCol); }
}
function inst(geo, mat, n, shadow = false) {
  const m = new THREE.InstancedMesh(geo, mat, Math.max(1, n));
  m.frustumCulled = false; m.castShadow = shadow; m.receiveShadow = true; m.count = n; return m;
}

// ===== Exported world object =====
export const world = {
  places: {}, hubs: [], pois: [], landmarks: [], tokens: [], markers: [],
  blockType: {}, signals: null, spawn: { x: 0, z: 0 }, respawn: { hospital: null, police: null },
  parks: [],
};

export function createMarker(color, radius = 2.2, height = 16) {
  const g = new THREE.Group();
  const pillar = new THREE.Mesh(
    new THREE.CylinderGeometry(radius, radius, height, 20, 1, true),
    new THREE.MeshBasicMaterial({ color, transparent: true, opacity: 0.28, blending: THREE.AdditiveBlending, depthWrite: false, side: THREE.DoubleSide }));
  pillar.position.y = height / 2;
  const ring = new THREE.Mesh(new THREE.RingGeometry(radius * 0.75, radius, 28),
    new THREE.MeshBasicMaterial({ color, transparent: true, opacity: 0.8, side: THREE.DoubleSide, depthWrite: false }));
  ring.rotation.x = -Math.PI / 2; ring.position.y = 0.12;
  g.add(pillar); g.add(ring); g.userData = { pillar, ring };
  return g;
}

// ===== Facade textures =====
const NEON = ['#35e6ff', '#ff3fd0', '#ffffff', '#ffd27a', '#7a6bff', '#35ffb0'];
function facade(cols, rows, seed) {
  const rnd = mulberry32(seed), cw = cols * 16, ch = rows * 16;
  const map = canvasTex(cw, ch, (x) => {
    x.fillStyle = '#e6ecf8'; x.fillRect(0, 0, cw, ch);
    x.fillStyle = '#c4cde0'; for (let c = 0; c <= cols; c++) x.fillRect(c * 16 - 1, 0, 2, ch);
    for (let r = 0; r < rows; r++) for (let c = 0; c < cols; c++) {
      const g = x.createLinearGradient(0, r * 16, 0, r * 16 + 16); g.addColorStop(0, '#5fb6ff'); g.addColorStop(1, '#1a2a55');
      x.fillStyle = g; x.fillRect(c * 16 + 2, r * 16 + 2, 12, 12);
      x.fillStyle = 'rgba(255,255,255,0.28)'; x.fillRect(c * 16 + 3, r * 16 + 3, 4, 2);
    }
  });
  const emi = canvasTex(cw, ch, (x) => {
    x.fillStyle = '#000'; x.fillRect(0, 0, cw, ch);
    for (let r = 0; r < rows; r++) for (let c = 0; c < cols; c++) if (rnd() < 0.55) { x.fillStyle = NEON[(rnd() * NEON.length) | 0]; x.globalAlpha = 0.55 + rnd() * 0.45; x.fillRect(c * 16 + 2, r * 16 + 2, 12, 12); x.globalAlpha = 1; }
  });
  return { map, emi };
}

// ===== Build everything =====
export function buildWorld(G) {
  const scene = G.scene;
  const rnd = mulberry32(1337);
  const S = new THREE.Group(); scene.add(S);   // special structures
  const nightMats = [];
  const palms = [], leafy = [];
  const addTree = (x, z, palm) => { (palm ? palms : leafy).push([x, z]); addCollider(x - 0.5, x + 0.5, z - 0.5, z + 0.5, 8, 'tree'); };

  // --- ground ---
  const grass = canvasTex(256, 256, (x, w, h) => {
    x.fillStyle = '#141a2c'; x.fillRect(0, 0, w, h);
    for (let k = 0; k < 1800; k++) { x.fillStyle = `rgba(${30 + Math.random() * 30 | 0},${40 + Math.random() * 40 | 0},${70 + Math.random() * 50 | 0},0.35)`; x.fillRect(Math.random() * w, Math.random() * h, 2, 2); }
    x.strokeStyle = 'rgba(40,200,255,0.22)'; x.lineWidth = 2; x.strokeRect(1, 1, w - 2, h - 2);
  });
  grass.repeat.set(160, 160);
  const ground = new THREE.Mesh(new THREE.PlaneGeometry(4000, 4000), new THREE.MeshLambertMaterial({ map: grass }));
  ground.rotation.x = -Math.PI / 2; ground.position.y = -0.05; ground.receiveShadow = true; scene.add(ground);

  // --- roads ---
  const roadTex = canvasTex(128, 128, (x, w, h) => {
    x.fillStyle = '#1b1d28'; x.fillRect(0, 0, w, h);
    for (let k = 0; k < 900; k++) { x.fillStyle = `rgba(${40 + Math.random() * 30 | 0},${42 + Math.random() * 30 | 0},${60 + Math.random() * 40 | 0},0.25)`; x.fillRect(Math.random() * w, Math.random() * h, 2, 2); }
    x.fillStyle = '#35e6ff'; x.fillRect(0, 5, w, 3); x.fillStyle = '#ff3fd0'; x.fillRect(0, h - 8, w, 3);   // neon edge lines
    x.fillStyle = '#e8f4ff'; x.fillRect(0, h / 2 - 2, w / 2, 4);                                              // dashed centre
  });
  const roadEmi = canvasTex(128, 128, (x, w, h) => {
    x.fillStyle = '#000'; x.fillRect(0, 0, w, h);
    x.fillStyle = '#35e6ff'; x.fillRect(0, 5, w, 3); x.fillStyle = '#ff3fd0'; x.fillRect(0, h - 8, w, 3);
    x.fillStyle = '#556677'; x.fillRect(0, h / 2 - 2, w / 2, 4);
  });
  const roadMats = [];
  const roadMat = new THREE.MeshLambertMaterial({ map: roadTex });
  const roadLen = 2 * HALF + ROAD;
  const mkRoad = (len, horizontal, cx, cz) => {
    const t = roadTex.clone(); t.needsUpdate = true; t.repeat.set(len / 16, 1);
    const te = roadEmi.clone(); te.needsUpdate = true; te.repeat.set(len / 16, 1);
    const rm = new THREE.MeshLambertMaterial({ map: t, emissive: 0xffffff, emissiveMap: te, emissiveIntensity: 0.5 }); roadMats.push(rm);
    const m = new THREE.Mesh(new THREE.PlaneGeometry(len, ROAD), rm);
    if (horizontal) m.rotation.x = -Math.PI / 2; else m.rotation.set(-Math.PI / 2, 0, Math.PI / 2);
    m.position.set(cx, 0.02, cz); m.receiveShadow = true; scene.add(m);
  };
  for (let k = 0; k <= N; k++) {
    mkRoad(roadLen, true, 0, line(k));
    const a0 = -HALF - ROAD / 2, a1 = ZA(), b0 = ZB(), b1 = HALF + ROAD / 2;
    mkRoad(a1 - a0, false, line(k), (a0 + a1) / 2);
    mkRoad(b1 - b0, false, line(k), (b0 + b1) / 2);
  }
  // intersections + crosswalks
  const nI = (N + 1) * (N + 1);
  const interMesh = inst(new THREE.PlaneGeometry(ROAD, ROAD), new THREE.MeshLambertMaterial({ color: 0x1b1d28 }), nI);
  const stripeGeo = new THREE.BoxGeometry(1, 0.03, 1);
  const stripes = inst(stripeGeo, new THREE.MeshLambertMaterial({ color: 0xdff6ff, emissive: 0x2a6070 }), nI * 36);
  let ki = 0, ks = 0;
  for (let i = 0; i <= N; i++) for (let j = 0; j <= N; j++) {
    const cx = line(i), cz = line(j);
    dummy.position.set(cx, 0.045, cz); dummy.rotation.set(-Math.PI / 2, 0, 0); dummy.scale.set(1, 1, 1); dummy.updateMatrix();
    interMesh.setMatrixAt(ki++, dummy.matrix);
    for (const [ax, az] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) {
      for (let s = -4; s <= 4; s++) {
        const off = s * 1.6;
        const px = cx + ax * (ROAD / 2 + 2.2) + (az !== 0 ? off : 0), pz = cz + az * (ROAD / 2 + 2.2) + (ax !== 0 ? off : 0);
        setInst(stripes, ks++, px, 0.05, pz, ax !== 0 ? 3 : 0.8, 1, ax !== 0 ? 0.8 : 3);
      }
    }
  }
  interMesh.count = ki; stripes.count = ks; scene.add(interMesh); scene.add(stripes);

  // --- block classification ---
  const SPECIAL = {
    '1,1': 'hospital', '6,1': 'police', '4,4': 'chaya', '2,5': 'boutique', '5,5': 'garage', '3,2': 'spice',
    '0,6': 'church', '7,6': 'temple', '5,2': 'fishnet', '7,7': 'lighthouse', '3,5': 'park',
  };
  const blocks = [];
  for (let i = 0; i < N; i++) for (let j = 0; j < N; j++) {
    let t = SPECIAL[i + ',' + j];
    if (!t) t = j === WATER_ROW ? 'water' : (rnd() < 0.12 ? 'park' : 'city');
    world.blockType[i + ',' + j] = t;
    blocks.push({ i, j, t, x: blockX(i), z: blockZ(j) });
  }

  // --- sidewalk slabs ---
  const land = blocks.filter((b) => b.t !== 'water');
  const slabs = inst(new THREE.BoxGeometry(1, 1, 1), new THREE.MeshLambertMaterial({ color: 0xffffff }), land.length);
  land.forEach((b, k) => setInst(slabs, k, b.x, 0.04, b.z, BLOCK, 0.16, BLOCK, 0, (b.t === 'park' || b.t === 'fishnet') ? 0x1d6a68 : 0x4b5468));
  scene.add(slabs);

  // --- buildings ---
  const GLASS = [0x6fa8ff, 0x7fd0ff, 0x9a8cff, 0x5fe0d0, 0xb0c4ff];
  const PASTEL = [0x6a7596, 0x7d86a8, 0x8a6fb0, 0x5f8fa8, 0xa0a8c4, 0x9a6a9a, 0xc4cce0, 0x57647f];
  const ROOF = [0x2a3040, 0x353c50, 0x262b3a];
  const lots = [];
  for (const b of blocks) {
    if (b.t !== 'city') continue;
    const dc = Math.hypot(b.x, b.z), f = 1 - clamp(dc / 330, 0, 1);
    for (const [ox, oz] of [[-15, -15], [15, -15], [-15, 15], [15, 15]]) {
      if (rnd() < 0.07) continue;
      const w = 16 + rnd() * 9, d = 16 + rnd() * 9;
      const x = b.x + ox + (rnd() - 0.5) * 3, z = b.z + oz + (rnd() - 0.5) * 3;
      let h = 7 + rnd() * 6, glass = false;
      if (rnd() < f * 0.95) { h = 16 + rnd() * (10 + 60 * f * f); glass = rnd() < 0.5; }
      const cls = h < 14 ? 0 : h < 30 ? 1 : 2;
      lots.push({ x, z, w, d, h, cls, color: glass ? GLASS[(rnd() * 4) | 0] : PASTEL[(rnd() * PASTEL.length) | 0], roof: ROOF[(rnd() * 3) | 0] });
      addCollider(x - w / 2, x + w / 2, z - d / 2, z + d / 2, h, 'b');
    }
  }
  const unit = new THREE.BoxGeometry(1, 1, 1); unit.translate(0, 0.5, 0);
  const rowsByCls = [3, 6, 12];
  for (let cls = 0; cls < 3; cls++) {
    const list = lots.filter((l) => l.cls === cls);
    const fa = facade(4, rowsByCls[cls], 50 + cls);
    const mat = new THREE.MeshLambertMaterial({ color: 0xffffff, map: fa.map, emissive: 0xffffff, emissiveMap: fa.emi, emissiveIntensity: 0.12 });
    nightMats.push(mat);
    const mesh = inst(unit, mat, list.length, true);
    list.forEach((l, k) => setInst(mesh, k, l.x, 0.12, l.z, l.w, l.h, l.d, 0, l.color));
    scene.add(mesh);
    const caps = inst(unit, new THREE.MeshLambertMaterial({ color: 0xffffff }), list.length * 2, true);
    list.forEach((l, k) => {
      setInst(caps, k * 2, l.x, l.h + 0.12, l.z, l.w + 0.8, 0.6, l.d + 0.8, 0, 0x2a3040);
      setInst(caps, k * 2 + 1, l.x + l.w * 0.2, l.h + 0.72, l.z - l.d * 0.15, 3, 2.2, 3, 0, 0x555d72);
    });
    scene.add(caps);
  }
  // neon rims, corner light strips, antennas, hologram billboards
  const NEONHEX = [0x35e6ff, 0xff3fd0, 0x7a6bff, 0x35ffb0, 0xffd24a];
  const neonMat = new THREE.MeshBasicMaterial({ color: 0xffffff });
  const rims = inst(unit, neonMat, lots.length * 3, false);
  let kr = 0;
  const holos = [];
  lots.forEach((l, k) => {
    const nc = NEONHEX[(k * 7 + (l.cls * 3)) % NEONHEX.length];
    setInst(rims, kr++, l.x, l.h + 0.3, l.z, l.w + 1.0, 0.3, l.d + 1.0, 0, nc);
    if (l.cls >= 1) {
      const sx = (k % 2 ? 1 : -1), sz = (k % 3 ? 1 : -1);
      setInst(rims, kr++, l.x + sx * (l.w / 2 + 0.05), 0.12, l.z + sz * (l.d / 2 + 0.05), 0.35, l.h, 0.35, 0, nc);
    }
    if (l.cls === 2) {
      setInst(rims, kr++, l.x - l.w * 0.2, l.h + 1.0, l.z + l.d * 0.2, 0.3, 14, 0.3, 0, 0xff3355);
    }
    if (l.cls >= 1 && k % 4 === 0) holos.push(l);
  });
  rims.count = kr; scene.add(rims);
  const HOLO = ['NEXUS', 'AETHER', 'HYPERLOOP', 'ZENITH', 'NOVA-X', 'SYNTH', 'ORBIT', 'VOLT'];
  const holoMats = HOLO.map((t, i) => {
    const hex = NEON[i % NEON.length];
    const tx = canvasTex(512, 192, (x, w, h) => {
      x.clearRect(0, 0, w, h); x.fillStyle = 'rgba(5,10,30,0.55)'; x.fillRect(0, 0, w, h);
      x.strokeStyle = hex; x.lineWidth = 8; x.strokeRect(8, 8, w - 16, h - 16);
      x.shadowColor = hex; x.shadowBlur = 18; x.fillStyle = hex; x.font = 'bold 84px sans-serif'; x.textAlign = 'center'; x.textBaseline = 'middle';
      x.fillText(t, w / 2, h / 2 + 4);
      x.shadowBlur = 0; x.fillStyle = 'rgba(255,255,255,0.08)'; for (let y = 0; y < h; y += 6) x.fillRect(0, y, w, 2);
    });
    return new THREE.MeshBasicMaterial({ map: tx, transparent: true, side: THREE.DoubleSide, depthWrite: false });
  });
  const holoGeo = new THREE.PlaneGeometry(13, 4.9);
  holos.forEach((l, k) => {
    const m = new THREE.Mesh(holoGeo, holoMats[k % holoMats.length]);
    const alongX = k % 2 === 0, side = (k % 3 === 0) ? -1 : 1;
    if (alongX) { m.position.set(l.x + side * (l.w / 2 + 0.15), Math.min(l.h * 0.7, 30), l.z); m.rotation.y = side > 0 ? Math.PI / 2 : -Math.PI / 2; }
    else { m.position.set(l.x, Math.min(l.h * 0.7, 30), l.z + side * (l.d / 2 + 0.15)); m.rotation.y = side > 0 ? 0 : Math.PI; }
    scene.add(m);
  });

  // --- river, bridges ---
  const wz = (ZA() + ZB()) / 2, wLen = 2 * HALF + 700;
  const waterTex = canvasTex(128, 128, (x, w, h) => {
    x.fillStyle = '#0b4f86'; x.fillRect(0, 0, w, h);
    for (let k = 0; k < 160; k++) { x.strokeStyle = `rgba(80,240,255,${0.08 + Math.random() * 0.2})`; x.beginPath(); const px = Math.random() * w, py = Math.random() * h; x.moveTo(px, py); x.lineTo(px + 10 + Math.random() * 14, py); x.stroke(); }
  });
  waterTex.repeat.set(wLen / 20, BLOCK / 20);
  const water = new THREE.Mesh(new THREE.PlaneGeometry(wLen, ZB() - ZA()), new THREE.MeshPhongMaterial({ map: waterTex, shininess: 90, specular: 0x66ddff, emissive: 0x06335a, transparent: true, opacity: 0.94 }));
  water.rotation.x = -Math.PI / 2; water.position.set(0, 0.01, wz); scene.add(water);
  world.water = water; world.waterTex = waterTex;
  // collider segments between bridges + quay walls
  const segs = []; let xs = -HALF - 350;
  for (let i = 0; i <= N; i++) { segs.push([xs, line(i) - ROAD / 2]); xs = line(i) + ROAD / 2; }
  segs.push([xs, HALF + 350]);
  const quay = inst(unit, new THREE.MeshLambertMaterial({ color: 0x3a4256, emissive: 0x0a2a3a }), segs.length * 2, true);
  segs.forEach(([a, b], k) => {
    addCollider(a, b, ZA(), ZB(), 0.5, 'water');
    setInst(quay, k * 2, (a + b) / 2, 0, ZA() - 0.3, b - a, 0.8, 0.8, 0, 0x6b6b66);
    setInst(quay, k * 2 + 1, (a + b) / 2, 0, ZB() + 0.3, b - a, 0.8, 0.8, 0, 0x6b6b66);
  });
  scene.add(quay);
  const SL = 14, nb = (N + 1) * SL;
  const deck = inst(unit, new THREE.MeshLambertMaterial({ color: 0x2a2d3a }), nb, true);
  const rails = inst(unit, new THREE.MeshBasicMaterial({ color: 0x35e6ff }), nb * 2, false);
  let kd = 0;
  for (let i = 0; i <= N; i++) for (let s = 0; s < SL; s++) {
    const t0 = s / SL, t1 = (s + 1) / SL, z0 = ZA() + (ZB() - ZA()) * t0, z1 = ZA() + (ZB() - ZA()) * t1;
    const y0 = BRIDGE_H * Math.sin(Math.PI * t0), y1 = BRIDGE_H * Math.sin(Math.PI * t1);
    const len = Math.hypot(z1 - z0, y1 - y0), ang = -Math.atan2(y1 - y0, z1 - z0);
    const cz = (z0 + z1) / 2, cy = (y0 + y1) / 2;
    dummy.position.set(line(i), cy - 0.6, cz); dummy.rotation.set(ang, 0, 0); dummy.scale.set(ROAD, 0.6, len * 1.03); dummy.updateMatrix();
    deck.setMatrixAt(kd, dummy.matrix);
    for (const side of [-1, 1]) {
      dummy.position.set(line(i) + side * (ROAD / 2 - 0.2), cy, cz); dummy.rotation.set(ang, 0, 0); dummy.scale.set(0.4, 1, len * 1.03); dummy.updateMatrix();
      rails.setMatrixAt(kd * 2 + (side > 0 ? 1 : 0), dummy.matrix);
    }
    kd++;
  }
  scene.add(deck); scene.add(rails);

  // --- lamp posts, signals ---
  const lampPos = [];
  for (const b of land) for (const [sx, sz] of [[-1, -1], [1, -1], [-1, 1], [1, 1]]) lampPos.push([b.x + sx * (BLOCK / 2 - 2), b.z + sz * (BLOCK / 2 - 2)]);
  const poles = inst(new THREE.CylinderGeometry(0.1, 0.14, 6, 6), new THREE.MeshLambertMaterial({ color: 0x20242e }), lampPos.length);
  const lampMat = new THREE.MeshBasicMaterial({ color: 0x555555 });
  const heads = inst(new THREE.BoxGeometry(1.6, 0.22, 0.5), lampMat, lampPos.length);
  lampPos.forEach(([x, z], k) => { setInst(poles, k, x, 3, z, 1, 1, 1); setInst(heads, k, x, 6.05, z, 1, 1, 1); });
  scene.add(poles); scene.add(heads);
  world.lampMat = lampMat;

  const sigPoles = inst(new THREE.CylinderGeometry(0.1, 0.12, 5.4, 6), new THREE.MeshLambertMaterial({ color: 0x222222 }), nI);
  const sigHeads = inst(new THREE.BoxGeometry(0.55, 0.9, 0.55), new THREE.MeshBasicMaterial({ color: 0xffffff }), nI * 2);
  let kp = 0, kh = 0;
  for (let i = 0; i <= N; i++) for (let j = 0; j <= N; j++) {
    const x = line(i) + ROAD / 2 + 0.5, z = line(j) + ROAD / 2 + 0.5;
    setInst(sigPoles, kp++, x, 2.7, z, 1, 1, 1);
    setInst(sigHeads, kh++, x, 5.0, z, 1, 1, 1, 0, 0x22dd44);   // axis 'x'
    setInst(sigHeads, kh++, x, 4.0, z, 1, 1, 1, 0, 0xdd2222);   // axis 'z'
  }
  scene.add(sigPoles); scene.add(sigHeads);
  world.signals = { mesh: sigHeads, count: kh };

  // --- parks & trees ---
  for (const b of blocks) {
    if (b.t === 'park') {
      world.parks.push({ x: b.x, z: b.z });
      for (let k = 0; k < 14; k++) addTree(b.x + (rnd() - 0.5) * 50, b.z + (rnd() - 0.5) * 50, rnd() < 0.55);
    }
    if (b.t === 'city' || b.t === 'park') {
      for (const [sx, sz] of [[-1, -1], [1, -1], [-1, 1], [1, 1]]) if (rnd() < 0.5) addTree(b.x + sx * (BLOCK / 2 - 4), b.z + sz * (BLOCK / 2 - 4), true);
    }
  }

  // ===== Special structures =====
  const place = (id, name, x, z) => { world.places[id] = { id, name, x, z }; return world.places[id]; };
  const service = (id, name, x, z, kind, color) => { world.pois.push({ id, name, x, z, kind, color }); };
  const hub = (id, name, x, z) => { world.hubs.push({ id, name, x, z, color: 0xffd24a }); };
  const shop = (bx, bz, w, d, h, color, name, sbg, sfg, awning = 0xc0392b) => {
    const cz = bz - 8;
    B(S, w, h, d, color, bx, 0.1, cz); B(S, w + 1, 0.5, d + 1, 0x555555, bx, h + 0.1, cz);
    const sg = signMesh(name, Math.min(w * 0.8, 22), 4.2, sbg, sfg); sg.position.set(bx, h - 1.8, cz + d / 2 + 0.06); S.add(sg);
    B(S, w * 0.9, 0.3, 3, awning, bx, 3.6, cz + d / 2 + 1.5, { emissive: awning });
    B(S, 2.6, 3, 0.2, 0x0a1020, bx, 0.1, cz + d / 2 + 0.05, { emissive: 0x15405a });
    addCollider(bx - w / 2, bx + w / 2, cz - d / 2, cz + d / 2, h, 'b');
  };
  const coconutRing = (bx, bz, n) => { for (let k = 0; k < n; k++) addTree(bx + (rnd() - 0.5) * 54, bz + (rnd() - 0.5) * 54, true); };

  for (const b of blocks) {
    const { x: bx, z: bz } = b, fz = bz + 20;
    switch (b.t) {
      case 'hospital': {
        B(S, 40, 18, 26, 0xdfe9f5, bx, 0.1, bz - 6); B(S, 41, 0.6, 27, 0x35e6ff, bx, 18.1, bz - 6, { emissive: 0x1a8fa0 });
        const sg = signMesh('VITA MEDICAL', 24, 4.5, '#06122a', '#35ffd0'); sg.position.set(bx, 14, bz + 7.06); S.add(sg);
        B(S, 6, 1.6, 0.3, 0xd32f2f, bx - 12, 10, bz + 7.1); B(S, 1.6, 6, 0.3, 0xd32f2f, bx - 12, 8, bz + 7.1);
        addCollider(bx - 20, bx + 20, bz - 19, bz + 7, 18, 'b'); coconutRing(bx, bz - 20, 4);
        place('hospital', 'Vita Medical', bx, fz); service('hospital', 'Vita Medical', bx - 9, fz, 'heal', 0xff5577);
        world.respawn.hospital = { x: bx, z: bz + 26 }; break;
      }
      case 'police': {
        B(S, 36, 14, 24, 0x3a4668, bx, 0.1, bz - 6); B(S, 37, 0.6, 25, 0x2a6bff, bx, 14.1, bz - 6, { emissive: 0x1a3fcc });
        const sg = signMesh('NEXUS PD', 26, 4.2, '#06122a', '#5f8dff', 50); sg.position.set(bx, 10.5, bz + 6.06); S.add(sg);
        addCollider(bx - 18, bx + 18, bz - 18, bz + 6, 14, 'b'); coconutRing(bx, bz - 20, 4);
        place('police', 'Police HQ', bx, fz); world.respawn.police = { x: bx, z: bz + 26 }; break;
      }
      case 'chaya': {
        shop(bx, bz + 4, 14, 10, 5, 0xd9b25f, 'NOVA CAFE', '#14061f', '#ff3fd0', 0xff3fd0);
        B(S, 20, 6, 14, 0x55608a, bx - 20, 0.1, bz - 22); B(S, 20, 6, 14, 0x4a7f94, bx + 20, 0.1, bz - 22);
        addCollider(bx - 30, bx - 10, bz - 29, bz - 15, 6, 'b'); addCollider(bx + 10, bx + 30, bz - 29, bz - 15, 6, 'b');
        B(S, 22, 0.5, 14, 0x35e6ff, bx - 20, 6.1, bz - 22, { emissive: 0x1a8fa0 }); B(S, 22, 0.5, 14, 0xff3fd0, bx + 20, 6.1, bz - 22, { emissive: 0x991a80 });
        B(S, 3, 0.6, 1, 0x6d4c41, bx - 4, 0.1, bz + 14); B(S, 3, 0.6, 1, 0x6d4c41, bx + 4, 0.1, bz + 14);
        coconutRing(bx, bz, 5);
        place('chaya', 'Nova Café', bx + 9, fz); service('chaya', 'Nova Café', bx - 9, fz, 'cafe', 0x44ff88); hub('chaya', 'Story Missions', bx + 9, fz);
        world.spawn = { x: bx, z: bz + 26 }; break;
      }
      case 'boutique':
        shop(bx, bz, 32, 20, 8, 0x8a5fb0, 'STYLE LAB', '#14061f', '#ff9af0', 0xff3fd0); coconutRing(bx, bz, 4);
        place('boutique', 'Style Lab', bx - 9, fz); service('boutique', 'Style Lab', bx - 9, fz, 'clothes', 0xff77ff); break;
      case 'garage':
        shop(bx, bz, 34, 22, 7, 0x4a5f78, 'TURBO GARAGE', '#06122a', '#ffd24a', 0xffa000); coconutRing(bx, bz, 4);
        place('garage', 'Turbo Garage', bx + 9, fz); service('garage', 'Turbo Garage', bx - 9, fz, 'repair', 0x44aaff); hub('garage', 'Driving Challenges', bx + 9, fz); break;
      case 'spice':
        shop(bx, bz, 36, 22, 8, 0x4a7a78, 'CARGO HUB', '#06122a', '#35ffd0', 0x35ffd0); coconutRing(bx, bz, 4);
        for (let k = -2; k <= 2; k++) B(S, 3, 1.6, 2, [0x35e6ff, 0xff3fd0, 0x7a6bff, 0xffd24a, 0x35ffb0][k + 2], bx + k * 6, 0.1, bz + 12);
        addCollider(bx - 17, bx + 17, bz + 11, bz + 13, 2, 'b');
        place('spice', 'Cargo Hub', bx + 9, fz + 2); hub('spice', 'Delivery Jobs', bx + 9, fz + 2); break;
      case 'church':
        B(S, 16, 9, 26, 0xdde6f5, bx, 0.1, bz - 6); B(S, 8, 22, 8, 0xdde6f5, bx, 0.1, bz + 10);
        { const spire = new THREE.Mesh(new THREE.ConeGeometry(5.6, 8, 4), lam(0x35e6ff, { emissive: 0x1a8fa0 })); spire.rotation.y = Math.PI / 4; spire.position.set(bx, 26.2, bz + 10); S.add(spire); }
        B(S, 0.5, 4, 0.5, 0xffffff, bx, 30, bz + 10); B(S, 2.4, 0.5, 0.5, 0xffffff, bx, 32.2, bz + 10);
        B(S, 17, 1.2, 27, 0x35e6ff, bx, 9.1, bz - 6, { emissive: 0x1a8fa0 });
        addCollider(bx - 8, bx + 8, bz - 19, bz + 7, 10, 'b'); addCollider(bx - 4, bx + 4, bz + 6, bz + 14, 22, 'b'); coconutRing(bx, bz, 5);
        place('church', 'Aurora Spire', bx, fz); world.landmarks.push({ id: 'church', name: 'Aurora Spire', x: bx, z: bz, r: 28 }); break;
      case 'temple': {
        const walls = [[0, -26, 56, 1.2], [0, 26, 56, 1.2], [-27, 0, 1.2, 52], [27, 0, 1.2, 52]];
        for (const [ox, oz, w, d] of walls) { B(S, w, 3, d, 0x2a3350, bx + ox, 0.1, bz + oz, { emissive: 0x0a2a4a }); addCollider(bx + ox - w / 2, bx + ox + w / 2, bz + oz - d / 2, bz + oz + d / 2, 3, 'b'); }
        let y = 0.1; [[16, 4, 0x3a2a7a], [13, 4, 0x6a4fd0], [10, 4, 0x3a2a7a], [7, 3.5, 0x6a4fd0], [4, 3, 0x35e6ff]].forEach(([w, h, c]) => { B(S, w, h, w, c, bx, y, bz - 6); y += h; });
        { const cap = new THREE.Mesh(new THREE.ConeGeometry(3, 4, 6), lam(0xff3fd0, { emissive: 0xaa1a90 })); cap.position.set(bx, y + 2, bz - 6); S.add(cap); }
        addCollider(bx - 8, bx + 8, bz - 14, bz + 2, 20, 'b'); coconutRing(bx, bz, 4);
        place('temple', 'Quantum Pyramid', bx, bz + 33); world.landmarks.push({ id: 'temple', name: 'Quantum Pyramid', x: bx, z: bz, r: 32 }); break;
      }
      case 'fishnet': {
        coconutRing(bx, bz - 10, 4);
        for (const sx of [-7, 7]) { B(S, 0.7, 11, 0.7, 0x35e6ff, bx + sx, 0.1, bz + 20, { emissive: 0x1a8fa0 }); addCollider(bx + sx - 0.5, bx + sx + 0.5, bz + 19.5, bz + 20.5, 11, 'b'); }
        const arm = B(S, 0.5, 0.5, 15, 0xff3fd0, bx, 10, bz + 26, { emissive: 0x991a80 }); arm.rotation.x = 0.35; arm.position.y = 10.4;
        const net = new THREE.Mesh(new THREE.PlaneGeometry(12, 12, 12, 12), new THREE.MeshBasicMaterial({ color: 0x35e6ff, wireframe: true }));
        net.rotation.x = -Math.PI / 2; net.position.set(bx, 3.5, bz + 28); S.add(net);
        place('fishnet', 'Skyline Pier', bx, bz + 22); world.landmarks.push({ id: 'fishnet', name: 'Skyline Pier', x: bx, z: bz + 22, r: 22 }); break;
      }
      case 'lighthouse': {
        B(S, 14, 3, 14, 0x3a4668, bx, 0.1, bz);
        for (let s = 0; s < 6; s++) {
          const c = new THREE.Mesh(new THREE.CylinderGeometry(3.6 - s * 0.28, 3.9 - s * 0.28, 6, 12), lam(s % 2 ? 0x2a3350 : 0xff3fd0, s % 2 ? {} : { emissive: 0x991a80 }));
          c.position.set(bx, 3.1 + 3 + s * 6, bz); c.castShadow = true; S.add(c);
        }
        B(S, 6, 0.6, 6, 0x222222, bx, 39.4, bz);
        const lamp = new THREE.Mesh(new THREE.SphereGeometry(1.6, 10, 8), new THREE.MeshBasicMaterial({ color: 0xff3fd0 })); lamp.position.set(bx, 41.5, bz); S.add(lamp);
        world.lighthouseLamp = lamp;
        addCollider(bx - 7, bx + 7, bz - 7, bz + 7, 42, 'b'); coconutRing(bx, bz, 6);
        place('lighthouse', 'Beacon Tower', bx, bz + 18); world.landmarks.push({ id: 'lighthouse', name: 'Beacon Tower', x: bx, z: bz, r: 30 }); break;
      }
      case 'park':
        if (b.i === 3 && b.j === 5) {
          const pond = new THREE.Mesh(new THREE.CylinderGeometry(9, 9, 0.1, 24), new THREE.MeshPhongMaterial({ color: 0x18b0e0, emissive: 0x0a5a80, shininess: 90 }));
          pond.position.set(bx, 0.15, bz); S.add(pond); addCollider(bx - 9, bx + 9, bz - 9, bz + 9, 0.3, 'water');
          place('park', 'Central Park', bx, bz + 14); world.landmarks.push({ id: 'park', name: 'Central Park', x: bx, z: bz, r: 30 });
        }
        break;
    }
  }

  // trees (instanced)
  const trunkG = new THREE.CylinderGeometry(0.22, 0.32, 8, 6); trunkG.translate(0, 4, 0);
  const trunks = inst(trunkG, new THREE.MeshLambertMaterial({ color: 0x2a3042 }), palms.length, true);
  const fronds = inst(new THREE.ConeGeometry(3.0, 1.6, 6), new THREE.MeshBasicMaterial({ color: 0x35ffd0 }), palms.length, false);
  palms.forEach(([x, z], k) => { setInst(trunks, k, x, 0.1, z, 1, 1, 1, 0); setInst(fronds, k, x, 8.6, z, 1, 1, 1, k); });
  const lt = new THREE.CylinderGeometry(0.3, 0.45, 4, 6); lt.translate(0, 2, 0);
  const ltrunks = inst(lt, new THREE.MeshLambertMaterial({ color: 0x2a3042 }), leafy.length, true);
  const crowns = inst(new THREE.IcosahedronGeometry(2.6, 0), new THREE.MeshLambertMaterial({ color: 0x4a8cff, emissive: 0x2a3fcc, flatShading: true }), leafy.length, true);
  leafy.forEach(([x, z], k) => { setInst(ltrunks, k, x, 0.1, z, 1, 1, 1); setInst(crowns, k, x, 5.6, z, 1 + (k % 3) * 0.15, 1, 1 + (k % 2) * 0.2, k); });
  scene.add(trunks); scene.add(fronds); scene.add(ltrunks); scene.add(crowns);

  // distant hills
  for (let k = 0; k < 14; k++) {
    const a = (k / 14) * Math.PI * 2, r = 1000 + (k % 3) * 80, hh = 160 + (k * 37) % 120;
    const hill = new THREE.Mesh(new THREE.ConeGeometry(240 + (k % 4) * 40, hh, 7), new THREE.MeshLambertMaterial({ color: 0x3a2f7a, emissive: 0x120a40, flatShading: true }));
    hill.position.set(Math.cos(a) * r, hh / 2 - 6, Math.sin(a) * r); scene.add(hill);
  }

  // ===== Markers =====
  const addMarker = (o, color, kind, r = 2.4) => {
    const g = createMarker(color, r, kind === 'hub' ? 22 : 14); g.position.set(o.x, 0, o.z); scene.add(g);
    world.markers.push({ g, x: o.x, z: o.z, kind, data: o });
  };
  world.pois.forEach((p) => addMarker(p, p.color, 'service'));
  world.hubs.forEach((h) => addMarker(h, h.color, 'hub', 2.8));

  // ===== Collectible tokens =====
  const tokenPts = [];
  const tr = mulberry32(99);
  const cityBlocks = blocks.filter((b) => b.t !== 'water');
  while (tokenPts.length < 16) {
    const b = cityBlocks[(tr() * cityBlocks.length) | 0], side = (tr() * 4) | 0, t = (tr() - 0.5) * 44, e = BLOCK / 2 - 1.6;
    const x = side < 2 ? b.x + t : b.x + (side === 2 ? -e : e), z = side < 2 ? b.z + (side === 0 ? -e : e) : b.z + t;
    tokenPts.push([x, z]);
  }
  for (const i of [1, 3, 5, 7]) tokenPts.push([line(i) + 3, wz]);
  tokenPts.forEach(([x, z], k) => world.tokens.push({ id: k, x, z, y: groundY(x, z) + 1.4, taken: false }));
  const tokMesh = inst(new THREE.OctahedronGeometry(0.55), new THREE.MeshLambertMaterial({ color: 0x35ffee, emissive: 0x11aabb }), world.tokens.length);
  tokMesh.receiveShadow = false; scene.add(tokMesh); world.tokMesh = tokMesh;

  // ===== night emissive hooks =====
  world.setNight = (n) => {
    nightMats.forEach((m) => { m.emissiveIntensity = 0.1 + n * 1.0; });
    roadMats.forEach((m) => { m.emissiveIntensity = 0.45 + 0.75 * n; });
    lampMat.color.setRGB(lerp(0.2, 0.35, n), lerp(0.5, 1, n), lerp(0.55, 1, n));
    if (world.lighthouseLamp) world.lighthouseLamp.material.color.setRGB(1, lerp(0.3, 0.4, n), lerp(0.9, 1, n));
  };

  // ===== per-frame =====
  let tt = 0;
  world.update = (dt, player) => {
    tt += dt;
    waterTex.offset.x += dt * 0.004; waterTex.offset.y += dt * 0.002;
    for (const m of world.markers) {
      const d2 = (m.x - player.x) ** 2 + (m.z - player.z) ** 2, vis = d2 < 190 * 190;
      m.g.visible = vis; if (!vis) continue;
      m.g.userData.pillar.rotation.y += dt * 0.6;
      const s = 1 + Math.sin(tt * 3 + m.x) * 0.08; m.g.userData.ring.scale.set(s, s, 1);
    }
    for (let k = 0; k < world.tokens.length; k++) {
      const t = world.tokens[k];
      setInst(world.tokMesh, k, t.x, t.y + Math.sin(tt * 2 + k) * 0.2, t.z, t.taken ? 0.0001 : 1, t.taken ? 0.0001 : 1, t.taken ? 0.0001 : 1, tt * 1.5 + k);
    }
    world.tokMesh.instanceMatrix.needsUpdate = true;
  };
  return world;
}
