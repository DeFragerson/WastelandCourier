# Wasteland Courier · The Hush Basin · v0.9

## Resume

- Working tree on `main` over `e40f7cb`. Check `git status -sb` before editing. The v0.8 cleanup and v0.9 work include new source files and Unity metadata. Preserve uncommitted changes. Unity can independently reserialize both render pipeline assets under `Assets/Settings`.
- Read [launch and controls](README.md), [original vision](prompt.md), [guide](Docs/Frontier/index.html) and [checks](Docs/Frontier/checks.md). The [previous handoff](Docs/v0.8/project-state.md) describes the proving ground. Keep this file short.
- Local backup before the expansion includes uncommitted cleanup and the old player in `Builds/Backups/WastelandCourier-v0.8-before-expansion.tar.gz`. Use `./Tools/restore-v08.sh` to [extract to a new folder](README.md#restore-the-pre-expansion-project). The local v0.9 source archive is `Builds/Backups/WastelandCourier-v0.9-HushBasin-source.tar.gz`. Builds, logs and caches are ignored. Preserve the backup before cleaning builds.
- Unity 6000.7.1f1, URP 17.7, Input System 6.7. Use [HaulTest.unity](Assets/Scenes/HaulTest.unity) or `./Play.sh`. Build with `MakeTrial.BuildFrontier` into `Builds/Frontier`. The template scene and default build list are untouched. `MakeTrial.BuildLinux` still targets the old player path.

## Direction

One six-wheel truck. Quiet drives with an open view of loose freight, first-person stops and rare strange events. Keep the muted low-poly scenery, distinct industrial silhouettes, warm windows and green terminal. The 441 m practice loop remains for handling comparisons. Base bed assist is 15%.

- New service opens Switchyard dispatch. Two endings across 15 story jobs, a ferry postscript, 10 field orders, three rotating locals per office, 12 commissions and six public works shipments. Open-ended service continues after the last letter.
- Scrip buys parts, field gear, paint, fuel, repairs, bunks, recovery, shares in closed yards and stock for resale. After six deliveries, `Exchange` sets demand at nine buyers. The edition on the manifest freezes the prices until sale. A new buyer never restacks the load. A share survives cancellation. The second project receipt physically opens a pump at Kiln Nine or Northstar, or a workshop at Reed Port. Query `Waybill.FuelPrice` and `Workshop` for live services.
- Off the line, look for 18 lost post sites, 12 drift fields, 12 roadside calls, six winch safes, three stranded vehicles and three night sightings. There are 18 photo slots. The camera adds leads to the record page, evening bunks and map markers. Time, weather, station details and radio traffic react to progress.

## Source map

- [HaulTrial](Assets/Courier/HaulTrial.cs) loads the menu, proving ground or pending career. The district is built at runtime. `CourierMenu` arbitrates controls, pause and cursor. `FootMode`, `CargoHands`, `BedResistance`, weather and rendering are shared. Preserve binding IDs and cargo IDs across rebakes.
- [Frontier](Assets/Courier/Frontier) contains the district. `Basin` supplies 38 nodes and 59 links to `Landscape`, `Itinerary`, signs and `BasinChart`. `RouteProfile` compares the alternative itinerary on a paused map. World units are metres, north is +Z. Road array order matters for encounters and field targets. Yard meshes live in `Outpost*`. Preserve the positions used for staging, photography, fuel hoses and service signs.
- `Career` and its partials own transactions, freight, physical tools and encounters. `DispatchDesk` is the board. `Freight` owns offers and payouts. `Rig` adjusts the original Ezereal controller before weather applies grip. `RigAudio` uses original procedural effects. The vendor sound controller stays off. The menu runs quiet key sounds and title rain through the same master volume. Keep the two small EzerealCarController fixes for analog reverse and downhill steering when updating the controller.
- `Waybill` wraps `WorldState`, `RigState` and stable progress masks. Preserve enum values, bit positions, journal IDs and the scene's four freight IDs. The title selects one of three slots. `Records` validates temporary writes, backs up the selected file and preserves the previous service on replacement. [Save paths](README.md#progress-and-recovery). Unreadable records are kept on replacement. Practice never writes a career.
- Backquote opens the field console. `cheats on` then `help`, `status`, `time 17:30`, `weather storm`, `weather auto`. Clock and forecast persist in service saves. Use an isolated save for tests.
- [Truck](Assets/Courier/Fleet/CREDITS.md) · [depot](Assets/Courier/Depot/Sources.txt) · [verge](Assets/Courier/Verge/CREDITS.md) · [type](Assets/Courier/LiberationMono-License.txt). Preserve Fleet/Source~ and AK MapEditor editor guards. Scene, scenery, cloud and atlas bakes overwrite generated assets.

## Checks

Use the [isolated Unity workflow](README.md#verify-a-revision) when the working copy is open. Seven editor checks cover the proving ground and district. `./Tools/drive-check.sh` builds a disposable test player, checks steering and recovery, drives both story branches and resumes one record twice for six public works loads and ten market sales. Keep the driver outside Assets. Use `MakeTrial.BuildFrontier` without test scripts for the playable build.
