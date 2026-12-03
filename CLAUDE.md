# CLAUDE.md — Coding rules for the Unity (C#) game

These rules are **strict** and apply to every C# script written for the open-world Android game in `unity/`.
(The browser/Capacitor prototype in the repo root is JavaScript and is not covered here.)

## 1. Engine & pipeline
- **Unity 6 LTS** (6000.0.x) with the **Universal Render Pipeline (URP)**.
- **Input approach: the legacy Input Manager (`UnityEngine.Input`)** — used consistently by every script. Do not mix in the new Input System package.
  - Desktop/Editor fallback: keyboard + mouse, always wrapped in `#if UNITY_EDITOR || UNITY_STANDALONE` … `#endif`.
  - Mobile: scripts never read UI widgets directly. They expose **public setter methods** (`SetMoveInput(Vector2)`, `SetThrottle(float)`, `RequestJump()`, …) that on-screen joysticks/buttons call. Raw touch (`Input.GetTouch`) is only used for camera look.
  - When keyboard and touch are both active, non-zero keyboard input wins.
  - Required setting: *Edit ▸ Project Settings ▸ Player ▸ Active Input Handling* = **Input Manager (Old)** or **Both**.
- Standard key bindings: WASD move/drive, Shift sprint, Space jump / handbrake, F enter/exit vehicle, R reset vehicle, mouse drag orbit.

## 2. Target platform: Android (APK)
- **No GC spikes in `Update` / `LateUpdate` / `FixedUpdate`:** no `GetComponent*`, `Find*`, `Camera.main`, `Instantiate`/`Destroy`, LINQ, string concatenation, `new` collections/arrays, or lambdas that capture variables.
- Cache references in `Awake`/`Start`. Use the `NonAlloc` physics APIs with preallocated buffers. Use `Input.GetTouch(i)`, never `Input.touches`.
- Anything spawned repeatedly (NPCs, traffic, bullets, FX, pickups) goes through an **object pool** (`SetActive`, not `Destroy`).
- Prefer events/timers over polling; throttle expensive checks (e.g. overlap scans every 0.1–0.2 s).
- Player pivot is at the **feet**; character visuals are children.

## 3. Build safety
- Any code using the `UnityEditor` namespace lives in an `Editor/` folder **or** is wrapped in `#if UNITY_EDITOR` … `#endif`. Android builds must never reference `UnityEditor`.
- Editor tools create assets under `Assets/Prototype/` (or the relevant feature folder), never inside runtime scripts.

## 4. Architecture
- Systems are decoupled with **C# events (`System.Action`)** and **interfaces** (`IDriveable`, `IDamageable`, …). Player, Vehicle, Camera and UI scripts never call each other's concrete classes.
- The only allowed concrete links are *orchestrators* that exist to glue systems together (e.g. `VehicleInteraction` holding serialized references to the player controller and the follow camera). Keep them small.
- Subscribe in `OnEnable`, unsubscribe in `OnDisable`. Static state must be reset with `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` (Enter Play Mode Options safe).
- One responsibility per script; scripts live under `Assets/Scripts/<Feature>/`; new gameplay code goes in the `Prototype` namespace (or the feature's namespace).

## 5. Code quality
- Must compile on the first pass with **zero warnings from obsolete Unity APIs**. Unity 6 names only: `FindFirstObjectByType` / `FindObjectsByType`, `Rigidbody.linearVelocity` / `angularVelocity`, `linearDamping` / `angularDamping`.
- Every serialized field: `[SerializeField] private`, grouped with `[Header]`, with `[Tooltip]`/`[Min]`/`[Range]` where useful.
- **Null-safety:** validate required references in `Awake`/`OnValidate` (log a clear error once and disable the component); use Unity-null checks (`if (x)`) before use; never assume `Camera.main` exists.
- `sealed` classes by default, `private` unless an API is needed, XML summary on every public member.
- Name events `OnSomethingHappened`; use `?.Invoke`.

## 6. Verification honesty
Report each feature with its real level: *Implemented → Integrated → Compiled → Tested → Playtested → Build verified*. Claude Code in the cloud cannot run Unity: code written here is at most **Integrated** (plus CI's Roslyn syntax check) until the user compiles and plays it on their machine.

## 7. Legacy code
The older `GtaKerala*` scripts predate these rules. When one is touched, bring it up to this standard (events/interfaces, no per-frame lookups) rather than copying its patterns.
