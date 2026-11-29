# NIGHT SHIFT HD (v4.0, Unity HDRP, Windows PC)

*Tonight the Bloom flowers. Get everyone home before dawn.*

A rain-soaked neon lift-cab game. You drive and fly the last licensed flying taxi through Lantern Row in Low Vesper. Pick up hails from the kerb, get them to the beacon before their patience runs out, and make quota by 05:00.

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

## Look-dev mode
`NightShift.exe -nscapture <folder> -screen-width 1920 -screen-height 1080 -screen-fullscreen 0` takes a fixed set of screenshots and writes frame-time stats, then quits. The shots are title, chase cam, street level, puddles, junction, rooftops, cab, corner and flight.

Fonts: Big Shoulders Display, IBM Plex Mono and DotGothic16, all under the SIL Open Font License.
