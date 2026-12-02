// ---------- Keyboard / mouse / touch input ----------
import { IS_MOBILE } from './config.js';

export const input = {
  moveX: 0, moveY: 0,          // -1..1 (x: right+, y: forward+)
  camDX: 0, camDY: 0,          // accumulated camera drag (pixels)
  jump: false, sprint: false, horn: false, brake: false,
  pressed: {},                 // one-frame events: act, pause, jump, cam
  touch: IS_MOBILE, enabled: true,
};

const keys = {};
const joy = { id: null, x: 0, y: 0 };
let sprintToggle = false;

export function consume(name) { const v = !!input.pressed[name]; input.pressed[name] = false; return v; }

export function initInput(canvas) {
  const $ = (id) => document.getElementById(id);
  window.addEventListener('keydown', (e) => {
    if (e.target && (e.target.tagName === 'INPUT' || e.target.tagName === 'SELECT')) return;
    if (!keys[e.code]) {
      if (e.code === 'KeyE' || e.code === 'Enter' || e.code === 'KeyF') input.pressed.act = true;
      if (e.code === 'Escape' || e.code === 'KeyP') input.pressed.pause = true;
      if (e.code === 'Space') input.pressed.jump = true;
      if (e.code === 'KeyC') input.pressed.cam = true;
      if (e.code === 'KeyM') input.pressed.map = true;
    }
    keys[e.code] = true;
    if (['Space', 'ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight'].includes(e.code)) e.preventDefault();
  });
  window.addEventListener('keyup', (e) => { keys[e.code] = false; });
  window.addEventListener('blur', () => { for (const k in keys) keys[k] = false; });

  // camera drag (mouse + touch on canvas)
  let dragId = null, lx = 0, ly = 0;
  canvas.addEventListener('pointerdown', (e) => {
    if (dragId !== null) return;
    dragId = e.pointerId; lx = e.clientX; ly = e.clientY;
    try { canvas.setPointerCapture(e.pointerId); } catch (_) { /* ignore */ }
  });
  canvas.addEventListener('pointermove', (e) => {
    if (e.pointerId !== dragId) return;
    input.camDX += e.clientX - lx; input.camDY += e.clientY - ly; lx = e.clientX; ly = e.clientY;
  });
  const endDrag = (e) => { if (e.pointerId === dragId) dragId = null; };
  canvas.addEventListener('pointerup', endDrag); canvas.addEventListener('pointercancel', endDrag);
  canvas.addEventListener('contextmenu', (e) => e.preventDefault());

  // virtual joystick
  const zone = $('joy'), knob = $('joyKnob');
  if (zone) {
    const R = 52;
    const setKnob = (dx, dy) => { if (knob) knob.style.transform = `translate(${dx}px,${dy}px)`; };
    zone.addEventListener('pointerdown', (e) => {
      e.preventDefault(); if (joy.id !== null) return; joy.id = e.pointerId;
      try { zone.setPointerCapture(e.pointerId); } catch (_) { /* ignore */ }
      move(e);
    });
    const move = (e) => {
      const r = zone.getBoundingClientRect(), cx = r.left + r.width / 2, cy = r.top + r.height / 2;
      let dx = e.clientX - cx, dy = e.clientY - cy; const d = Math.hypot(dx, dy);
      if (d > R) { dx = (dx / d) * R; dy = (dy / d) * R; }
      joy.x = dx / R; joy.y = -dy / R; setKnob(dx, dy);
    };
    zone.addEventListener('pointermove', (e) => { if (e.pointerId === joy.id) move(e); });
    const end = (e) => { if (e.pointerId !== joy.id) return; joy.id = null; joy.x = joy.y = 0; setKnob(0, 0); };
    zone.addEventListener('pointerup', end); zone.addEventListener('pointercancel', end);
  }

  // touch buttons
  const bind = (id, down, up) => {
    const el = $(id); if (!el) return;
    el.addEventListener('pointerdown', (e) => { e.preventDefault(); e.stopPropagation(); down && down(el); });
    const u = (e) => { e.preventDefault(); up && up(el); };
    el.addEventListener('pointerup', u); el.addEventListener('pointercancel', u); el.addEventListener('pointerleave', u);
  };
  bind('btnJump', () => { input.pressed.jump = true; input.jumpHeld = true; }, () => { input.jumpHeld = false; });
  bind('btnAct', () => { input.pressed.act = true; });
  bind('btnSprint', (el) => { sprintToggle = !sprintToggle; el.classList.toggle('on', sprintToggle); });
  bind('btnHorn', () => { input.hornHeld = true; }, () => { input.hornHeld = false; });
  bind('btnPause', () => { input.pressed.pause = true; });
  bind('btnCam', () => { input.pressed.cam = true; });
  bind('minimapWrap', () => { input.pressed.map = true; });
}

export function pollInput() {
  const k = keys;
  let mx = (k.KeyD || k.ArrowRight ? 1 : 0) - (k.KeyA || k.ArrowLeft ? 1 : 0);
  let my = (k.KeyW || k.ArrowUp ? 1 : 0) - (k.KeyS || k.ArrowDown ? 1 : 0);
  if (Math.hypot(joy.x, joy.y) > 0.08) { mx = joy.x; my = joy.y; }
  input.moveX = mx; input.moveY = my;
  input.jump = !!(k.Space || input.jumpHeld);
  input.brake = input.jump;
  input.sprint = !!(k.ShiftLeft || k.ShiftRight || sprintToggle);
  input.horn = !!(k.KeyH || input.hornHeld);
  if (k.KeyQ) input.camDX -= 6; if (k.KeyR) input.camDX += 6;
}
export function resetSprint() { sprintToggle = false; const b = document.getElementById('btnSprint'); if (b) b.classList.remove('on'); }
