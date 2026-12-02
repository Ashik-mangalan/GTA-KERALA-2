// ---------- Shared constants & helpers (no THREE dependency) ----------
export const N = 8;                 // blocks per side
export const BLOCK = 60;            // block size (m)
export const ROAD = 16;             // road width (m)
export const PITCH = BLOCK + ROAD;  // distance between road centre lines
export const HALF = (N * PITCH) / 2;
export const EXTENT = HALF + 150;   // playable limit
export const WATER_ROW = 3;         // block row j that is the backwater canal
export const BRIDGE_H = 2.6;

export const line = (i) => (i - N / 2) * PITCH;
export const blockX = (i) => (line(i) + line(i + 1)) / 2;
export const blockZ = (j) => (line(j) + line(j + 1)) / 2;

export const TAU = Math.PI * 2;
export const clamp = (v, a, b) => (v < a ? a : v > b ? b : v);
export const lerp = (a, b, t) => a + (b - a) * t;
export const smoothstep = (a, b, v) => { const t = clamp((v - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); };
export function wrapAngle(a) { while (a > Math.PI) a -= TAU; while (a < -Math.PI) a += TAU; return a; }
export const dist2 = (ax, az, bx, bz) => (ax - bx) * (ax - bx) + (az - bz) * (az - bz);
export const nearestIdx = (v) => clamp(Math.round(v / PITCH + N / 2), 0, N);
export const rand = (a, b) => a + Math.random() * (b - a);
export const randi = (a, b) => Math.floor(rand(a, b + 1));
export const pick = (arr) => arr[Math.floor(Math.random() * arr.length)];

export function mulberry32(a) {
  return function () {
    a |= 0; a = (a + 0x6d2b79f5) | 0;
    let t = Math.imul(a ^ (a >>> 15), 1 | a);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

export const IS_MOBILE =
  typeof window !== 'undefined' &&
  (('ontouchstart' in window) || (window.matchMedia && window.matchMedia('(pointer:coarse)').matches));

export function hexToRgb(h) { return [((h >> 16) & 255) / 255, ((h >> 8) & 255) / 255, (h & 255) / 255]; }

// Road graph helpers. Direction = [dx,dz]. Left-hand traffic (Kerala).
export const DIRS = [[1, 0], [-1, 0], [0, 1], [0, -1]];
export const leftOf = (d) => [d[1], -d[0]];
export function lanePoint(i, j, d, off = ROAD / 4) {
  const l = leftOf(d);
  return [line(i) + l[0] * off, line(j) + l[1] * off];
}

export const DEFAULT_SETTINGS = {
  volume: 0.6,
  shadows: !IS_MOBILE,
  draw: IS_MOBILE ? 1 : 2,        // 0 low 1 med 2 high
  pop: IS_MOBILE ? 1 : 2,         // population 0 low 1 med 2 high
  sens: 1,
  invertY: false,
};

export const OUTFIT_COLORS = {
  shirt: [0xe53935, 0x1e88e5, 0xfdd835, 0x43a047, 0xffffff, 0x212121, 0xff7043, 0x8e24aa],
  pants: [0x263238, 0x1a237e, 0x5d4037, 0x757575, 0xf5f5dc, 0x004d40],
  skin: [0xf1c27d, 0xe0ac69, 0xc68642, 0x8d5524, 0x5c3a1e],
  hair: [0x111111, 0x3b2a1a, 0x6d4c41, 0x9e9e9e, 0xc62828],
};
