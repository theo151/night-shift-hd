# AGENTS.md: how to work on Night Shift

Read this whole file before you change anything. Then read `docs/HANDOFF.md`: it has the current state, the open
task list and what the last session left half-done. Any agent (Claude, Codex or anything else) follows the same rules,
so the project keeps moving forward and never loses work.

## 1. What this is
Night Shift is a cyberpunk night-cab RPG for Windows PC. It's made in **Unity 6000.7.0f1 (Unity 6.7 LTS) with HDRP 17.7**,
renders on DirectX 12 and targets an RTX 4090 at Ultra. The owner is Theo. His quality bar: a game that could go viral, that
Steam reviewers call "Overwhelmingly Positive", that streamers want to play, and that looks better than anything else made in
Unity. Unity's *Time Ghost* demo is the visual reference.

- Unity project: `E:\Night Shift V3 Project\NightShiftHD\NightShiftHD` (this repository's root)
- Source art (not in git): `E:\Night Shift V3 Project\Assets\Models`, `...\Assets\Characters`
- Asset pipeline scripts: `Tools/pipeline/` (in git). The working copy is `E:\Night Shift V3 Project\_pipeline`.
- Playtest builds: `E:\Night Shift V3 Project\Builds\Playtest\NightShift.exe`
- Design docs live in the claude.ai Project "Night Shift game v3": `design/01-concept-bible.md`,
  `design/03-dialogue-rules.md` and others. The dialogue rules are binding (see §6).

## 2. Version control (do this every time)
- The git repository is at the project root. The remote is `origin https://github.com/theo151/night-shift-hd.git`.
- **Branch: `main`.** Work on `main` only. Make a short-lived branch just for an experiment, and merge it back when it works.
- **Before starting:** run `git status` and `git log --oneline -5`. Read `docs/HANDOFF.md`. Commit anything already
  sitting in the working tree that isn't yours, under the message `wip: found uncommitted on <date>`, before you change anything.
- **After each working round:**
  1. Commit with the message `vN: <what changed, for a player>`.
  2. Tag the commit `vN-round`. Take the next number after the newest `v*-round` tag, and never reuse one.
  3. Update `docs/HANDOFF.md` (state, task list, next steps) in the same commit.
- **Never** run `git reset --hard`, `git push --force`, rebase published history, or delete tags. To undo something, use `git revert`.
- **Pushing:** sandboxed agents usually have no GitHub credentials. Theo pushes from his PC with `git push origin main --tags`.
  Remind him in your final message if there are unpushed commits (`git status -sb` shows "ahead N").
- **Not in git** (see `.gitignore`): `Assets/ThirdParty/` (KitBash3D, facet64 and character models, about 2 GB, licence
  forbids redistributing raw files), `Library/`, `Temp/`, `Builds/`. These are rebuilt from the source packs (§4).
  Prefabs and materials under `Assets/Resources/` are committed.
- **Git lock files:** on the network mount git sometimes leaves `.git/index.lock`. If no git process is running, delete it.

## 3. Architecture in one page
The whole city is built at runtime from code (procedural, seeded). The only scene is `Assets/Scenes/Main.unity`
(GameObject "NightShift"). `Core/Boot.cs` starts everything.

| Folder | What's there |
|---|---|
| `Scripts/Core` | Boot, input (`Controls.cs`: keyboard + Xbox/PS4/PS5), `VideoMode.cs` (window size), audio (`Sfx`, `Voice`, `StreetSound`), `MeshBuilder` helpers, seeded `Rng`, JSON |
| `Scripts/Render` | `Look.cs` (the HDRP volume: fog, sky, exposure, SSR, SSGI, AO, lens flare, volumetric clouds, DOF, DLAA), `GradeLab.cs` + `Resources/GlasslineGrade.shader` (the full-screen looks; **Inked** is the default), `Rain.cs` |
| `Scripts/World` | `City.cs` (partial class `City`: the grid, P = 86 m blocks), `CityForm` (facade rows), `Landmarks.cs` (KitBash landmark and kit blocks), `CityRing` (Halo Loop and freight), `CitySpine`, `Arcology`, `Depot.cs` (Moss & Daughters Dispatch), `DepotStroll.cs` (NPC routines), `Peds*`, `Traffic*`, `Drones`, `CityLighting` |
| `Scripts/Car` | `CabController.cs` (input, drift, wall riding, flight, arcade grip, air brakes), `Vehicle.cs` (raycast suspension and Pacejka tyres, shared with traffic), `Crash.cs`, `ChaseCam.cs` |
| `Scripts/Play` | `Run.cs` (a night: depot cast, dialogue, jobs), `OnFoot.cs` (first person), `Fares`, `Heat`, `NSData.cs` (save data) |
| `Scripts/Shift` | night structure, plates, the Dash Parliament voices, getaways, Backseat (Twitch) mode, shift receipt |
| `Scripts/UI` | uGUI built in code: `UIKit.cs` (widgets, FUI sprites), `Hud.cs`, `Screens.cs` (menus, settings, dialogue), `JobPad`, `Wheel` (odds wheel) |
| `Editor/` | `KitFactory.cs` (**Night Shift → Build kit**: turns the KitBash/facet64/character imports into HDRP materials and `Resources/Kit` and `Resources/Cast` prefabs, LODs, the depot wall surfaces), `PlaytestBuild.cs` (**Build playtest**), `DepotPlaytest.cs` / `ShiftPlaytest.cs` (**Playtest** shortcuts), `ZFightScan.cs`, `AntiShimmer.cs` |

Layers: 8 Car, 9 Traffic, 10 World, 11 Peds, 12 Props.

## 4. Asset pipeline (third-party kits)
These run in Blender 5.3 in background mode: `blender.exe --background <file> --python <script>`. **Never** run heavy
scripts inside Theo's open Blender session, because it crashed once. Order:
1. `export_blend.py` / `export_nec.py`: KitBash3D Neo City, Mission to Minerva and Cyber District to FBX. `pack.py` packs HDRP mask maps
   (R metal, G AO, B 0, A smoothness). `glbmats.py` writes GLB materials for facet64 and the characters.
2. `export_cpk.py`: the Cyberpunk Mini Kit `.blend` → one FBX per building (modular towers split Base/Low/Mid/Top).
   Then `export_cpk.py -- --mats` and `cpk_pack.py` write `Assets/ThirdParty/KB3D/CPK/cpk.json` and the mask maps.
3. In Unity: **Night Shift → Build kit**. It runs by itself if `Resources/Kit/NEC_BldgLG_B.prefab` or `CPK_TowerC.prefab` is missing.
- "Kitbash3D - Mini Kit Post-Apocalypse" is 3ds Max/V-Ray only, so it can't be used until it's re-downloaded as FBX through KitBash Cargo.
- Licences: KitBash3D and facet64 may be used in the game, but raw files can't be redistributed. The Adam Character Pack
  is **non-commercial**: a placeholder that must be replaced before release. Mike Alger's character licence is unconfirmed.

## 5. How to test
- Compile errors show in the Unity console. Theo's editor is usually open. Use Ctrl+R to refresh after a file changes.
- Play → main menu → **NEW SHIFT** (about 80 s to build the city) → you start on foot in the depot office.
- **Night Shift → Playtest** shortcuts: talk to Vell / Moss, stand by the cab, view yard / workshop / street front, Halo Loop drives.
- Esc pauses the game and frees the mouse cursor. F7 cycles the looks.
- **Build a playtest after every round:** **Night Shift → Build playtest (Windows)** (about 3 min) →
  `E:\Night Shift V3 Project\Builds\Playtest`. It starts at 1920x1080 borderless because Theo streams through Parsec.
- Don't click **Night Shift → Configure Project** casually: it resets player settings, including input handling. If
  controllers stop working, use **Night Shift → Input handling: Both** and restart.

## 6. Theo's standing rules (binding)
- Quality: the best-looking game made in Unity. Keep the Ultra quality tier. Never ship something "basic".
- UI: heavily stylised, Cyberpunk 2077 / FUI language (Resources/UI/FUI sprites). Old and new HUD styles must not clash
  or overlap. Text on a highlighted (bright) row must be dark ink, never coloured.
- Dialogue: follow `design/03-dialogue-rules.md` (no awkward or expository lines). Each NPC has one fixed voice.
- People: no Happy, Nervous, Dizzy or Sad idles or walks in everyday scenes. Walk speed matches the clip (no foot sliding).
  Feet stay on the ground.
- Use the provided assets (KitBash3D kits, facet64, characters, FUI) rather than primitive boxes wherever a real model exists.
- Flicker is the most-reported bug. Thin geometry under about 2 cm is not allowed. Reflections and specular must stay stable
  (DLAA on NVIDIA, PBR-accumulated SSR, AntiShimmer on materials).
- Leave no debugging or verification code in runtime scripts. Editor-only menus are fine.
- Ask Theo before anything destructive or irreversible. Never delete his files.
- Every round ends with a playtest build, a commit and tag, and an updated `docs/HANDOFF.md`.

## 7. Known traps
- `GetComponent<T>() ?? AddComponent<T>()` does not work on Unity objects (fake null). Use `TryGetComponent`.
- Kit FBX imported through GLB can lie on its side (see `KitFactory.StandUp`). Check a new prop's orientation in the scene.
- The editor's Pause toggle can end up switched on. If the Game view freezes, check that first.
- Heavy KitBash meshes (300k+ vertices) must get LODs and no shadows on detail parts (`KitFactory.CpkLods`), or the frame rate collapses.
