# HANDOFF: state of Night Shift

The next agent starts here. Update this file in the same commit as every round (see AGENTS.md Â§2).

**Last round:** v17 (18 Dec 2026), tag `v17-round` on `main`.
**Latest Windows playtest:** `E:\Night Shift V3 Project\Builds\Playtest-v17\NightShift.exe`.

## Start here for v18

- Theo wants one coherent, cinematic neighbourhood at pedestrian and driving height. Review Low Tide on Lantern Row before extending this work. From the depot go north to z172, east to x172 and north under the viaduct to z258. The west side is the terminal and fish hall. The east side is Motor Works, the kitchen and produce stall. Follow the lanterns through the lane at z225 to the yard.
- BuildExchange calls BuildTideMarket in Assets/Scripts/World/TideMarket.cs. Keep the shelf of warm light on the fish hall, the cool departure arcade, the sightlines to the silk koi and clear sidewalks. Festival.cs handles moving fish, Peds.cs the market workers and visitors. Rebuild the 2048 print sheet from the project root with Python Tools/pipeline/lantern_prints.py (Pillow and NumPy).
- Reproduce captures with -reclaimshots <output-directory> -reclaimview Quay,Tables,Cut,Back,East,North,South,Arcade,Foundry,Exchange and a separate run with -reclaimview RideNorth,RideSouth,Wheel. The latter uses actual follow cameras and controlled forward speed for about 49 m. No changes to normal driving. Compare _pipeline/Survey17 and TrialDrive17 with Final17 and Drive17 in the workspace.
- Windows build succeeded, 0 errors. Quality 2, RT off. Ten static captures 40-60 fps. North chase 40 fps over 44 m, south chase 60 and cockpit north 40 over 49 m. FrameTimingManager returned 0 ms GPU, so do not infer the cause. Sandbox profile read-only warnings.
- Review the east perimeter, upper storeys and shelter backs next. The service yard still has less visual depth than the avenue. Check pedestrian grounding, collision and the camera transition at each corner by hand. Profile with GPU timestamps before expanding beyond this block.

## v16 baseline

- Theo found the previous city visually cheap, with incoherent art direction and weak lighting. v16 tests a single visual focal point at the late-night kitchen. The global changes are in look.txt. The actual kitchen lighting, bowl emblem and steam are in BuildExchange. Keep the emblem unique to this shop.
- The two new local shadow lights fade out beyond the block. The market frontage excludes random barriers and extra street props. Test shadow transitions in motion, global fog in flight and vehicle readability across districts before broadening this approach.
- Re-export both local restaurant mesh levels with Blender using Tools/pipeline/export_fts.py -- --kitchen. This removes the exterior grille faces in the exported copy only. Preserve FBX metadata. The source .blend and licensed assets stay local.
- v16 Windows build succeeded with zero errors. Standalone captures in _pipeline/Lantern16 completed with exit 0, quality 2 RT off. Arcade 40 fps, Foundry, Exchange and Hero 60 fps. No valid GPU times or moving tests.
- Street life and neighbouring building quality still need work. Check pedestrian and staff placement at the counter. Compare the same restaurant camera at x=172 z=209 against v15. The surrounding procedural dressing can change across runs.

## v15 baseline

- Theo found v14 messy and repetitive. No more repeated gateway template. City.BuildExchange now serves only Lantern Row block (2,2). Approach via the north-south avenue at x=172 facing east near z=215. The v14 kits remain available locally.
- The three -reclaimview names now show the kitchen (Arcade), garage (Foundry) and produce stall (Exchange). Their positions changed from v14. Compare those views and a drive past at dusk before expanding the layout.
- Rebuild from the project directory with background Blender --factory-startup --disable-autoexec --python Tools/pipeline/export_fts.py then Python with Pillow Tools/pipeline/pack_fts.py. Refresh and run Night Shift / Build Future Slums shops. The 76 materials and the close and distant FBX files are local under ThirdParty, preserve their Unity metadata. Never commit raw pack content.
- Final v15 automated review exited cleanly. Quality 2, ray tracing off. Arcade 40 fps, Foundry 60, Exchange 60. Main thread 13.6 ms at Arcade, no valid GPU timing. Check the restaurant sight line before repeating the kit. No manual driving or collision test yet.
- Keep performance testing and other districts on the checklist. The last v14 notes below are historical.

