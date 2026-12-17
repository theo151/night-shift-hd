# HANDOFF: state of Night Shift

The next agent starts here. Update this file in the same commit as every round (see AGENTS.md §2).

**Last round:** v8 (17 Dec 2026, Claude). Git tag `v8-round` on `main`.
**Latest playtest build:** `E:\Night Shift V3 Project\Builds\Playtest\NightShift.exe` (see `build_report.txt` beside it).

## Done in v8
- **Window size:** the game starts at 1920x1080 borderless. Settings → Resolution / Display (`Core/VideoMode.cs`). The old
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
- Facing direction of the two terminals at the dispatch post: if they show their backs, turn them 180° in `Depot.cs`
  (search `SciFiTerminal`).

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
