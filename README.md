# Wasteland Courier · The Hush Basin

One six-wheel flatbed, ten settlements and a voice on the wrong frequency. Take the long way round on the M2, or put the load at risk on an old quarry cut. The road stays open after the story ends.

| Platform | Game | Checksum |
| --- | --- | --- |
| Windows 64-bit | **[Download ZIP · 44.1 MiB](https://github.com/DeFragerson/WastelandCourier/raw/refs/heads/downloads/WastelandCourier-HushBasin-Windows-x86_64.zip)** | [SHA-256](https://github.com/DeFragerson/WastelandCourier/raw/refs/heads/downloads/WastelandCourier-HushBasin-Windows-x86_64.zip.sha256) |
| Linux x86-64 | **[Download TAR.XZ · 30.9 MiB](https://github.com/DeFragerson/WastelandCourier/raw/refs/heads/downloads/WastelandCourier-HushBasin-Linux-x86_64.tar.xz)** | [SHA-256](https://github.com/DeFragerson/WastelandCourier/raw/refs/heads/downloads/WastelandCourier-HushBasin-Linux-x86_64.tar.xz.sha256) |

[Installation and checksum instructions](https://github.com/DeFragerson/WastelandCourier/tree/downloads)

[73-second gameplay preview](Builds/WastelandCourier-HushBasin-Preview.mp4) · [Field guide and game captures](Docs/Frontier/index.html) · [Test results](Docs/Frontier/checks.md) · [Project notes](PROJECT_STATE.md) · [Original brief](prompt.md)

![Mail truck approaching a field of airborne metal at sunrise](Docs/Frontier/highway.png)

## Play

Extract the whole archive and keep the files together. You can play without installing Unity.

- **Windows** — Right-click the ZIP, select **Extract All**, then open `WastelandCourier.exe` in the extracted folder.
- **Linux** — Extract the TAR.XZ, open a terminal in the game folder and run `./WastelandCourier.x86_64`.

Pick one of three service slots with left and right, then choose **new service**. **Continue** resumes that slot. Settings are shared. You can turn off storm flashes before starting. **Proving ground** keeps the original 441 m test course available for practice.

In Unity **6000.7.1f1**, open [HaulTest.unity](Assets/Scenes/HaulTest.unity) and press Play. The district is generated when you start the service. The editor's default build list still points at the template scene.

### First run

1. Accept **the pilot light** at Switchyard. Leave auto loading on for the first trip. Follow the amber arrow up the M1. Ease off before turns and brake early to keep the load in place.
2. Stop by Cinder's dispatch office, press **T** or **Y** and deliver the case. The clerk pays in district scrip (sc). Check the **service** page and fill up here. The next three offices start without fuel service.
3. Use the **map** to plan your next trip. Compare main roads and shortcuts. The fuel estimate accounts for surface, load, climb and engine upgrades. Dispatch will also warn if you might arrive without enough fuel to reach a pump. Leave a margin for idling and detours.
4. Visit a workshop at Switchyard, Kiln Nine, Iron Market or Floodgate. The ground winch costs **210 sc**. Aim the chase camera where you want to go, including behind the cab, and hold **V** or **LB**. Release to detach. It works with an empty tank. Give the drum time to cool between long pulls. The first clean delivery and discovery bonus cover the cost if you save the money.

### Default controls

| Action | Keyboard and mouse | Gamepad |
| --- | --- | --- |
| Steer, accelerate, brake | A/D, W, S | Left stick, RT, LT |
| Handbrake and lights | Space, tap or hold L | A, tap or hold D-pad up |
| Shift down / up | Ctrl / Shift | X / B |
| Look around | Mouse | Right stick |
| Get out or enter while stopped | F | R3 |
| Walk, jump | WASD, Space | Left stick, A |
| Hold or toggle a grip | Left mouse or E | RT or X |
| Reach and rotate cargo | Wheel, right drag | D-pad up/down, LT + right stick |
| Roll a held case | Q | LB |
| Dispatch, search or talk | T | Y |
| Choose page, row, action | Left/right, up/down, Enter | LB/RB, D-pad, A |
| Preview the truck or try a part | Hold P, arrows to orbit | Hold LT, right stick |
| Compare with the current truck | Hold Shift during the preview | Hold A during the preview |
| Map, journal | M, J | L3, RB |
| Switch map and journal | Tab | LB / RB |
| Winch or request a tow | Hold V, R | Hold LB, Select |
| Pause, save, settings, title | Esc | Start |

Stop, shift down **twice** and apply throttle to reverse. Shift up twice for drive. Q/E signal on the road, H toggles hazards. Hold Left Alt for ignition or use **service → ignition**. On a controller, D-pad left/right signal and down toggles hazards. Remap gameplay controls in settings. Click a dispatch row to read it, then click the amber action to commit.

## Working the district

- **Jobs.** An asterisk marks the 15-part story. A plus marks field work including hand recoveries, relay signatures and slow readings inside drifts. Each town has its own field order and three rotating local contracts. Rest or complete a delivery for fresh offers. The final choice affects the basin and an optional trip from Reed Port.
- **Pay.** Bring every case for story and field work. Local offices can accept a partial shipment. Impacts damage individual cases. Pristine runs pay a streak bonus starting with the third. Time windows affect premiums. The commissions page pays additional one-time awards. The record tab has the ledger.
- **Public works.** After two deliveries, open **dispatch → works** to choose a project. Buy a permanent share at the first supplier and bring both loads, one at a time. Each run pays a mileage allowance. Reopen diesel service at Kiln Nine or Northstar, or open the workshop at Reed Port. Signs, buildings, fuel routing and map services change with your progress. If you give up a shipment, you keep the share.
- **Trade.** After six signed jobs you can spend your own scrip on one to four cases of regional goods. Set the load size at the top of the trade page. Compare nine buyers. A shortage pays well. A surplus can mean a loss. Prices hold until sale, even overnight. Change buyer on the road or sell directly at any other office. Repacking and towing cut the price by 20% and forfeit premiums. Discarded stock gets no refund. Visit all ten towns as a seller to earn copper verdigris paint.
- **Loading.** Choose hand loading before taking a job for an extra 25% on a complete, unassisted shipment. Stage the truck on level ground with room on its right. Lift cases over the rail. A ratchet strap can secure one upright case. A red cross marks spilled cargo. Choose **inspect freight** to track a case until you recover it.
- **Route planning.** Click an office or a visible marker. For the office list, use up/down and Enter. Scroll or use the triggers to zoom. Drag, use WASD or the right stick to pan. Right-click to mark terrain or use G / Select at the centre. P / D-pad right opens the elevation profile and compares both routes. The active route is amber. R / X switches to the other route. Zoom in for road numbers. F / R3 pins the nearest pump. Refuelling there restores the job route. Home / Y returns to the job at any time.
- **Diesel.** Switchyard, Cinder, Iron Market, The Siphon and Reed Port sell fuel from the start. Buy at the desk or park alongside the island, approach on foot, face a pump and hold grab. Self-service gives four litres for the price of three. Fuel burns at idle. A reserve can carries ten more litres. If stranded, call for recovery even without funds. With a load, a tow returns you to the last office or to the sender for cases left there. Recovery supplies at least 6 L. At a dry stop it also covers the estimated trip to the nearest pump with a margin for the climb. Towing or repacking forfeits premiums and clean credit. A yard crew can retrieve cargo lost en route. Cases left at the sender have to leave that yard on the truck.
- **Hardware.** Upgrade mud tires, suspension, injectors, air brakes, saddle tanks and bed liner through three levels each. Fit a receiver to find lost post, a damper to cut drift forces or a field camera to document the route. Try each fitting on your own truck before spending scrip. Changes to the truck and purchased paint persist.
- **Safe collections.** After you fit the winch, use **service → safe collections** to mark the nearest red postal safe. Stop 5 to 22 metres from the door. Face it with the camera, then hold V or LB to pull the lock. Walk up empty-handed and press T or Y for the pouch. Each pays 135 sc. All six unlock postal scarlet paint.
- **Stranded drivers.** Look for W on the map with the winch fitted. **Service → stranded drivers** marks the nearest call. Park on the road opposite the bogged van, face its tow eye with the camera, then hold handbrake and winch together. The driver chocks the wheels if you let go. All three rescues earn a cooling kit for your drum.
- **On foot.** Search the 18 lost post sites and stop at roadside flags to help travellers. With a camera fitted and empty hands, hold rotate to frame, use reach to zoom and press grab to shoot. Photograph the keepers, three kinds of drift and your truck for scrip. Each subject has one replaceable print. There's also a free postcard slot. R / X filters the journal.
- **Night archive.** A field camera opens three leads under **dispatch → record**. A question mark marks each lookout. Between 19:00 and 05:00 face south and watch the skyline. The evening bunk costs 12 sc at any office with an empty manifest. Each first print earns 185 sc. All three earn indigo paint. There are 18 slots in the album including the postcard.
- **Visibility.** Adaptive instruments shrink on the move after your first delivery. Settings offer full, minimal and hidden road displays, road, wide or close chase views, adjustable pixelation and dithering, and a switch for storm flashes. Hold Shift or LT on the camera setting to preview your view from the cab’s chase camera. Tap the light control for low beams or hold for high. Your choice survives a reload.

## Progress and recovery

The game saves after transactions, periodically on the road and on a normal exit. **Esc → save** records an extra checkpoint. Continue seats you in a stationary truck. Loose freight stays in the world. A held object is released on resume. Practice has no career save.

Unity stores these files under `Application.persistentDataPath/WastelandCourier`. On Linux the default is `${XDG_CONFIG_HOME:-$HOME/.config}/unity3d/DefaultCompany/Wasteland Courier/WastelandCourier`.

- `line01.json`, `line02.json` and `line03.json` hold independent runs. A readable `.bak` is used if the selected record fails validation. An unreadable slot asks before replacement. Unreadable files are preserved with a timestamp and `.unreadable` suffix.
- Confirming a new service archives the previous run in the selected slot as `previous.json`, `previous02.json` or `previous03.json`, respectively. To restore it, close the game, preserve the entire save folder and copy the archive over the matching line file.
- `preferences.json` stores options and bindings. `Prints/` holds local JPEGs named for the run and subject. Keep that directory with the save.

### Restore the pre-expansion project

The local snapshot includes the v0.8 source, uncommitted cleanup, project configuration, reference material and original Linux player. It lives in the ignored `Builds/Backups/` folder. Keep a separate copy before cleaning build outputs. From the project root, run [`./Tools/restore-v08.sh`](Tools/restore-v08.sh). It checks the archive, extracts a new directory under your home folder and compares every restored file. It prints the new path and leaves the expansion in place. To choose an existing parent directory, pass it as the first argument.

Open that directory with Unity or run its `Builds/Linux/HaulTest.x86_64`. The original Linux build also remains in the current workspace. A [separate v0.9 source snapshot](Builds/Backups/WastelandCourier-v0.9-HushBasin-source.tar.gz) preserves this expansion, including untracked scripts and Unity metadata. Each archive has an adjacent SHA-256 checksum. Keep a copy outside this project for safekeeping.

## Build

In Unity, choose **Courier → Build Wasteland Courier for Linux**. For a fresh checkout with Linux Build Support, close the editor for that copy first, then use Bash from the root.

```bash
unity="$HOME/Unity/Hub/Editor/6000.7.1f1/Editor/Unity"
mkdir -p Logs
"$unity" -batchmode -nographics -quit -projectPath "$PWD" \
    -executeMethod MakeTrial.BuildFrontier -logFile "$PWD/Logs/build.log" &&
    ./Play.sh
```

Keep the executable, data directory, shared libraries and font license together. The old `MakeTrial.BuildLinux` entry point builds the current code to the legacy path and will replace that local player. Builds, logs, user settings and Unity caches are ignored by Git.

## Verify a revision

Use a disposable copy to check the current working tree while an editor is open. For the committed revision, replace the copy command with `git archive HEAD Assets Packages ProjectSettings | tar -x -C "$check"`.

```bash
(
set -euo pipefail
check=$(mktemp -d)
printf 'Verification directory %s\n' "$check"
cp -a Assets Packages ProjectSettings "$check/"
cd "$check"
unity="$HOME/Unity/Hub/Editor/6000.7.1f1/Editor/Unity"
mkdir -p Logs
for method in StateCheck.Run ViewCheck.Run RegionCheck.Run GripBench.Run WeatherCheck.Run DriveCheck.Run BasinCheck.Run MakeTrial.BuildFrontier
do
    log="$PWD/Logs/$method.log"
    extra=()
    if [[ "$method" == DriveCheck.Run ]]; then extra+=(-sweep); fi
    "$unity" -batchmode -nographics -quit -projectPath "$PWD" -executeMethod "$method" "${extra[@]}" -logFile "$log"
    grep -E '^(STATE OK|VIEW OK|CHECK |BENCH |WEATHER |DRIVE .* RESULT |BUILD OK)' "$log"
done
)
```

To run the campaign driving test, use `./Tools/drive-check.sh` from a Linux shell. Set `UNITY` to override the editor path. It builds a separate test player with its own temporary saves. It checks reverse, downhill steering, a winch rollover and ten heavy freight recovery scenarios, then drives both endings, reopens all three yards and trades at all ten stops using the same truck and scrip earned on the main roads. It prints the project and log directory under `TMPDIR` (default `/tmp`). Keep a few GB free there. The test driver stays outside the shipping project. The first import can take several minutes to compile shaders.

Read the [district checks](Docs/Frontier/checks.md) for what was tested. The full-throttle `rush` course deliberately skips the stop. In the proving ground, 1/2/3 reload empty, single and stacked presets. R restarts. On gamepad Y cycles and Select restarts. The original [weather comparison](Docs/v0.8/conditions.html), [course measurements](Docs/v0.8/course.txt) and [v0.8 player notes](Docs/v0.8/player.txt) remain available.
