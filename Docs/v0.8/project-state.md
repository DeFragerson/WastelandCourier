# Wasteland Courier | HaulTest | v0.8 | 2026-12-28 CT

> Archived before The Hush Basin. For the current project, see [PROJECT_STATE.md](../../PROJECT_STATE.md).

## Resume

- NOW v0.8 code cleanup on main. Playable baseline = `d6b5d35`, handoff = `e40f7cb`. Check `git status -sb` + `git log -2 --oneline` before resuming.
- CLEANUP 2026-12-28 CT · HaulTrial.restart carries journal, climate + cheats across course reloads. CargoHands maps bodies to state. CourierBindings owns device activity. MenuInput + TerminalDisplay share navigation, layout and drawing. Editor/{BakeAssets,TrialCheck} share bake and QA setup. No scene, ID, tuning or save format changes.
- READ [README](../../README.md) play / build / QA. [prompt](../../prompt.md) original vision, setup handoff historical. Owner wants short agent notes here. Update after changes.
- AIM quiet delivery, weight + momentum, readable loose cargo. Keep third-person chase / first-person walk, muted matte low-poly PS1 / PICO-8 world, green lowercase terminal, minimal HUD. Keep current 15% bed assist as baseline.
- SCOPE test loop only. No save/load or pref persistence. Save stays disabled. Two sample journal entries. No jobs, cargo damage, upgrades, lightning or anomalies yet.
- ENV ~/Projects/WastelandCourier · Unity 6000.7.1f1 · URP 17.7 · Input System 6.7 · local Git (main). SampleScene + build list untouched.
- RUN ./Builds/Linux/HaulTest.x86_64 or Assets/Scenes/HaulTest.unity → Play → test world. Previews HaulTest.png + Builds/QA/UI/{journal,chart,settings,controls}.png.
- BUILD `MakeTrial.BuildLinux` builds HaulTest directly. Default build list = SampleScene. Use a separate checkout for batch runs while editor open. Source + .meta + scenes + bakes tracked. Builds / Logs / Library / Temp / UserSettings local.
- COMPARE [v0.8 weather](../../Docs/v0.8/conditions.html) · 14 captures + console recipes. [Map](../../Docs/v0.8/shipmap.png) / [HUD](../../Docs/v0.8/idle.png) / [console](../../Docs/v0.8/shipconsole.png). Other Builds/QA paths below local only.

## Play
- UI Esc / Start pause, resume · save disabled · exit to main menu starts fresh. Menus pause physics + audio. M / L3 map · J / RB journal · Tab opens map or swaps tabs · ←→ / LB RB swap · Esc / B close. ↑↓ or wheel entries, PgUp/Dn / RS scroll.
- PREF Esc → settings. Pixelation 456×256 → native, default 640×360 at 16:9. Left/right or wheel. Highlight pixelation / dithering / post + hold Shift or LT for live preview. Soft shadows fixed. Dither 0–3, default 2. Volume, look, v-sync, fps. Fullscreen at selected res, windowed fullscreen native.
- DISPLAY Linux fullscreen uses FullScreenWindow at chosen res, borderless desktop native. Editor skips resolution changes.
- GRID World only CourierOptions.pixelHeight (rows, 0 native). UI + HUD fixed 840×450 RT → nearest. 1280×720 logical coords. PrintPalette.hlsl shared Bayer. Rolling scanlines on menus / map / console only. HUD glyphs outlined, no panel.
- BIND remap controls → shared / driving / on foot. Click cell or arrows + Enter / pad A. In-group clash swaps, shared clash rejects. Esc / Start cancel. F9 / Y defaults. Fixed menu nav, analog axes. Bind.* names = preference IDs. Session only.
- HUD blank except bottom L after >5 s idle in cab + on-foot interaction. Look at truck ≤3.2 m for enter prompt. Near cargo = brackets, centre dot = grabbable. Hints track remaps + last device.
- KB WASD gas/steer/brake · Space handbrake · Ctrl ↓gear ×2 reverse · Shift ↑gear ×2 drive · W powers either. L tap low beams / hold high. 1 empty / 2 single / 3 stack (default) · R restart. Presets reset depot, keep climate, unlocks and binds.
- EXTRA hold Left Alt engine · Q/E indicators · H hazards. Pad D-pad ←/→ signals, ↓ hazards, ↑ beams.
- PAD LS steer · RT/LT gas/brake · A handbrake · X/B gear down/up · Y cycle · Select reset.
- LOOK Mouse / RS orbits truck without steering. FootMode owns relative capture + sensitivity. Esc / tabs release pointer. DriveLook holds world yaw for 3 s after last motion, eases back in 1.55 s. Static sphere cast retracts around obstacles. F resets chase.
- FOOT F / R3 exit below .55 m/s. Hands free + near cab or aiming at truck to enter. WASD + mouse / sticks. Space / A jump, remappable. ~.98 m apex, 85 ms grace, 110 ms buffer. PlayerState.grounded + verticalSpeed. Truck frozen on foot.
- GRIP Hold LMB / RT, release drops. E / X toggle. Wheel / D-pad ↑↓ range 1.05–4.7 m. RMB drag / LT + RS rotate. Q roll. Lift above rails. CargoHands spring + damped torque, partial gravity support. Obstruction breaks grip.

