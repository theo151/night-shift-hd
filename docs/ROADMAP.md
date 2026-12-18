# Night Shift â€¢ playtest priorities
18 December 2026 â€¢ Baseline v10-round â€¢ Theo confirmed the wet-road improvement.

Check an item after testing it in play. Record the build, location and remaining issues in HANDOFF.md.

## v17 Low Tide

- [x] Build the opposing fish hall and departures arcade, connect the shops to the yard and stage the night shift.
- [x] Review the avenue from both chase approaches and the driver seat in a moving Windows player.
- [ ] Walk the shelter corners, check chair and curb contacts, test traffic at variable speed and profile frame times with GPU data.
- [ ] Bring the east wall and distant tower bases up to the street's standard before extending the district.

## v16 art direction

- [ ] Review the restaurant from both directions in a moving cab, with wet-road glare, lamp shadows, fog and foot traffic. Compare against the v15 camera before continuing.
- [ ] Give the counter a believable late shift with staff and nearby customers. Keep people grounded and avoid collisions with chairs.
- [ ] Resolve the blank lower floors flanking the market. Use shadow, texture variation and locally grounded architecture. Reserve the bowl sign for the restaurant.
- [ ] Profile render cost across a moving route with GPU timestamps. Fixed camera readings alone do not measure gameplay.

## v15 Lantern Row exterior review

- [x] Remove the repeating v14 gates. Reserve a single market location on block (2,2), facing west toward the street at x=172. Bring in the Future Slums 2 workshop restaurant, fruit shop and mechanic.
- [ ] Walk the shop thresholds, drive north and south and check the change between mesh levels in rain. Check vendor scale against an adult pedestrian.
- [ ] Give the businesses activity appropriate to the hour. Keep queueing and counter interactions clear of through traffic. No more identical free-standing structures at every entrance.
- [ ] Check the crossing at the old v14 Foundry camera for the remaining performance issue. The new Foundry still is a different location.

## v14 exterior asset review

Inventory checked against project prefabs, script references, OBJ groups and Blender library names. Existing Cyberpunk Mini Kit buildings overlap the wider kit families. Treat each model as a candidate until its silhouette and materials have been checked.

- [x] Neo Tokyo 2. Bring nine selected buildings into the kit, reserve sight lines through covered market entrances, and give industrial lots real fabrication equipment. Reuse Mission to Minerva science lab and 3D printer.
- [ ] Future Slums 2. Start with BldgSmFruitShop, BldgMdWorkshopRestaurant, BldgMdMarketplace and BldgMdMechanicShop. Pair with payphones, fuse boxes, pipe clusters and wall lamps. Use individual businesses to distinguish the two sides of the arcade.
- [ ] Neo Shanghai. Inspect BusShelter, HandTruck, SignageBoard, WallPlatformB, AirHandler and RoofPipes meshes and their texture coverage. Replace repetitive street furniture and add service access to otherwise blank elevations.
- [ ] Construction Vehicles. Stage a forklift beside loaded pallets at a service entrance. Reserve loader, excavator, dump truck and crane for an actual roadworks site outside through traffic.
- [ ] Cyberpunk Vehicles. Check completeness, pivots, materials and wheel separation on the motorcycle, lowrider, police car, sports car and SUV before traffic integration. Object names alone do not establish completeness.
- [ ] Defer Cyberpunk Interiors and room dressing behind windows. Exterior street identity comes first.

## v13 visual direction
- [x] Separate the distant skyline, street mist and lamplight. Check the cab and both elevated routes in stills.
- [ ] Check motion on Ultra, including low marker glare, fog transitions during flight, and long sight lines through rain.
- [ ] Give shopfronts and upper windows different patterns of occupancy, silhouettes and depth. Stage a late shift around one recognisable business.
- [ ] Carry street colour into the cockpit. Test dashboard readability against headlights and dark tunnels.

## v12 retest
- [ ] Approach stacked towers slowly, orbit at facade height and back away. Record any visible gaps or flashing, district, time and graphics preset.
- [ ] Check gutters, paving, vents and wall vegetation in multiple districts.
- [ ] Drive onto and off a kerb at an angle. Compare braking, drift entry and sustained slides by ear.

