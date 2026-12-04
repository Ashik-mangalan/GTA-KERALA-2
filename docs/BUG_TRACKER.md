# Bug Tracker

| ID | Area | Description | Status |
|---|---|---|---|
| U-1 | Unity | Repo has no `ProjectSettings/`, no `.meta` files and no scenes; project cannot be opened directly, only by copying `Assets` into a new URP project | Open (by design of the current setup) |
| U-2 | Unity | 44× `FindObjectOfType`, 13× `FindObjectsOfType`, 7× `Rigidbody.velocity` are obsolete in Unity 6 (warnings) | Open — fix when Unity compile is available |
| U-3 | Unity | Input Manager (Old) required; HUD breaks under "Both"/new Input System only | Documented |
| W-1 | Web | Never rendered with real WebGL by Claude; visual or performance bugs unknown | Open — needs a phone test |
| W-2 | Web | Each APK build uses a new debug key, so updates require uninstalling the old APK | Open (add a fixed keystore secret to fix) |

## U-3: CS0103 'road' not in scope (GtaKeralaRegionSceneGenerator.cs:221) — Fixed (Integrated, not yet compiled)
Found by the first real Unity compile (user report). `CreateTrafficVehicle` used `road` from another method; now uses its own dark cabin material. Lesson: the CI Roslyn check only catches syntax, not semantic errors.