## Vehicle + cargo

- BED Electric Truck → Bed Resistance → Strength Percent 15 (0–100). Select to see local bounds. Final impulse scalar incl. clamp + spin. COM in volume, velocity relative to truck at load, skips held. No joints. BedResistance.cs default also used on rebake.
- RIG Kenney Car Kit delivery-flat remesh, Ural-inspired. Fleet/CREDITS.md. Ezereal AWD + free third axle, 1500 kg. All 6 tire radii ×1.10 from v0.7 → .46805 m. Width scale 1.15. Axle drop .16755, spawn lift .2656 incl. cargo. CG preserved. 61.5 / 12 km/h, contact drive force ×.75. Low / high lamps 30 / 54 m. Deck 2.12 × 3.30, local y .90, z −3.70 to −.40.
- DEPOT left at start. 2 Aegis wood spares + 9 Quaternius Zombie Apocalypse Kit props (5–96 kg). See Depot/Sources.txt. Stock wood 70/36/18 kg tower + 70 kg aft.

## State + presentation

- STATE HaulTrial.State → serializable WorldState v1. RefreshState() for same-frame pose read. World m, look °, m/s, rad/s. Feet / seat + vehicle ID, jump, grip, journal selection + unlock IDs. Truck pose/gear/engine + cargo poses, velocities, active + kind. ClimateState clock + day, rate, automatic, seed, front, remaining + fade endpoints. No save/load yet.
- IDs haul-test / truck.07 / CargoIdentity on 4 freight + 9 depot + 2 runtime spares. Preserve IDs across rebakes. Empty string = none. Fresh title resets world + cheat access. HaulTrial.Options = separate serializable CourierOptions v1 + bindings, survives title. No prefs I/O.
- RESET R / load preset resets poses + cargo. Keeps journal selection + unlocks, climate incl. pinned overrides, cheat flag, settings + remaps. Title clears world + cheats, keeps options. App restart clears options too.
- LORE Assets/Courier/Resources/Journal → Create > Courier > Journal entry. Unique stable id, order, unlockedAtStart, title/stamp, body incl. <i>, optional Texture2D portrait + caption. Starters depot.supper, quarry.radio. Unlock via State.player.UnlockEntry(id). Keep unknown IDs.
- FX Green Liberation Mono, bold HUD. SurfaceFinish URP Lit → ClaySurface, pigment cells + wet ground glints + lamp faces. Optional film, Bayer independent. PC SSAO .4 / radius .3. CloudBake.Bake → CloudVeil.

## Clock + weather