## 1. Make the street trustworthy
- [x] v11 stopped district cleanup from claiming shared prefab meshes. Same-name regression passed in the Editor.
- [ ] Drowned Mile, open lot by the bright vending machine under the elevated roads. Identify the actual blocking collider. Cross from both streets at low speed and diagonally at speed. Preserve visible walls, pier bases and kerb feedback. Repeat after a district change.
- [ ] Match collision to visible kit footprints and check LOD transitions. Scan North Works, Halo ramp merges and megastructure roofs for overlapping faces.
- [ ] Give small street props weight and breakaway thresholds. Glancing blows should scatter loose objects without registering as concrete impacts. Keep structural supports fixed.

## 2. Make the T-42 worth getting into
- [ ] Replace canopy lift from scratch. Cut an opening in the right-hand body shell and livery, separate door skin, frame and side glass, model jamb, sill, inner trim, hinge and actuator. Keep windshield, roof sign and opposite glass fixed.
- [ ] Unlatch, swing out for clearance, lift forward and upward, duck through the open aperture, settle into the seat, seal with two-stage sound and rain attenuation. Check head clearance frame by frame, skip, repeat entry and every body kit.
- [ ] Cockpit overhaul. Layer structural panels, recessed instruments, tactile switches, illuminated labels, vents and cab equipment. Connect speed, traction, flight, damage and dispatch to physical instruments. Preserve sightlines and prevent HUD duplication.
- [ ] Garage rebuild with authored sockets, part compatibility, paint and wear, fitted wheels, arch clearance at full lock and compression, wing and door clearance, preview and saved loadouts. Rework plates.

## 3. Make driving expressive
- [ ] Increase visible suspension travel and controlled rebound. Check braking dive, boost squat, cornering sway, landings and steady circles at multiple frame rates.
- [ ] Make drift initiation predictable, hold angle on throttle, recover with countersteer and avoid snap grip on exit. Compare keyboard and controller braking.
- [ ] Halo Loop. Blend wall normals across seams, preserve tangential speed, release cleanly on steering off, test all four corners in both directions. Assess which straight overpasses need new rideable geometry.
- [ ] Make collisions playful. Separate scrapes, glancing blows and heavy impacts with directional impulses, panel deformation, debris, sparks, sound, brief camera response and quick recovery. Test traffic, props and hard landings separately.

## 4. Sound and street life
- [ ] Replace the narrow stream-like rain texture with diffuse rain and surface detail. Test outside, doorway, deep interior, open door, sealed cab and cockpit.
- [ ] Revoice flight around thrust and air load. Reduce sustained whine. Vary tyre squeals by slip, load, surface and event. Check repeated drifts and extended flight by ear.
- [ ] Stage random encounters with advance cues, believable approach, interruptible interaction, departure and cooldown. Suppress interruptions during entry, dialogue, crashes and critical driving.
- [ ] Depot sitting, typing, vending and speaking clips. Check foot placement, ordinary idles and walk speed. Improve the yard.
- [ ] Traffic following, lane changes and junction priority. Improve drone readability.

## 5. Cinematic city and car
- [ ] Compare fixed views with Time Ghost environment reference. Shape local fog under lamps, depth haze, wet highlights, puddle ripples, cabin and interior bounce. Check highlights on paint and glass, including the overbright vending machine.
- [ ] Recheck distant reflection stability, close glass and fast movement at Ultra. Keep comparable paused and moving captures plus frame times.
- [ ] Neo Tokyo 2 and Neo Shanghai first. Resolve glass/light materials, prefab grouping, scale, bounds, LODs and collision. Raise kit coverage from 24% toward 40% only within frame budget.
- [ ] Integrate Cyberpunk Vehicles, Construction Vehicles, Cyberpunk Interiors and Future Slums 2. Use background Blender exports and keep licensed sources local.

## 6. Longer-term systems
- [ ] Territories, biome exits, fragile and timed deliveries, radio and trick-chain signal effects.
- [ ] Rework dispatch, gangs and biome story using the dialogue rules. Keep one voice per character.
- [ ] Update Archive design preferences, feedback and Design DNA. Replace Adam and verify remaining commercial licences before release.
- [ ] Every round, review regression captures, build a Windows playtest, update the handoff, commit and tag.
