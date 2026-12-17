# NIGHT SHIFT (v5.0 "The Dark Hours", Unity HDRP, Windows PC)

*Who's driving?*

Every night from 00:00 to 05:00 Halcyon, the city's conductor, goes to sleep and every signal in Vesper blinks amber. For five hours the streets belong to the last people who still drive by hand. At 05:00 the Dawn Wave reboots the city and claims anything manual still on a live street. You drive and fly the last licensed cab through five districts: passengers, getaways, checkpoints, and things in the back seat that aren't there.

## What's new in 5.0
| System | What it does | Code |
|---|---|---|
| **The Dark Hours** | The night runs 00:00 → 05:00 across five districts. Signals blink amber from midnight, 04:30 is Last Call, and the Dawn Wave (the only pink-and-gold light in the game) claims you at 05:00 in the Spire finale. | `Shift/Shift.cs`, `Shift/DarkHours.cs` |
| **The Dash Parliament** | 16 skill voices living in four instruments (ENGINE, NAV, RADIO, SHADOW) that light up when they speak, argue with each other and make passive checks (skill + 6) on every passenger. | `Shift/Parliament.cs`, `Shift/DashCluster.cs` |
| **Plates** | Pick tonight's face in Moss's plate press: 12 plates, each changes the rules and costs something. Unlocked by nights and dawns. | `Shift/Plates.cs` |
| **Red Light / Green Light** | Traffic as combat. Six situations (checkpoint, Halcyon intercept, gridlock, panic in the back, engine failure, an anomaly) freeze time; answer the threats with voice checks, glovebox items, your passenger and your plate. Green Light moves you then drive for real. | `Shift/RedLight.cs` |
| **Cargo Chemistry** | 18 reactions between passenger traits, trunk items, plates and your state, recorded for good in the Ledger. | `Shift/Chemistry.cs` |
| **COMPOSURE and FATIGUE** | Two new tracks. Run out of composure and you lose it; fatigue brings the Night Riders. | `Shift/Shift.cs` |
| **The Night Riders** | Three warning lights with no mechanical cause, three figures in the rear-view mirror asking "Who's driving?", and passengers who leave no record. | `Shift/NightRiders.cs` |
| **Getaways** | The Wait (idle at the kerb while the cut and the heat rise), The Run (heat 3), The Cooldown (letterbox, the music cuts, rain). | `Shift/Getaway.cs` |
| **One More Fare** | Late in the Orchard, a big tip at the kerb. Take it and the Dawn Wave comes sooner. | `Shift/Shift.cs` |
| **Shift Receipt** | A shareable thermal receipt: every job, Red Lights, chemistry, anomalies ("Passenger 4: no record"), a grade, the Night Code and neon GPS-trace art of your night. F12 saves a PNG. | `Shift/ShiftReceipt.cs` |
| **Tonight's Night** | One shared seed per day (code `VSP-####`): same districts, deals and passengers for everyone. | `Shift/Shift.cs` (`NightCode`) |
| **Backseat Mode** | Twitch chat rides along, read-only and anonymous: votes on Red Light moves (type 1–8), `!wait`/`!go` at getaways, `!snack`, `!static`, `!lights`, `!who`. Three chaos levels. | `Shift/Backseat.cs` |
| **VESPER look** | The new default grade: 640×360-class pixels, a 4-tap tile average against shimmer, halos built in the pixel grid, shadows in ink navy and the Vesper palette with ordered dither. F7 cycles every look. | `Resources/GlasslineGrade.shader` |

## Play (one click)
1. Double-click **DEPLOY.bat**.
2. It signs you in to GitHub, creates the repository and stores your Unity login as encrypted secrets.
3. It uploads the project and starts the cloud build on a GitHub Windows machine.
4. When the build is done, it publishes a release, downloads the build into `Play/` and starts the game.
5. The test link is saved in `PLAY-LINK.txt` (`https://github.com/<you>/night-shift-hd/releases/latest`).

To ship a change later, double-click DEPLOY.bat again. The first build takes about 60–90 minutes because it installs Unity and compiles every HDRP shader. Later builds reuse a cache.