- CONSOLE in world backquote opens / closes, Esc closes, ↑↓ history. cheats on → help / status. cheats off relocks. Time paused inside console. Remap excludes backquote.
- TIME time day / night / dawn / dusk / 17:30. time speed 0 freezes clock only, 1 normal, max 120. Start 15:00, 24 real min per day. SetSky(SkyProfile) swaps sky + light keys without resetting clock / forecast. Resources/Valley.asset + CopperSky.mat + DrySky.shader.
- WX weather fog 0.6 / rain 35% / storm / clear. Manual until weather auto. weather next starts next fade. Random clear 65–155 s, fog/rain 42–110 s, 10 s fades. Rain ≥.75 storm, all rain .85 grip fore + lateral, handbrake preserved. RoadGrip dry values cached. RainField world streaks + Drizzle / Squall SFX. Front[] data in Valley.asset. Effects read WeatherSystem.Current. Extinction stays on if film off.
- CMD `status` grip + clock + auto timer. `weather rain 0.6` = 60%, also accepts `60%`. Fog / rain default .5. `weather clear` pins clear. `weather auto` resumes timer, `weather next` advances now + enables auto. `cheats off` locks commands only.
- EXTEND HaulTrial.Awake → WeatherSystem.Setup. Tune loaded [Valley.asset](../../Assets/Courier/Resources/Valley.asset), cyclic light keys sorted by hour. SetSky swaps visuals only. Forecast keeps original season + independent RNG. New event → Front id + weight + bounds + peak, Weather.Blend channels, effect reader, console help + WeatherCheck. Rain loop audio = original synthesized Drizzle.ogg / Squall.ogg.
- REF [Rogland sunset](https://polyhaven.com/a/rogland_sunset) + [clear night](https://polyhaven.com/a/rogland_clear_night) by Greg Zaal, visual refs only. [Unity skybox](https://docs.unity3d.com/6000.0/Documentation/Manual/shader-skybox-procedural.html) sun / directional light. Original procedural sky.

## World + assets

- ART Quaternius Ultimate Nature Pack CC0, 26 source OBJs + MTLs + license under Assets/Courier/Verge. Dry valley.prefab = 117 trees, 424 rock instances incl. pebbles + distant mesas, 621 grasses / scrub. Fixed seed, 544 static colliders on trunks + all rocks incl. gravel. Cargo IDs unchanged.
- BAKE Courier → Rebuild roadside scenery (HaulTest) or Roadside.Bake batch. Replaces generated prefab + Pigments via Editor/Roadside.cs. MakeTrial.Make also includes it. Recapture atlas after scenery edits.
- MAP M · drag / WASD pan, wheel over map or ± zoom .8–5×, Home reset. Pad LS / triggers / Y. RouteCapture.Bake = Courier > Capture test world map, graphics required. 4×3 ortho mosaic of terrain / paint / static valley, no truck or cargo. +Z right. 3808×2184 → Builds/QA/test-world-aerial.png + Resources/TestWorldAtlas.png. RouteMap clouds, markers, scale.
- LOOP 441 m CW +Z. Ruts 24–46 m → bumps 53/60 → climb → adverse camber R32 → descent → STOP ~280 → flat return. Posts visual only.
- SRC Assets/Courier · HaulTrial camera/presets/idle · FootMode walk/input · CourierMenu pages · Editor/{MakeTrial,TestTrack,FleetTruck,DepotProps} bake. Keep Fleet/Source~. Rebuild HaulTest overwrites generated scene/assets.
- CREDITS [truck](../../Assets/Courier/Fleet/CREDITS.md) · [depot](../../Assets/Courier/Depot/Sources.txt) · [verge](../../Assets/Courier/Verge/CREDITS.md) · [mono](../../Assets/Courier/LiberationMono-License.txt).
- PATCH AK MapEditor/Scripts/{BezierCurveDrawer,TrafficLineDrawer,RoadEditor}.cs UNITY_EDITOR guards for Linux. Recheck on vendor update.

## Import notes

- FRESH Unity 6000.7.1f1 can reserialize template files in Assets/Settings + ProjectSettings during import/build. Check diffs separately from authored changes. [Isolated checks](../../README.md#verify-a-revision) keep that churn out of the working copy.
- LEGACY 4 unresolved GUIDs inherited from v0.7 Ezereal demo. TMP font + material share one GUID on disabled Canvas / Overlay Canvas. Courier terminal uses bundled Liberation Mono. Truck engine, tire and bump clips absent. EzerealSoundController.useSounds = false. Four suspension detectors still have silent sources. Assign clips + wire engine / tire sources before enabling truck audio. Rain audio independent.

## Verification

- CLEANUP All six Unity checks passed. Stop + retention matched across 11 cases, individual crate paths vary between runs. Scene + roadside rebakes match after normalizing local IDs. Cloud + atlas PNGs identical. Temporary probe passed 27 checks in Play mode + Linux incl. remaps, journal, weather, restart and title reset. Clean Linux rebuild passed in a disposable copy.
- REPRO `d6b5d35` exported from Git index, empty Library. Six editor checks + 11 drive cases incl. sweep, Linux rebuild OK. Fresh player → test world → cheats on → 17:30 / fog 25% → night / rain 60% → grip 85%, headlights + map OK. No temp QA scripts needed to build.
- QA closed project or copy, Editor binary -batchmode -nographics -quit -projectPath "$PWD" -executeMethod DriveCheck.Run -sweep -logFile /tmp/haul.log. -undamped / -fullDamping comparisons. Swap method + omit -sweep for ViewCheck.Run, StateCheck.Run, WeatherCheck.Run, RegionCheck.Run, GripBench.Run, MakeTrial.BuildLinux.
- PASS StateCheck IDs + JSON round trips. RegionCheck held/outside exempt. GripBench mass response. 441 m laps 25 km/h empty/single/full. 15% stack retained 4/4 through 40, 2/4 at 45–55. Builds/QA/{drive-results,bed-region,grip-mass}.txt.
- PASS ViewCheck 883 samples clear ≥6 m from centre, camera at 30/60/120 Hz + occlusion. Fresh project copy rebuild passed. Linux KB/mouse + pad orbit, return during acceleration, steer independently, F, menu capture, resolution and preview, cargo. Builds/QA/Render/*.txt. Test probes excluded.
- PASS WeatherCheck 80 fronts / fades + deterministic replay, 1440 sky samples, lock + relock, flat turn sideslip dry 3.845° wet 8.926°. Player controls, tap / hold beams, 70 kg load, sky swap, audio, reset, journal, map + jump checked. Logs Builds/QA/{Weather,jump.txt,map-test.txt,wheels.txt,stones.txt}.
- PASS Linux release real key events incl. time 17:30, weather fog 25%, time night, weather rain 0.6 → 85% grip. FieldConsole prefers native text, ordered keys fallback. Builds/QA/Weather/ship*.png · 115 player checks in player.txt.
- REFS [editor results](../../Docs/v0.8/course.txt) · [player results](../../Docs/v0.8/player.txt) · [jump](../../Docs/v0.8/jump.txt) · [map](../../Docs/v0.8/map-test.txt) · [rocks](../../Docs/v0.8/stones.txt) · [cargo](../../Docs/v0.8/crate-carry.txt). Player probes temporary. See README for repeatable editor checks + manual smoke test.
- NEXT await owner play feedback. Useful comparison = same loaded corner dry / wet, visibility at night + fog, idle HUD contrast. No additional features selected.
