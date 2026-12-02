// ---------- Third-person camera: orbit on foot, chase behind vehicles, collision, shake ----------
import { clamp, lerp, wrapAngle, EXTENT } from './config.js';
import { pointBlocked } from './world.js';
import { input } from './input.js';

export function initCamera(G) {
  G.cam = { yaw: Math.PI, pitch: 0.34, dist: 5.4, off: 0, idle: 0, mode: 1, px: 0, py: 0, pz: 0, fov: 62 };
  G.camMode = 'foot'; G.shake = 0;
}

export function updateCamera(G, dt, snap) {
  const C = G.cam, p = G.player, v = p.veh, cam = G.camera, s = G.settings;
  const dx = input.camDX, dy = input.camDY; input.camDX = input.camDY = 0;
  const k = 0.0052 * s.sens;
  if (dx || dy) C.idle = 0; else C.idle += dt;
  if (!v) {
    C.yaw -= dx * k; C.off = 0;
  } else {
    C.off -= dx * k; C.off = clamp(C.off, -2.8, 2.8);
    if (C.idle > 1.6) C.off *= Math.exp(-2.5 * dt);
    const target = v.yaw + (v.speed < -2 ? Math.PI : 0) + C.off, e = wrapAngle(target - C.yaw);
    C.yaw += e * Math.min(1, dt * (snap ? 99 : (dx ? 20 : 4.2)));
  }
  C.pitch = clamp(C.pitch + dy * k * (s.invertY ? -1 : 1) * 0.8, -0.05, 1.15);
  if (input.pressedCam || (input.pressed && input.pressed.cam)) { input.pressed.cam = false; C.mode = (C.mode + 1) % 3; }

  const baseDist = v ? v.d.len * 0.75 + 3.4 : 3.2;
  const want = baseDist * [0.7, 1.0, 1.55][C.mode] * (v ? 1 + Math.min(0.35, Math.abs(v.speed) / 120) : 1);
  C.dist = lerp(C.dist, want, Math.min(1, dt * 4));

  const tx = v ? v.x : p.x, tz = v ? v.z : p.z, ty = (v ? v.y + 1.2 + (v.d.heavy ? 1.2 : 0) : p.y + 1.55);
  C.px = snap ? tx : lerp(C.px, tx, Math.min(1, dt * (v ? 12 : 22))); C.pz = snap ? tz : lerp(C.pz, tz, Math.min(1, dt * (v ? 12 : 22))); C.py = snap ? ty : lerp(C.py, ty, Math.min(1, dt * 8));

  const cp = Math.cos(C.pitch), sp = Math.sin(C.pitch), sy = Math.sin(C.yaw), cy = Math.cos(C.yaw);
  let dist = C.dist;
  // pull the camera in when buildings are in the way
  for (let t = 1.2; t <= C.dist; t += 0.7) {
    const x = C.px - sy * cp * t, z = C.pz - cy * cp * t, y = C.py + sp * t;
    if (pointBlocked(x, y, z)) { dist = Math.max(1.0, t - 0.8); break; }
  }
  let cx = C.px - sy * cp * dist, cz = C.pz - cy * cp * dist, cyy = C.py + sp * dist;
  cyy = Math.max(cyy, 0.5);
  G.shake = Math.max(0, G.shake - dt * 2.4);
  const sh = G.shake * G.shake * 0.5;
  cam.position.set(cx + (Math.random() - 0.5) * sh, cyy + (Math.random() - 0.5) * sh, cz + (Math.random() - 0.5) * sh);
  cam.lookAt(C.px + sy * 3, C.py + 0.1 - sp * 0.4, C.pz + cy * 3);
  const fov = 62 + (v ? Math.min(14, Math.abs(v.speed) * 0.35) : 0); if (Math.abs(cam.fov - fov) > 0.1) { cam.fov = lerp(cam.fov, fov, Math.min(1, dt * 3)); cam.updateProjectionMatrix(); }
}
