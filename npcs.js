// ---------- Pedestrians: sidewalk walking, daily routine, crossings, reactions ----------
import { N, ROAD, WATER_ROW, line, clamp, wrapAngle, rand, pick, dist2, smoothstep, OUTFIT_COLORS } from './config.js';
import { resolveCircle } from './world.js';
import { makeHumanoid, animateHumanoid } from './player.js';
import { signalState } from './traffic.js';

const SW = ROAD / 2 + 1.5;            // sidewalk offset from road centre line
const nodePos = (n) => [line(n.i) + n.qx * SW, line(n.j) + n.qz * SW];
const blockOf = (n) => [n.qx > 0 ? n.i : n.i - 1, n.qz > 0 ? n.j : n.j - 1];
function validNode(G, n) {
  const [bi, bj] = blockOf(n);
  if (bi < 0 || bj < 0 || bi >= N || bj >= N) return false;
  return G.world.blockType[bi + ',' + bj] !== 'water';
}
function neighbours(G, n) {
  const out = [];
  const a = { i: n.qx > 0 ? n.i + 1 : n.i - 1, j: n.j, qx: -n.qx, qz: n.qz, kind: 'walk' };
  const b = { i: n.i, j: n.qz > 0 ? n.j + 1 : n.j - 1, qx: n.qx, qz: -n.qz, kind: 'walk' };
  const c = { i: n.i, j: n.j, qx: -n.qx, qz: n.qz, kind: 'cross', axis: 'z' };   // crossing the road that runs along z
  const d = { i: n.i, j: n.j, qx: n.qx, qz: -n.qz, kind: 'cross', axis: 'x' };   // crossing the road that runs along x
  for (const o of [a, b, c, d]) if (validNode(G, o)) out.push(o);
  return out;
}

const PALETTE = OUTFIT_COLORS;
function randomOutfit() { return { shirt: pick(PALETTE.shirt), pants: pick(PALETTE.pants), skin: pick(PALETTE.skin), hair: pick(PALETTE.hair) }; }

// density by hour: few at night, busy by day, commute peaks
function density(h) {
  if (h < 5) return 0.12; if (h < 7) return 0.12 + (h - 5) * 0.35; if (h < 9) return 0.85 + (h - 7) * 0.08;
  if (h < 17) return 1; if (h < 20) return 0.85; if (h < 23) return 0.85 - (h - 20) * 0.2; return 0.2;
}
export function routineLabel(h) {
  if (h < 5) return 'Asleep'; if (h < 9) return 'Commuting'; if (h < 12) return 'Working'; if (h < 14) return 'Lunch rush';
  if (h < 17) return 'Errands'; if (h < 21) return 'Evening stroll'; return 'Heading home';
}

export function initNpcs(G) {
  const list = [];
  const api = G.npcs = {
    list, spawnCd: 0,
    scare(x, z, r) {
      for (const n of list) if (n.active && n.state !== 'down' && dist2(n.x, n.z, x, z) < r * r) flee(n, x, z);
    },
    spawnFleeing(x, z) {
      const n = spawn(G, x, z, null); if (!n) return; flee(n, x - 1, z - 1);
    },
    hit(n, v) {
      if (n.state === 'down') return;
      n.state = 'down'; n.downT = 0; n.vx = Math.sin(v.yaw) * Math.abs(v.speed) * 0.6; n.vz = Math.cos(v.yaw) * Math.abs(v.speed) * 0.6;
      n.fall = 0; G.audio.crash(0.6);
      if (v.driver === 'player') {
        G.police.addHeat(Math.abs(v.speed) > 9 ? 22 : 12, 'Hit a pedestrian'); G.stats.peds++;
        api.scare(n.x, n.z, 18);
      }
    },
  };
}

function flee(n, fx, fz) {
  if (n.state === 'down') return;
  n.state = 'flee'; n.fleeT = rand(4, 7);
  const dx = n.x - fx, dz = n.z - fz, d = Math.hypot(dx, dz) || 1; n.fdx = dx / d; n.fdz = dz / d;
}

