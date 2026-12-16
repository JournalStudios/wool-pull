# Unity Mobile Project Guidelines (Android first, iOS second)

**Specs:** Unity 6000.3.19f1 | C# | URP 17.3 (3D template, `Mobile_RPAsset`) | Input System 1.19 | DOTween Pro.
**Do not** convert the render pipeline, change Unity version, or touch Packages/ProjectSettings unless asked.

## Scenes
- **Flow:** `Splash` → `MainMenu` → `Gameplay` (all under `Assets/Game/Scenes/`).
- **Editor hotkeys:** `F1` Splash, `F2` MainMenu, `F3` Gameplay (`Assets/Game/Editor/SceneShortcuts.cs`, menu `EditorUtilities/`). Keep these paths in sync if a scene is renamed or moved.
- **Play-mode debug keys (Editor / Development builds only):** `R` restart level, `F` force fail, `W` force win (`DebugHotkeys` on the `Gameplay` object).
- **Cheat / QA menu (all builds):** 8 quick taps on the HUD "Level" label -> password `20252026` (asked once per device) -> Developer Menu. Editor: `F12` opens it directly. Win, Fail, Prev / Next / Go to Level, Restart, Reset Progress, +1 Slot, Auto-rotate, FPS 60/30, Power-ups +3, QA auto-play 1x/2x/3x (`Assets/Game/Scripts/Cheats/`). Every new feature that QA needs should get a button here.
- **Audio (same layout as Sand Truck):** `AudioLibrarySO` (`Assets/Game/Data/AudioLibrary`) holds every sound + music with volume / pitch / variance / min interval; `GameFeedback` listens to gameplay + UI events and plays through the static `SoundManager` event hub; `AudioSystem` (pooled sources, music fades). New sound = add a `SoundDef` to the library and one handler in `GameFeedback` - gameplay code only raises events. All clips are CC0 - keep `Assets/Game/Audio/CREDITS.txt` up to date.
- **Haptics (same layout as Sand Truck):** `HapticConfig` SO (`Assets/Game/Data/HapticConfig`) picks a `HapticKind` per moment (tap, pop, collect tick + its min interval, win, fail, UI click); `GameFeedback` plays them through `HapticPlayer`, the ONLY class that calls the **MOST Haptic Feedback** SDK (`Assets/MOST_HapticFeedback`, Asset Store, same as Sand Truck; Android + iOS, editor = no-op; every call try/catch). The player's switch is `AudioPrefs.Vibration` (`pref_vibration`), mirrored into the SDK's own toggle.
- **Settings popup (Sand Truck layout):** HUD gear -> `SettingsController` (on the UI root) opens `Canvas_Settings` (`SettingsPanel` + 3 `SettingsToggleView`: Sound / Music / Vibration, Restart, Close); the game is paused while it is open. Restart lives here, not on the HUD.
- **UI look (Sand Truck layout, knitted):** Sand Truck's panels / ribbon / buttons turned into our own yarn style: raspberry instead of blue, cream panels, knit texture, stitched thread line, yarn balls. Sprites in `Assets/Game/Art/UI/Yarn` are WRITTEN by `Tools/yarn_ui.py` from `Tools/ui_source` (change `ACCENT_HUE` there for another colour, run it, let Unity re-import; sizes stay native). Feature pictures are photos of our prefabs: `Thread Puzzle/UI/Render Yarn Icons`, then `yarn_ui.py`. Power-up icons (`yarn_icon_*`) are our own 3D renders: `Tools/booster_icons.py` in Blender (command in the file), then `yarn_ui.py`; undo = yellow yarn arrow, shuffle = cyan + orange yarn arrows, +1 Slot = green spool over an empty lavender socket. A new power-up icon is made there too: one clear shape, its own colour against the raspberry button, same plum outline, clear of the count badge. `Thread Puzzle/UI/Apply Yarn UI` placed it in the scene (runs once, skips a built scene). Font: Lilita One (`Assets/Game/Art/Fonts`, SIL OFL - keep `LilitaOne-OFL.txt`), screen texts use the crisp static `LilitaOne UI SDF` (wide border, 16x edges) with `LilitaOne Outline Plum` for white outlined text (thickness: `YarnUiBuilder.Font.cs`, then `Thread Puzzle/UI/Sharpen UI Text`), `LilitaOne Badge` for spool numbers. The older purple / gold `ui_*` sprites, `Tools/ui_art.py` and `Apply Casual UI Style` are no longer used by the screens. "WELL DONE!" / "NEW FEATURE!" and the Sound / Music / Haptics labels are drawn into the sprites.
- **Full spool (from the same reference video):** badge 0 -> waits 0.1 s -> swells a little -> lifts out of the socket and shrinks (0.2 s, `GameConfig` Spool Pop) -> bursts into 60 solid dots of its colour that spread and fade (`YarnFx` PopRing). Sound + haptic play with the burst; the slot frees when the spool is gone.
- **Spool winding = a real roll + a tiny scale pulse per cube (`GameConfig` Fill Punch 0.025, half of the first version):** while a spool fills it turns, and the yarn is ONE spiral strand (mesh on `Visual/Coils`, crooked turns in 5 rows, top -> bottom: `YarnSpiral` 10 turns, `YarnSpiralFast` 20 turns for spools with 30+ cubes; more turns = faster roll, about 0.3 s per turn on big spools like the reference) that shows exactly as far as the spool has turned, so the strand's end always sits under the thread (`SpoolWinding` on the Spool prefab). It turns ONLY around its own Y axis - no tilt, lean or wobble (developer's choice). The crooked turns are what make the turning visible - don't straighten them. The hook moment is haptic only. Spiral shape: `SpoolWindingBuilder` + `CoilMesh.BuildSpiral` (its turns / heights must match the prefab's `SpoolWinding` Spirals list). Soft yarn textures / coil mesh: `Thread Puzzle/Art/Generate Soft Yarn`. Soft SFX are synthesised by `Tools/soft_sfx.py`.
- **Thread look:** `ThreadLine` is pulled taut (Slack on the prefab) and gets a wind wave from the `ThreadWaveConfig` SO (`Assets/Game/Data/ThreadWave`: amplitude, wave count, speed, gust speed / strength), shared by every thread. When a spool starts pulling, the thread shoots from the cube down to it (`ThreadLine` Attach Duration) and the spool "hooks" it: `HapticConfig` Thread Hook (event `GameplayController.ThreadHooked`).
- **Sand Truck look (colours + background):** everything lives in `Assets/Game/Art/SandTruck`. `Source/` = untouched copies of Sand Truck's `SandTruck/Pastel Truck` shader and `PASTEL_*` truck materials (don't edit); `Materials/` = this game's versions built from them, used by `YarnPalette` (`Spool_*`, `SpoolFade_*`, `Cube_*`, `Coil_*`). Spools, cubes and coils all use `ThreadPuzzle/Pastel Yarn` (same paint colours and maths + knit texture + opacity). Cream = PASTEL_SKIN, Black = PASTEL_GREY, Brown is ours (Sand Truck has no brown truck). Rebuild: `Thread Puzzle/Art/Apply Sand Truck Colours` (overwrites `Materials/`). The old `Plastic_*` / `Yarn_*` / `YarnWound_*` materials are unused but kept; the older "Generate" art menus point the palette back at them.
- **Lighting (studio look, no realtime shadows):** all in `ThreadPuzzle/Pastel Yarn`, tuned in `SandTruckLook` (`SpoolLight`, `CubeLight`, `Light`): key light from the upper left, rim, blue ground bounce, gloss (spools), hue-rich shade, fake occlusion (cube seams, spool waist, figure height). The Directional Light does NOT affect cubes / spools / coils (it still lights the thread, features and sockets). Slow-changing parts are per vertex; keep it that way - the look costs about the same as before it was added (desktop timing, within ~2 %). Spools have a `ContactShadow` quad (`Materials/SpoolShadow`, must draw before the see-through back spools).
- **Raised wool on the cubes:** `Tools/wool_tex.py` builds ONE height field per cube face (2 V columns x 4 rows of plump overlapping stitches) and bakes shade + height (`Art/Generated/Wool_Cube.png`) and normals (`Wool_Cube_Normal.png`) from it, so light and depth always agree. `ThreadPuzzle/Pastel Yarn` keyword `_WOOL_RELIEF` adds relief light + parallax (cubes only: `Cube_*`, hidden cubes `Cube_Hidden`). Change stitch size / plumpness in the script, run it, then `Apply Sand Truck Colours`. Don't go back to the two-tone `Knit_*` maps: they read as paint. **No flicker while turning:** a cube is only 30-50 px wide on a phone, so lines thinner than ~2 px blink. The knit fades into one soft even shade at the cube edge (`SEAM`, `SEAM_SHADE`), creases are blurred (`SOFT_NORMAL`, `SOFT_SHADE`), maps are Trilinear. Don't sharpen these or add a bright lip / thin line at the edge.
- **Grading:** Global Volume uses `Art/SandTruck/SandTruckGrading` (contrast 9, saturation 9.4; tonemapping / vignette / bloom explicitly OFF, because the pipeline's default profile turns them on and washes the colours out).
- **Background:** Sand Truck Level 1: ground (`Materials/SandTruckGround`) on the scene's `Background` quad, tinted darker than Sand Truck (0.67, 0.70, 0.77 = `GroundTint`) so cubes and spools stand out, plain - the developer does NOT want Sand Truck's props (bridge, boxes...). Waiting back spools: opacity 0.82 (`SandTruckLook` Faded Alpha) + number alpha 0.85 (Spool prefab Dim Text Alpha). The old purple gradient (`Art/Generated/Background.png`, material `Background`) is kept but unused.
- **Levels:** 50 levels in `Assets/Game/Resources/Levels/` (figures in `Assets/Game/Levels/Figures/`). After changing a level, run QA auto-play on it to prove it can still be won. Levels 13-50 come from `Thread Puzzle/Levels/Build Levels 13-50` (`Editor/Levels/LevelPlans.cs` = the table, `FigureLibrary.cs` = original pixel figures + layered 3D shapes, `LevelFeatures.cs` = feature placement). It SKIPS levels whose prefab exists (delete a prefab to rebuild it); hand edits on built levels are safe.
- **Level features (one new every 7 levels, each with a NEW! intro):** Mystery 11, Frozen 13 (ice melts as N cubes are collected), Chained 20 (snaps when a spool is taken from the next column), Linked 27 (pair goes to the rack together, needs 2 slots), Key & Lock 34 (pulling the key cube flies a key to the front-most locked spool), Hidden 41 (grey cubes show their colour when a neighbour is pulled; not pullable before). Data: `SpoolEntry` flags + `LevelHandler` Key / Hidden Cells. Rules: `SpoolTray.Features`, `VoxelFigure.Features`, `GameplayController.Features`; visuals from `Thread Puzzle/Art/Build Feature Visuals`. Locks sit at the BACK of a column and keys never use a colour that waits behind a lock (deadlock). Power-ups: Shuffle leaves special spools in place, Undo returns linked pairs together.
- **Tutorials:** `Data/FeatureTutorials` (level, title, text, icon) -> `TutorialController` shows the NEW! popup (game paused) once per device (`tut_<Feature>`), then a hand points at the feature until the player acts. Built by `Thread Puzzle/UI/Build Feature Tutorials`; cheat "Tutorials reset".
- **Never hangs:** stuck (every front spool blocked / pair can't fit, nothing pulling) = fail; spools that can't SEE any exposed cube of their colour for `GameConfig` Force Pull Delay pull the nearest one anyway. Trap levels (17, 23, 29, 35, 40, 46, 50) use a 4-slot rack (35: 5) and were checked with bots: wrong order fails, right order wins.
- **Failable levels:** a level fails when the rack is full and no racked spool has an exposed cube of its colour (or when nothing can move, see above). Flat 2-deep figures (Levels 1-11) can't fail even with wrong picks. Level 12 (Surprise Cube, 6x6x6) is layered: red/yellow shell, blue inner layer, green core - picking the blue/green spools first fills the rack and fails; outer colours first wins. Its columns are hand-placed (not the generator) to keep that trap.
- **Mystery spools (from Level 11):** tick `Mystery` on a spool entry in a level's columns. It waits under a silver "?" cloth (`MysteryCover` on the Spool prefab, body hidden so no colour leaks) with a glint sweeping over it every 4 s. As it moves to the FRONT of its column the cloth rises, its hem flares out and it fades in 0.36 s with sparkles (timing measured on the developer's reference video: `GameConfig` Mystery Reveal Delay 0.03, rest on `MysteryCover` + `Art/Mystery/MysteryCloth*.mat`, shader `ThreadPuzzle/Mystery Cloth`). A mystery that starts at the front is shown at once. Mesh / particles: `Thread Puzzle/Art/Build Mystery Cloth + Pop Dots`. Event `GameplayController.MysteryRevealed` -> `AudioLibrary` Mystery Reveal + `HapticConfig` Mystery Reveal. Level 11 (Gift Box) has 3.

## Layout (set by the developer - do NOT change without asking)
- **Camera:** position (0, 1, -10), rotation (0, 0, 0), FOV 60.
- **`Gameplay` root (Gameplay scene):** position (0, **-0.64**, 0). Moves the whole level, rack, tray, spools and effects together.
- **Level prefab anchors** (`Level_1` and `Level_Template`, local to the level root):
  - `FigurePivot` (-0.02, **3.05**, 0.08), rotation (6, 0, 0). The Y rotation is auto-rotate at runtime, and the pull lean (`GameConfig` Pull Lean Speed / Smoothing / Spool Bias) turns pulled cubes - and a waiting spool's hidden cube (seek) - toward the camera; after the first pull the figure stays still (Auto Rotate After Pull OFF, like the reference) - never save any of it.
  - `RackAnchor` (0, 0, 0) - rack sockets row.
  - `TrayAnchor` (0, -1.6, 0) - front row of the spool tray.
- **LevelHandler spacing:** Rack Slot Spacing 0.8, Tray Column Spacing 0.8, Tray Row Spacing 0.72, Spool Pitch -28.
- New levels copy these from `Level_Template`. Anything placed in world space (e.g. the thread tube mesh) must convert to local space, because `Gameplay` is not at the origin.

## Architecture & Logic
- **Pattern:** Manager-Service-Controller. Follow SOLID principles.
- **Levels are PREFABS, not scenes (SOLID/SRP rule):** ONE Gameplay scene only. Every level is a prefab under `Resources/Levels/` and is lazy-loaded via `Resources.Load` so only the CURRENT level sits in memory. `LevelManager` does ONLY loading/unloading + progression (single responsibility); `LevelHandler` sits on the level prefab root and only EXPOSES that level's parts (bounds, spawn points, camera framing). All per-level tweaks are edited ON THE LEVEL PREFAB — never hardcoded in scenes, managers, or code.
- **Strict Rule:** ZERO Singletons in GAME code. **Only one exception: 3rd-party SDK wrappers** (GameAnalytics/Firebase/AppLovin etc.) - their own design is static/persistent, so a DontDestroyOnLoad bootstrap + singleton is allowed there. **Guardrail:** the singleton stays ONLY INSIDE the SDK wrapper layer - game code NEVER calls `.Instance`. Game code only raises its own events; the SDK wrapper listens to those events and forwards them to the SDK.
- **Questions and choices = 1-click options:** Whenever you need a decision or present solution options, ask through clickable options, recommended option first with "(Recommended)" — never as a plain-text list requiring a typed answer.
- **NEVER assume a user change is a mistake:** If an asset, prefab, scene, or value looks "wrong" or unexpected, it may be an intentional change by the developer. Do NOT "repair", revert, or regenerate it on your own judgement — ASK FIRST, always.
- **NEVER change the existing experience without permission:** Only change what the task asks for. Any existing feel/behaviour the player already sees (animations, timings, tweens, sizes, feedback, sounds, flow) must stay EXACTLY as it was unless explicitly asked to change. Stop and ask first if a side-effect is unavoidable.
- **Camera / scale / layout are the user's - never touch without asking:** Never change a level's camera (position, rotation, FOV, framing config), the level root's position/scale, or a level's grid/board layout (origin, spacing, rows/columns) on your own - not even to make more objects fit. Anything in that area: ASK FIRST.
- **Designer prefab edits are SACRED:** Any manual tweak made in a prefab (sizes, scales, positions, counts, any serialized value) is the source of truth. Editor tools / builders must NEVER overwrite an existing prefab.
- **Reusable pieces = ONE prefab:** Anything that appears in more than one level or scene (obstacles, props, signs, blockers, etc.) is ONE prefab under `Assets/Game/Prefabs/`, and every level uses an INSTANCE of it - never a pasted or unpacked copy. A level instance overrides only its placement (position / rotation / scale); look, sorting, materials and behaviour values are changed in the prefab once, so every level updates together. When adding a new repeated piece, make the prefab first; when finding loose copies, swap them for instances, keep each level's placement and remap every reference.
- **Data:** Use ScriptableObjects for Configs, Audio, Levels, Settings, Rewards, etc.
- **Events:** Prefer event-driven architecture over `Update` loops.

## Boosters / Power-Ups
- **Built:** +1 Slot (unlock Lv 3), Undo (Lv 5), Shuffle (Lv 8) - data in `Assets/Game/Data/BoosterCatalog` (icon, unlock level, free start count 3, saved as `booster_<Type>` in PlayerPrefs). Buttons: one row along the bottom edge of the HUD (`BoosterController` + 3 `BoosterButtonView`, built by `Thread Puzzle/UI/Build Power-up Buttons`); tray and camera untouched, so on 3-row levels the last (faded) tray spool sits partly behind them - the user chose this. Gameplay in `GameplayController.Boosters.cs`: +1 Slot only while the rack has < `GameConfig` Max Booster Rack Slots (6, screen width); Undo sends back the last racked spool that has pulled nothing; Shuffle re-deals the tray (mystery "?" stays covered unless it lands at the front). Empty = green "+" (no shop yet). Cheat: "Power-ups +3".
- **One at a time:** Only ONE booster may be active at once. While it runs, every booster button is dimmed (lower alpha + not interactable) so the player sees they can't be tapped; they return to full opacity only when the active one has fully finished. Every new booster uses this same busy/dim flow.
- **New feature or blocker = ask how boosters interact:** Whenever a new feature, mechanic, or blocker is added, ASK the user — with 1-click options — how EACH existing booster should behave with it (allowed? blocked? special effect?) before implementing.

## Levels & Tutorials
- **Level changes must keep its tutorial working:** whenever a level's layout, colours, blockers or order change, check that level's tutorial steps (targets, text like "Tap the red one", triggers, booster steps). If the change affects the tutorial, update the tutorial too, then play it once to confirm it runs to the end.
- **Placed level objects are the user's:** once the position of a level object is set by the designer, never move it on your own - not even to fix a visual problem. Fix it another way (size, timing, code) or ASK FIRST.
- **Art edges are smooth, never pixelated:** when generating shapes/art for a level, build them geometrically (exact circles, rounded rects, smooth curves) from the mockup's measurements - never copy a mockup pixel by pixel.

## Crash & ANR Free (Mobile-Critical)
- **An SDK must never crash the game:** Every 3rd-party SDK call (init, track, show, load) goes in try-catch — if the SDK breaks, just `Debug.LogWarning` and the game keeps running normally. No game flow may depend on an SDK SUCCEEDING.
- **Never block the main thread (the real cause of ANRs):** No synchronous network/IO/wait on gameplay or boot. SDK init is non-blocking; splash/loading must NOT wait for any SDK — show a fixed min-time and move on.
- **Unity objects from native/SDK callbacks:** Marshal callbacks touching the Unity API to the main thread (or raise C# events listened to on the main thread).
- **Null/wiring guards in every bootstrap:** If a config/reference is missing, log + gracefully skip — never let boot break with a NullReference.
- **Tween/callback lifecycle:** Keep every long/delayed/looping tween in a field and Kill it in OnDestroy; unsubscribe from static events in OnDisable/OnDestroy to prevent destroyed-object access (crash/leak).
- **Third-party crash escape hatches:** If an SDK has a known crash trigger (e.g., ad adapters missing IDs), write a note/tooltip right where that value is set.

## Code Style & Naming
- **Naming:** `PascalCase` (Classes, Methods, Properties), `camelCase` (local vars), `_camelCase` (`[SerializeField]` private vars).
- **Access:** Never use `public` if `[SerializeField] private` works. Prefer `readonly`. Avoid `static`.
- **Structure:** Modular, small reusable methods. No giant classes or code duplication.
- **Cache over Search:** Never use FindObjectOfType - cache or use injection instead.
- **Magic Numbers:** Don't use hardcoded values like -1, 0 etc. - use constants or variables.
- **Class Size:** Scripts should be limited to under 600 lines.
- **Tooltip on EVERY Inspector value:** Every field that shows in the Inspector gets a `[Tooltip("...")]` stating what it does, its unit, and what changing it does. Visible code-only fields get "Runtime state - set by code while playing, don't edit." Keep `[Header]` above `[Tooltip]`.

## Compiler Hygiene (Visual Studio warnings at ZERO)
- **Never use obsolete APIs (Unity 6):**
  - `FindObjectOfType<T>()` / `FindObjectsOfType<T>()` are BANNED — use `FindAnyObjectByType<T>()` or `FindFirstObjectByType<T>()`; for lists use `FindObjectsByType<T>(FindObjectsSortMode.None)`.
  - TMP: `enableWordWrapping` is BANNED — use `textWrappingMode = TextWrappingModes.NoWrap`.
- **UNT0022:** Don't set `transform.position` and `transform.rotation` separately — use `transform.SetPositionAndRotation(pos, rot)`.
- **IDE0090:** Use target-typed new when the type is on the left: `List<int> x = new();` — NOT `new List<int>()`. (Exception: compound expressions).
- Keep these rules in mind when writing new code. Do NOT touch third-party folders to fix their warnings.

## Unity & Mobile Performance
- **Caching:** Cache components early. Always prefer `TryGetComponent`.
- **Banned in Gameplay/Loops:** `FindObjectOfType`, `GameObject.Find`, `GetComponent`, LINQ, and ANY garbage allocation.
- **Optimization:** Object Pooling ONLY (No Instantiate/Destroy in gameplay). Minimize Coroutines and Physics. Optimize draw calls, batches, and battery.
- **Garbage:** Code should be garbage-free.

### Zero-GC Rules (Mobile Critical)
- **Per-frame = 0 allocation:** NEVER `new` in `Update`/`LateUpdate`/`FixedUpdate` or per-frame coroutines. No `List`/`HashSet`/array, `WaitForSeconds`, closures/lambdas, or string concat/interpolation.
- **Hot methods returning collections:** Don't return a new list. Fill the caller's **cached buffer**: `void Foo(List<T> buffer)`. Keep cached buffers as `private readonly` fields.
- **Cache `WaitForSeconds`:** Don't `new` per call.
- **`foreach`:** Use concrete types (`List`/`Dictionary`/`HashSet`) for struct enumerators (alloc-free). `foreach` over interfaces **boxes** — use index loops instead.
- **Pools:** Instantiate ONLY once, then reuse. Keep pool roots parented SEPARATELY above the gameplay root so level rebuilds don't destroy them.
- **Per-frame vs per-event:** Per-FRAME zero-alloc is mandatory. Per-EVENT (one tap/action) 1-2 small allocations are fine.
- **String/UI:** Set text only when the value CHANGES. Avoid layout rebuilds.
- **Verify:** Measure differences with `GC.GetTotalMemory` in isolated micro-benches.

## UI (Canvas) Guidelines
- **Structure:** Separate Canvas per UI screen (Win, Fail, Settings, HUD). Dedicated scripts per Canvas.
- **ONE Canvas = ONE prefab (two developers, no conflicts):** Every Canvas is its own prefab `Assets/Game/Prefabs/UI/Canvas_<Name>.prefab`; the scene only holds an INSTANCE of it under `UI`. Never build or leave a loose Canvas in a scene.
  - Edit a screen ONLY in Prefab Mode (open the prefab), never on the scene instance - one developer per Canvas prefab at a time, so two people can work on two screens and never touch the same file.
  - The scene instance may override ONLY: on / off, the root's own transform, and links to other scene objects (e.g. `_gameplay`, `_levelManager`). Anything else is applied to the prefab.
  - New screen = new `Canvas_<Name>` prefab + its instance under `UI`. Don't merge two screens into one Canvas prefab. A part used on several screens (button, toggle, badge) is its own nested prefab.
  - Editor tools that change UI must change the prefab file (`PrefabUtility.LoadPrefabContents`), not the scene.
  - Prefabs are saved ACTIVE (so the screen is visible when opened); the scene instance is switched off.
  - Before committing UI work run `Thread Puzzle/UI/Canvas Prefabs/Check Open Scene` (lists loose canvases and edits left in the scene). `Make Prefabs From Loose Canvases` converts a loose one and never overwrites an existing prefab.
- **State:** All Canvases MUST be inactive by default in the scene EXCEPT the HUD.
- **Components:** Use TextMeshPro. Correct anchors for all mobile screens.
- **Performance:** Cache refs, avoid expensive animations, and avoid unnecessary layout rebuilds.
- **Reusability:** Panels and systems should be reusable and easy to modify.
- **Shared elements:** Anything shown on multiple screens (currencies, timers) gets ONE shared canvas placed above those screens by sorting order.
- **Same-layout UI = ONE canvas + ONE script + data:** UI that looks the same for several items (booster buy popups, reward / unlock popups, item info cards, etc.) is ONE canvas driven by ONE script that fills it per item (title, text, sprite, price) from a ScriptableObject catalog — NEVER a duplicated canvas per item. New items or real art = edit the catalog / the one canvas only. A shared popup reports clicks WITH the item id so only the item that opened it reacts.
- **Raycasters:** Only put a GraphicRaycaster on canvases with interactive elements.
- **NATIVE SIZE ALWAYS:** Every UI image is placed at its sprite's NATIVE pixel size (scale 1, no stretching). Measure mockups (1080x1920) and place exactly. World-space UI must visually match the pixel scale of the 1080x1920 mockup reference.

## Animations
- **DOTween:** Use DOTween where possible instead of coroutines or Animators for UI/transforms.
- **Animators:** Reserve for characters or complex skinned mesh animations.

### Animation Sequencing / Sync (UX Critical)
- **Physically-CONNECTED things move TOGETHER:** Anything visually tied together must move in sync with the root motion pulling it — not sequentially, which looks disconnected.
- **Reaction/result-type effects AFTER settle:** Effects that are the RESULT of a motion (locks breaking, rewards popping) run after the related objects SETTLE into place, not before or mid-air.
- **Model immediately, view at the right moment:** The model (data) updates instantly — bind the VIEW's feedback to the moment the user actually sees the cause. Use pending action queues if necessary.
- **Punch/shake do NOT STACK (Spam-safe):** On rapid repeats, `DOPunchScale`/`DOShake` distort objects if stacked. For spam-able feedback: KILL the old tween, RESET the object to the CAPTURED base value, THEN play the new punch. Always test with multi-touch spam.

## Effects + Particles
- **Optimization:** Particles, shaders, and effects (trails) must be mobile-optimized.
- **URP-ONLY shaders:** NEVER use built-in shaders (`Particles/Standard Unlit`, `Standard`, `Legacy/*`). Always use `Universal Render Pipeline/Particles/Unlit` (or URP family) + Surface=Transparent + correct blend.
- **SOFT PARTICLES never ON (Device-invisible bug):** On particle materials, `_SOFTPARTICLES_ON` / `_FADING_ON` keywords + `_SoftParticlesEnabled` must ALWAYS be OFF. The `Mobile_RPAsset` has depth OFF, meaning soft particles disappear entirely on mobile devices.
- **Particle budget (every system):** Small `maxParticles` (bursts ≤ ~30), `Prewarm` OFF, `Play On Awake` OFF for on-demand FX, renderer Cast Shadows OFF / Receive OFF, Sort Mode None unless needed, small Max Particle Size. Collision, Lights, Noise, Sub-Emitters and the Trails module are OFF unless the user approves (they are CPU-heavy on mobile).
- **Idle effects cost NOTHING:** Trail / Line renderers are `enabled = false` while not emitting; enable on emit (call `Clear()` first so no streak), disable once the last segment has faded. Never leave per-object trails or particle systems ticking on idle / pooled objects.
- **Simulations SLEEP:** Anything that simulates or rebuilds a mesh every frame (rope/thread physics, procedural meshes, wobble) must skip its update when nothing moves (settled + anchors still) and wake on motion / feedback. A static scene must cost ~0 ms.
- **Toggles never allocate:** Show/hide highlights (outlines etc.) by toggling a RENDERER, not a component whose OnEnable/OnDisable rebuilds material arrays.
- **Many objects, one effect:** When many objects fire the same effect at once, prefer ONE shared pooled world-space system with `Emit()` over a system per object (one update, one draw call).
- **Measure on a LOW device:** Check FPS/CPU with Graphy (or the Profiler) on a low-tier phone (Adreno 610 / Mali-G52 class) whenever adding effects; a new effect must not drop it below its tier's target.

## Device Quality Tiers
- **Frame rate:** `FrameRateLock` (`Scripts/Core`) runs before the first scene: LOW-tier phones (Adreno < 616 / 70x, Mali-G31/41/51/52/57/310, Mali-T, PowerVR, or RAM <= 3 GB) get 30 FPS, everything else 60 FPS; VSync off + Android Frame Pacing on. The tier + FPS is logged as `[FrameRateLock]` in logcat.
- **Never supersample on phones:** URP render scale stays ≤ 1 on every tier (1.5 = ~2.25x the pixels and kills budget GPUs). Lower tiers go below 1 (UI stays sharp).
- **Tier by GPU, not RAM:** Classify phones by GPU model (Adreno / Mali number); RAM only caps very low devices. An unknown GPU never gets HIGH.
- **No unused GPU work:** HDR off without post-processing; camera Depth / Opaque texture OFF unless a shader really samples them; soft shadows only on HIGH.