## v14 baseline

- Prioritise city exteriors. See docs/ROADMAP.md for the source review and likely next businesses. No window interiors requested.
- City.BuildExchange uses eight selected ordinary parcels after story and infrastructure reservations. Check Lantern Row at (172,209) looking east, (552,172) looking north and (378,259) looking south. Standalone capture names Arcade, Foundry, Exchange. Compare moving traffic and walk through the gates. Check large mesh cost on Ultra.
- Neo Tokyo 2 import uses the local KitBash OBJ and existing packed NT2 textures under Assets/ThirdParty/KB3D/Tex. If repacking, use Tools/pipeline/kit_pack.py with NT2, the pack .mtl, its texture directory and Assets/ThirdParty/KB3D/Tex. From project root run Tools/pipeline/split_tokyo.py with Python, refresh Unity then Night Shift / Build Neo Tokyo. Preserve local .meta files. Plain glass and light slots use authored HDRP values. Only prefab references go into Git. Raw OBJ and material assets stay local.
- Keep the high vertex count science lab (6,4) and printer (6,2) on separate parcels. Separation did not improve Foundry. Final standalone stills at quality 2 with RT off measured Arcade 57, Foundry 40, Exchange 60 fps. Profile the sight line and nearby content before attributing cost to a specific mesh. Final gates have three glass panels instead of the earlier overexposed atlas.
- Existing v13 issues and vehicle tasks below remain on the backlog.

## v13 baseline

- Theo's first priority is cinematic beauty during gameplay. Keep the cab readable, let warm occupied spaces stand apart from blue streets and separate the skyline into layers. Avoid raising every light together.
- v13 reworked the live look.txt overrides and Atmos. Two scrolling noise volumes for street mist and broken cloud, low warm key, stronger light cones, blue shadows. Highway uses pooled lights with emissive underside fixtures and road-level pier markers. Garage and depot decals now enable after assignment.
- Standalone -reclaimshots with -reclaimview Street,Hero,Avenue,Underpass,Crossing now resumes the world camera after the title. World seeds vary across launches. Test a moving chase view and Ultra separately. Check near-field marker glare, sky clarity in flight, street detail and district changes.
- Next visual work should address repeated lit window patterns and flat, inactive ground floors. Develop distinct occupied storefronts and a cab interior with motivated lighting. See ROADMAP for the door and physics work and outstanding geometry investigations.

## v12 baseline

- In Lantern Row, inspected street and tower views in Editor. Corrected structural repeat spacing on towers 02/03/08 and grounded MidRiseG and TowerF. Keep CPK shells visible across trim LOD changes. Check moving views for intermittent flicker and locate Theo's damaged facade before touching normals. Both z-fight scanners use current Unity queries. Scanners run only on request.
- Removed road and sidewalk tufts, restricted scanned weeds to walls, added steam grates and layered fog. Verified look.txt fog.mfp 310.
- Editor test from (88,0,127) east at 9 m/s registered four tyre impulses, peak vertical speed 0.94 m/s. Test angled drops and fast crossings. Six generated tyre clips loaded and had distinct RMS. Listen for repeated timbre and transitions in player.
- Built Windows successfully. Standalone driving, flicker and listening checks remain. Keep v11 priorities below.

## v11 baseline

- Theo confirmed v10's reflections improved. The Git tracking ref origin/main recorded a successful push at ea2b225.
- In v10, after changing to The Drowned Mile, a paved lot next to a bright vending machine under elevated roads
  stopped a right turn. Strong evidence of a player-only mesh lifetime bug. IndexScenery used mesh/object name
  equality to select meshes to destroy. Vesper.Persistent protects assets only in the Editor. The rule matched
  all filters on 29 of 30 CPK/NEC building prefabs inspected, including 15 with box colliders. MeshBuilder now
  registers only its own generated meshes with the parent City. Never clear shared prefab assets on district teardown.
  Editor > Night Shift > Diagnostics > Check shared building meshes passed with NEC_BldgLG_B, two shared filters
  and two colliders, plus one same-name generated mesh. Survey lots gives candidate locations in Play mode.
  Verify in standalone through Lantern Row to Drowned Mile and back. The exact lot and seed are unknown.
  Expect restored buildings where geometry was missing. Do not remove collisions globally.