## Controls
| | Keyboard |
|---|---|
| Drive / brake-reverse / steer | W S A D (or arrows, or a gamepad) |
| Drift: hold through a corner, release for a mini-turbo | Space |
| Boost | Shift |
| Lift off / land | E |
| Climb / dive while flying | Space / C |
| Camera: chase / far / bumper | V |
| Swap to spare plates (only when unseen) | F |
| Red Light: assign moves / undo / green light | 1–8 / Backspace / Enter |
| Cycle the render look | F7 |
| Save the Shift Receipt as a PNG | F12 |
| Pause (quality 1/2/3, quit) | Esc |

## How it looks
Everything is rendered with HDRP's physically based lighting at a fixed night exposure:
- **Fog and reflections:** volumetric fog that lamps, neon and headlights cut beams through, plus a realtime planar reflection of the whole street in the wet asphalt and standing puddles, and screen-space reflections, SSAO and contact shadows.
- **Post-processing:** bloom, a teal/sodium split grade, film grain and motion blur.
- **The city:** built at start-up from a Blender kit of facade modules:
  - shopfronts, shutters, izakaya fronts and doors on the ground floor
  - tiled mansions with balconies, old brick blocks with fire escapes, offices and hive blocks above
  - interiors rendered in Cycles behind every window
  - PBR materials (albedo, normal, metal/AO/smoothness) for tile, render, concrete, brick, metal, wet asphalt with puddles and paving
- **Street detail:** neon blade signs and shop signs from the HD sign atlas, each throwing coloured light; sodium street lamps; paper-lantern cables over every street; steam from the manholes; giant wall screens; aircraft beacons; and a skyline that fades into the fog.
- **Life:** traffic driving on the left with curved turns through junctions, flying spinners on sky lanes, and about 130 people on the pavements.

## Project layout
| Folder | What it holds |
|---|---|
| `Assets/Scripts/Core` | Boot, NSM model loader, material access, RNG, JSON, synthesised sound, screenshot capture mode |
| `Assets/Scripts/Render` | `Look` (HDRP volume, camera, sky, fog, planar street mirror, quality presets), rain |
| `Assets/Scripts/World` | city generator, mesh builder, traffic, pedestrians, steam |
| `Assets/Scripts/Car` | cab model and lights, drive/drift/flight controller, chase camera |
| `Assets/Scripts/Play` | the shift: hails, fares, beacons, clock, quota |
| `Assets/Scripts/UI` | HUD and title, pause and end screens (uGUI, built from code) |
| `Assets/Editor` | `BuildScript` (HDRP asset, global settings, player settings, scene, Windows build), `MatFactory` (every HDRP material), import rules |
| `Assets/Resources/Models` | NSM models exported from Blender (cab, wheel, traffic, characters, building modules, props/kit) |
| `Assets/Art/Tex` | PBR texture sets, interiors atlas, neon sign atlas, FX textures |
| `Tools/blender` | Blender scripts that model and export everything (`nsm.py` is the exporter) |
| `Tools/textures` | the texture generator and the sign-atlas exporter |
| `Tools/ci` | the GitHub Actions build recipe (DEPLOY.bat copies it into `.github/workflows`) |

The repository carries only scripts, art and `ProjectVersion.txt`. `BuildScript.Configure` creates the HDRP pipeline asset, global settings, materials and scene in the cloud.

## Testing in the Editor
Open `Assets/Scenes/Main.unity` before pressing Play (it's empty on purpose: everything is built from code). If Unity opens a new *Untitled* scene instead, the game switches off that scene's default sun, camera and volume at start-up, but Main.unity is the real thing. Run **Night Shift → Configure Project** once after pulling, so the HDRP settings and materials match the cloud build.

## Look-dev mode
`NightShift.exe -nscapture <folder> -screen-width 1920 -screen-height 1080 -screen-fullscreen 0` takes a fixed set of screenshots and writes frame-time stats, then quits. The shots are title, chase cam, street level, puddles, junction, rooftops, cab, corner and flight.

Fonts: Big Shoulders Display, IBM Plex Mono and DotGothic16, all under the SIL Open Font License.