function spawn(G, x, z, node) {
  const n = {
    active: true, hidden: false, x, z, yaw: rand(0, 6.28), state: 'walk', node, next: null, wait: 0, t: 0, speed: rand(1.1, 1.7), phase: rand(0, 6), fleeT: 0, downT: 0,
    outfit: randomOutfit(), h: null, vx: 0, vz: 0, fall: 0, idleT: 0, home: Math.random(), wantStop: Math.random() < 0.35,
  };
  n.h = makeHumanoid(n.outfit, { lite: true }); n.h.group.position.set(x, 0, z); G.scene.add(n.h.group);
  G.npcs.list.push(n); return n;
}

function pickNext(G, n) {
  const opts = neighbours(G, n.node); if (!opts.length) return null;
  // bias toward continuing the same heading, avoid immediately turning around
  const cand = opts.filter((o) => !(n.prev && o.i === n.prev.i && o.j === n.prev.j && o.qx === n.prev.qx && o.qz === n.prev.qz));
  const walkOpts = (cand.length ? cand : opts);
  const walks = walkOpts.filter((o) => o.kind === 'walk');
  if (walks.length && Math.random() < 0.7) return pick(walks);
  return pick(walkOpts);
}

export function updateNpcs(G, dt) {
  const A = G.npcs, p = G.player, hour = G.env.hour;
  const base = [10, 22, 38][G.settings.pop];
  const target = Math.round(base * density(hour) * (G.env.cur.rain > 0.5 ? 0.6 : 1));
  const activeCount = A.list.filter((n) => n.active).length;
  A.spawnCd -= dt;
  if (A.spawnCd <= 0 && activeCount < target) {
    A.spawnCd = 0.15;
    for (let tries = 0; tries < 8; tries++) {
      const node = { i: (Math.random() * (N + 1)) | 0, j: (Math.random() * (N + 1)) | 0, qx: Math.random() < 0.5 ? 1 : -1, qz: Math.random() < 0.5 ? 1 : -1 };
      if (!validNode(G, node)) continue;
      const [x, z] = nodePos(node), d2 = dist2(x, z, p.x, p.z);
      if (d2 < 50 * 50 || d2 > 170 * 170) continue;
      spawn(G, x, z, node); break;
    }
  }
  const run = Math.hypot(p.vx, p.vz) > 5 && !p.veh;
  for (let k = A.list.length - 1; k >= 0; k--) {
    const n = A.list[k], d2 = dist2(n.x, n.z, p.x, p.z);
    const tooMany = activeCount > target + 4 && d2 > 70 * 70;
    if (d2 > 220 * 220 || tooMany || n.gone) { G.scene.remove(n.h.group); A.list.splice(k, 1); continue; }
    if (d2 > 140 * 140) { n.h.group.visible = false; continue; }   // freeze far NPCs cheaply
    n.h.group.visible = true;

    if (n.state === 'down') {
      n.downT += dt; n.fall = Math.min(1, n.fall + dt * 4);
      n.x += n.vx * dt; n.z += n.vz * dt; n.vx *= Math.exp(-3 * dt); n.vz *= Math.exp(-3 * dt);
      n.h.group.rotation.x = -n.fall * 1.5; n.h.group.position.set(n.x, 0.15 * n.fall, n.z);
      if (n.downT > 6) { n.state = 'flee'; n.fleeT = 5; n.fdx = rand(-1, 1); n.fdz = rand(-1, 1); n.h.group.rotation.x = 0; n.node = null; }
      continue;
    }
    // react to player vehicle horn / fast approach or runner
    if (n.state !== 'flee') {
      if (run && d2 < 3 * 3) { n.x += (n.x - p.x) * dt * 2; n.z += (n.z - p.z) * dt * 2; }
      if (p.veh && Math.abs(p.veh.speed) > 11 && d2 < 14 * 14) flee(n, p.x, p.z);
    }

    let vx = 0, vz = 0, spd = 0;
    if (n.state === 'flee') {
      n.fleeT -= dt; spd = 4.6; vx = n.fdx * spd; vz = n.fdz * spd;
      if (n.fleeT <= 0) { n.state = 'walk'; if (!n.node || true) n.node = nearestNode(G, n.x, n.z); n.next = null; }
    } else if (n.state === 'idle') {
      n.idleT -= dt; if (n.idleT <= 0) n.state = 'walk';
      if (G.env.night > 0.6 && n.idleT < 8) n.state = 'walk';
    } else if (n.state === 'wait') {
      // waiting to cross for a red light for cars
      const nx = n.next;
      if (!nx) n.state = 'walk';
      else if (signalState(n.node.i, n.node.j, nx.axis, G.clock + 2) === 'red' && signalState(n.node.i, n.node.j, nx.axis, G.clock + 6) === 'red') n.state = 'walk';
    }
    if (n.state === 'walk') {
      if (!n.node) n.node = nearestNode(G, n.x, n.z);
      if (!n.next) n.next = pickNext(G, n);
      if (n.next) {
        if (n.next.kind === 'cross' && !n.crossing) {
          // stop at the kerb until the cars' light is red
          const sig = signalState(n.node.i, n.node.j, n.next.axis, G.clock);
          const sig2 = signalState(n.node.i, n.node.j, n.next.axis, G.clock + 7);
          if (!(sig === 'red' && sig2 === 'red')) { n.state = 'wait'; }
          else n.crossing = true;
        }
        if (n.state === 'walk') {
          const [tx, tz] = nodePos(n.next), dx = tx - n.x, dz = tz - n.z, d = Math.hypot(dx, dz);
          spd = n.speed * (n.crossing ? 1.5 : 1) * (G.env.cur.rain > 0.5 ? 1.15 : 1);
          if (d < 0.6) {
            n.prev = n.node; n.node = n.next; n.next = null; n.crossing = false;
            if (n.wantStop && Math.random() < 0.12) { n.state = 'idle'; n.idleT = rand(8, 22); }
            // routine: late evening NPCs drift away (go home)
            if (hour >= 22 || hour < 5) n.speed = 1.9;
          } else { vx = (dx / d) * spd; vz = (dz / d) * spd; }
        }
      }
    }
    // integrate
    if (vx || vz) {
      n.x += vx * dt; n.z += vz * dt;
      if (d2 < 90 * 90 && n.state === 'flee') { const r = resolveCircle(n.x, n.z, 0.4); n.x = r.x; n.z = r.z; }
      n.yaw += wrapAngle(Math.atan2(vx, vz) - n.yaw) * Math.min(1, dt * 10);
      n.phase += spd * dt * 2.7;
    }
    n.h.group.rotation.set(0, n.yaw, 0); n.h.group.position.set(n.x, 0, n.z);
    animateHumanoid(n.h, n.phase, spd > 0.1 ? Math.min(0.9, spd * 0.2) : 0);
    if (n.state === 'flee') { n.h.armL.rotation.x = -2.4 + Math.sin(n.phase * 2) * 0.4; n.h.armR.rotation.x = -2.4 - Math.sin(n.phase * 2) * 0.4; }
  }
}

function nearestNode(G, x, z) {
  let best = null, bd = 1e9;
  const ci = clamp(Math.round(x / (ROAD + 60) + N / 2), 0, N), cj = clamp(Math.round(z / (ROAD + 60) + N / 2), 0, N);
  for (let i = Math.max(0, ci - 1); i <= Math.min(N, ci + 1); i++) for (let j = Math.max(0, cj - 1); j <= Math.min(N, cj + 1); j++)
    for (const qx of [-1, 1]) for (const qz of [-1, 1]) {
      const node = { i, j, qx, qz }; if (!validNode(G, node)) continue;
      const [px, pz] = nodePos(node), d = dist2(px, pz, x, z); if (d < bd) { bd = d; best = node; }
    }
  return best || { i: 1, j: 1, qx: 1, qz: 1 };
}