- First driving pass. ShellFix now computes acceleration in world space before projecting to the cab. Increased
  body travel, eased drift grip recovery, sampled ahead on Halo pipes and limited wall closing velocity. Existing
  straight parapets are not riding walls. Scanned barrels and sacks can tumble. Concrete barriers stay fixed.
- First audio pass. Diffuse stereo rain plus filtered recording, lower interior and sealed cab levels, lower turbine
  harmonics and per-slide pitch variation. Needs listening tests, sustained turns, repeated slides and wall runs.
- Verification limits. Editor crashed entering play alongside v10. Headless launch failed licensing/Burst startup.
  Reopened via Hub, compiled both assemblies, ran the mesh regression and built in the desktop Editor. No second
  concurrent full city run. Stop the old player before testing to conserve GPU memory.
- Next major work is a real articulated right-hand door. CarEntry currently moves the canopy. Coachwork bakes
  paint and lettering into the combined shell. Separate these along with the underlying cab3 geometry and side
  glass before changing camera movement. See ROADMAP for cockpit, crash, NPC, lighting, assets and other goals.

## v10 rendering baseline

**Reflections improved, still open for Theo's verdict.** Keep DLAA and PBR accumulation. Both Look and the priority-100
Atmos volume now call `Look.ConfigureWetReflections`. Smoothness fades from .63 to full SSR at .80, bias .97,
history .92, depth .30 m. Look.Mood sets asphalt normal strength .055. Mats.FinishLibrary creates the actual
Rainstone and WetGlass materials at runtime. Use Mats.City to inspect them, not the original Resources assets.
Curtain uses .13 normal strength and .89 maximum smoothness. The priority-200 Tune profile can still override SSR.

- Same-seed Editor A/B at 1920x936 Ultra, timeScale 0, saved NS.FlickerView camera pose, on-foot 74 degree FOV,
  manually translating 75 cm over 30 frames. Local PNGs in `E:\Night Shift V3 Project\_pipeline`, prefixes
  `v10old` and `v10final`. Frames 80-85 stationary, 102/110/119 moving, 120 first stop, 200 settled.
  Mean absolute 8-bit grayscale change from 120 to 200 fell from 7.17 to 2.80 on left asphalt
  (x 0..759, y 540..849) and 4.42 to 1.39 on right (1150..1589, 550..779). Left reflection is darker.
  Paused frames are NOT identical. Left/right mean consecutive changes .58/.56 became .62/.58.
  Angled tower crops (oldGlass/newGlass) showed little measurable change. Recheck close shopfront glass,
  distant lights and full-speed driving before declaring victory. Fresh Play verified the actual profile and materials.
- Approximation (128 steps, .5 m, .2 edge fade) reduced lag but risked popping and lost broad highlights at high
  thresholds. TAA did not clearly beat DLAA. A 512 planar probe cost about 5 ms/frame extra here. Left it off.
- Depot static captures `v10table200.png` and `v10post200.png` show separate table groups with an open aisle
  and both consoles facing the room. No rotation needed. NPC movement and driving still need live review.
- Next work after feedback: KitBash integration, cinematic lighting and Archive notes below. No raw assets in git.

## Historical v9 diagnosis and lab procedure (settings below superseded by v10)
**Wet roads and windows look like "shiny sandpaper", and a sparkle appears while moving that settles ~1 s after stopping.**
This is a side effect of the v9 flicker fix. Read both halves before touching anything:

- **What the flicker was (solved, keep it solved):** the distant wet road blinked frame to frame, even while paused.
  Cause: screen-space reflections (SSR) traced per frame ("Approximation") with a 6 cm depth thickness, so the
  anti-aliasing sub-pixel camera jitter made reflection rays hit and miss distant lamps and signs every frame.
  **Proof (Flicker lab, paused):** SSR off in ALL volumes = dead-still frame; anti-aliasing off = dead-still frame; rain,
  local lights, puddles, lens flare, grade pass, road normals, SSGI, bloom off = still blinking.
- **The trap that wasted most of v8/v9:** there are THREE global volumes with SSR, and the city's one wins:
  1. `Render/Look.cs` profile (priority 0): the game look.
  2. `Reclaim/Atmos.cs` `ReclaimVolume` (priority **100**): the rain atmosphere. **Its SSR block is what renders the street.**
  3. `Reclaim/Tune.cs` `ReclaimTuneVolume` (priority 200): live-tuned from `StreamingAssets/look.txt`; its SSR
     overrides nothing unless `rt=` keys are set.
  Any reflection change made only in Look.cs does NOTHING in the city. Change Atmos.cs (and keep Look.cs in step).
- **What v9 set (Atmos.cs and Look.cs):** `usedAlgorithm = PBRAccumulation`, accumulationFactor .92, biasFactor .85,
  depthBufferThickness .3, clampValue 1.2, minSmoothness .5, smoothnessFadeStart .62, speed rejection on.
  PBR accumulation is stochastic: per-pixel noise ("sandpaper") that is rejected and re-accumulated when the camera
  moves (the sparkle while moving, settling after ~1 s). Theo dislikes this. Do NOT simply go back to Approximation
  with the old 6 cm thickness: that brings the blinking back. (Approximation with .3 thickness was also tested: still blinks.)
- **Next things to try, in this order, each verified with the Flicker lab:**
  a. Approximation + `ssr.rayMaxIterations` higher + thickness .3â€“.6 + `screenFadeDistance` .2, AND reduce what the rays
     hit-or-miss: lower road/glass smoothness slightly at distance or raise `minSmoothness` so only puddles/very wet areas
     use SSR; let the rest use the sky/reflection probes (stable).
  b. Keep Approximation but switch the camera AA from DLAA to TAA with `taaAntiFlicker 1`, `taaBaseBlendFactor .95`
     (more history smooths SSR hit/miss); check `Toggle DLAA` in the lab.
  c. A realtime **planar reflection probe** for the street only (Look.cs already builds `StreetMirror` but `SetQuality`
     deactivates it for cost). Planar reflections have no ray hit/miss at all: stable and clean, costs one extra
     low-res render. Try resolution/LOD limits. This is the most likely "beautiful and stable" answer.
  d. If PBR accumulation stays, lower biasFactor noise is NOT the fix; instead cut road normal-map strength (Look.cs
     `_NormalScale` .18, `Reclaim/Atmos.Wet`) and window glass normal/smoothness so there is less per-pixel variance.
- **How to test (Editor, Play mode):** Night Shift â†’ Diagnostics â†’ **Flicker lab** (`Assets/Editor/FlickerLab.cs`):
  Restore viewpoint (Theo's saved worst spot, stored in EditorPrefs `NS.FlickerView`), then toggle SSR (all volumes),
  SSR algorithm, SSR depth thickness (cycles .06/.15/.3/.6), anti-aliasing off (no jitter), DLAA, bloom, lens flare,
  contact shadows, film grain, SSAO, SSGI, volumetric fog, rain, puddles, city lights, grade pass, road (normals off â†’
  matte â†’ restore). Pause the game (Esc) and capture the same region repeatedly: a still scene must give identical frames.
  Lab toggles are runtime-only and reset on the next Play (except the road cycle, which edits `Resources/Mats/City/Asphalt.mat`;
  Look re-applies road values on start, but cycle it back to "restore" before stopping).

## Done in v9 (included in v10)
- Flicker hunt (above). Also: pooled car headlights no longer jump between cars (Traffic.cs, hysteresis + fades);
  patrol drone strobes are a soft pulse (Drones.cs; police chase strobes unchanged); every point/spot light gets a
  physical emitter size (Look.ShapeLights); puddles .84â€“.9 smoothness (Reclaim/Street.cs, Skyline.cs pools);
  `maxLightsPerClusterCell` 24 â†’ 64 in `Assets/Settings/NightShiftHDRP.asset` (that setting is the ray-tracing light
  cluster; harmless, can be reverted).
- Rain audio uses Theo's `Resources/StreetAudio/RainLoop.wav`: two layers (open + low-passed), louder outdoors, rises
  smoothly toward doorways (`Render/Rain.Openness`, `Core/Sfx.cs`); in the cab with the canopy shut it is softer, but less
  so than indoors.
- Engine louder than rain, separate flight turbine, tyre squeal from brake force and drift slip, tyre marks
  (`Core/StreetSound.cs`, `Car/SkidMarks.cs`).
- First-person cab entry: step to the door, canopy lifts, sit in, canopy shuts (`Play/CarEntry.cs`, any key skips).
- Lens water: occasional drops that bead and run down the lens when outdoors in rain (`Render/LensWater.cs`,
  `Resources/GlasslineGrade.shader`).
- Controlled flickering fixture with buzz and ticks, one ceiling light in the depot (`World/FlickerLight.cs`, Depot.cs).
- Depot: odd sofa and the terminal chair removed; break area re-laid as two loose table groups with a clearance test.
  NPCs separate and give way (DepotStroll.cs). Static spacing checked in v10.

## Not started / still open from Theo's 18:54 list
- **More KitBash buildings in the city (Theo: "by far the best").** New kits are in `E:\Night Shift V3 Project\Assets\Models`
  (Neo Tokyo 2, Neo Shanghai FBX+OBJ; Cyberpunk Interiors, Construction Vehicles, Cyberpunk Vehicles, Future Slums 2 as
  .blend). `_pipeline/kit_pack.py` packs textures by .mtl material (run for NT2: 18/20; Glass/Light missing). Plan:
  copy FBX + textures into `Assets/ThirdParty/KB3D/NT2|NSH`, group FBX children by name prefix into recentred prefabs,
  add the large ones to the KitBlock hero/fill pools (`Landmarks.cs`, `KitFactory.cs`), raise `KitBlockAt` from 24% toward
  ~40% within frame budget. .blend kits need Blender (run it as a background subprocess, never in Theo's open Blender).
- More Time Ghost-level beauty (rain-lit cinematic look). Do it after problem #1.
- Obsidian vault "Archive" update (Theo asked): a note `02 Domains/Game Design.md` with his likes/dislikes and an
  "at the outset next time" checklist, a feedback review in `09 Feedback`, one stance line in `00 Agent/Design DNA.md`.
  Key points to record: verify fixes by capturing frames (paused and moving), never claim fixed without proof; check ALL
  volumes/overrides before tuning rendering; Theo wants KitBash-quality architecture, cinematic sound, no Sad/Happy
  idles, no foot sliding, stylised FUI UI, natural dialogue, and a playtest build + git commit every round.

## Safety notes for the next agent
- Third-party assets (`Assets/ThirdParty`, KitBash3D, facet64 etc.) are **git-ignored and licensed**: they exist only on
  Theo's PC (`E:\Night Shift V3 Project\...`). A fresh clone from GitHub will be missing them: work on Theo's PC, or ask
  him. Never commit or upload them. The Adam pack is non-commercial (placeholder only).
- Never delete Theo's files. Never run heavy scripts in his open Blender. Avoid "Configure Project".
- Every round: playtest build + git commit + tag + update this file.

## Done in v8
- **Window size:** the game starts at 1920x1080 borderless. Settings â†’ Resolution / Display (`Core/VideoMode.cs`). The old
  native-resolution start broke streaming through Parsec.
- **Anti-aliasing:** DLAA on NVIDIA (DLSS at 100%, `Look.SetQuality`) against flicker on thin and distant detail. The depot
  ceiling-light wires went from 12 mm to 22 mm.
- **Look, after Time Ghost:** screen-space lens flare (streaks and ghosts off neon), volumetric clouds over the city (Ultra),
  and a physically based depth of field that pulls focus onto whoever is talking (`Look.FocusOn`, driven by `OnFoot.Focus`).
- **Depot walls:** board-formed concrete with tie holes (from the Cyberpunk Mini Kit) above dark steel panelling (Mission to
  Minerva). Built by Build kit as `Resources/Mats/Surfaces/depot_concform|depot_panel|depot_steelpanel`.
- **Terminal orientation:** the facet64 SciFiTerminal came in lying on its face. `KitFactory.StandUp` now stands it upright.
  The generator went back into the workshop: it was never the problem.
- **People:** no Sad Idle or Sad Walk anywhere in everyday groups (`PedsHuman.MoveSets`).
- **Dialogue choices:** the highlighted row is dark ink with colour tags stripped (`OnFoot.ChoiceTick`, `UIKit.Btn.InkOnRibbon`).
- **Handoff:** AGENTS.md, CLAUDE.md and this file. The asset pipeline scripts are copied into `Tools/pipeline`.

## Done in v7
- The Inked look (the default; contours from depth, paper grain, lifted colour). Fog thinned to read three blocks ahead.
  Longer headlights.
- Driving: an arcade grip layer (momentum follows the nose), drift that holds (rear stays loose while sliding, brake-flick
  entry), 36 kN brakes with ABS and air brakes, more steering at speed.
- HUD speed cluster rebuilt without overlaps. The odds-wheel needle no longer spins.
- The Cyberpunk Mini Kit is exported and placed on about 24% of ordinary blocks, with LODs and no shadows on detail parts.
- Depot: dispatch control post (six-screen video wall, consoles, chair), kit tables, chairs and sofa, drivers strolling
  between coffee, vending, board, lockers and tables (`DepotStroll.cs`), the old K-7 back, Noor removed.

## Needs Theo's verdict (changed but not judged in play yet)
- Brakes and drift feel (`CabController.Drive`, `ArcadeGrip`, `Vehicle.Step`).
- Whether the distant reflection flicker is gone (PBR-accumulated SSR plus DLAA).
- Dispatch terminals verified in v10.

## Open task list (Theo's checklist, newest priorities first)
1. **Visuals to Time Ghost level.** Ask Theo to add the free "Time Ghost: Environment" pack from the Asset Store, then study
   its volume profiles, lighting, materials and wind. More ideas:
   - local volumetric fog under signs and lamps
   - Astra-style anisotropic light streaks on wet ground (`City.shader` "Glint" in the Astra project)
   - a horizon haze gradient
   - rain ripples in puddles
   - adaptive probe volumes for the interiors
2. **Remaining z-fighting:** North Works, Halo Loop ramp merges, megastructure roofs (`Editor/ZFightScan.cs` finds overlaps).
3. **Depot polish:** more NPC routines (sit, type at the consoles, vending), Mixamo talking, typing and sitting clips, a richer yard.
4. **Traffic:** SUMO-style models: IDM car following, lane changes, junction right of way. Reimplement them; don't embed SUMO (EPL-2.0).
5. Gang territories and highway exits from the Halo Loop into the biomes.
6. Delivery jobs in the style of Easy Delivery Co. (cargo, fragile, timed).
7. Radio stations as a mechanic, and the point-cloud "signal" hallucination that only holds while you chain tricks.
8. Garage customisation rebuild, plates system rewrite.
9. Story rework around dispatch, the gangs and the biomes (follow `design/03-dialogue-rules.md`).
10. Crashes: soft-body-style deformation, debris. Drones more visible.
11. Replace the Adam Character Pack (non-commercial licence) before any commercial release.

## Gotchas found this week
- The Unity editor's Pause toggle sometimes ends up on. If Play looks frozen, check the toolbar first.
- If the frame rate collapses outdoors, look at kit density in `Landmarks.KitBlockAt` and `KitFactory.CpkLods`.
- Build kit after any change to `KitFactory.cs`: prefabs are not rebuilt on import.
