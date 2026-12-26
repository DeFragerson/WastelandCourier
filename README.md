# Wasteland Courier

A Unity driving prototype about getting a loose load across rough country. The current **v0.8** test world is a 441 m loop with a six-wheel flatbed, cargo to handle on foot and changing weather.

**Resuming with a new agent?** Read [PROJECT_STATE.md](PROJECT_STATE.md) for the current decisions, controls, code locations and deferred work. [prompt.md](prompt.md) preserves the original design brief. Check `git status -sb` and `git log -1 --oneline` before editing.

![The truck at the depot in the afternoon](HaulTest.png)

## Play

Open the project root in Unity **6000.7.1f1**. Open [Assets/Scenes/HaulTest.unity](Assets/Scenes/HaulTest.unity), press Play and choose **test world**. The default build list still points at the template `SampleScene`. The checked-in scene is ready to play.

On the development machine, run `./Builds/Linux/HaulTest.x86_64` from the project root. For a fresh checkout with Linux Build Support, close that project's Unity editor first, then run this from the checkout root in Bash.

```bash
unity="$HOME/Unity/Hub/Editor/6000.7.1f1/Editor/Unity"
mkdir -p Logs
"$unity" -batchmode -nographics -quit -projectPath "$PWD" \
    -executeMethod MakeTrial.BuildLinux -logFile "$PWD/Logs/MakeTrial.BuildLinux.log" &&
    ./Builds/Linux/HaulTest.x86_64
```

`MakeTrial.BuildLinux` targets HaulTest directly. Keep the executable together with its data directory, shared libraries and font license. Git includes the source, serialized scene, Unity metadata, package lock, settings and reference captures. Unity regenerates `Library/`, `Temp/`, `Logs/`, `UserSettings/` and `Builds/` locally as needed.

## Quick playtest

1. Drive with **WASD** and look with the mouse. Let go of the mouse for three seconds to restore follow. Try **1**, **2**, **3** for empty, single crate and stack. Each reloads the course.
2. Stop and press **F**. Walk to the spare freight on the left. Jump with **Space**. Hold **left mouse** to carry, scroll to change reach, hold **right mouse** to rotate and release left mouse to drop. Lift the cargo over the bed rails. Face the truck with empty hands and press **F** to drive.
3. Press **M** for the [aerial map](Docs/v0.8/shipmap.png). Drag or use **WASD**, scroll to zoom, **Home** to reset and **Tab** for the journal. **Esc** returns to the road.
4. Press **backquote** below Esc in the world. Enter each line separately and close the console with **Esc**. Tap **L** for low beams or hold it for high beams.

```text
cheats on
time night
weather rain 0.6
status
```

The [console](Docs/v0.8/shipconsole.png) should report 85% grip. Try `weather fog 0.5` or `weather storm`. To restore ordinary play, use `time day`, `time speed 1`, `weather auto`, then `cheats off`. Relocking by itself leaves overrides active. **Save is a placeholder.** Returning to the title clears the session's world and cheat access. Quitting also clears remaps and settings.

## Verify a revision

Run the following Bash block from the repository root to test the committed revision in a disposable directory. This leaves an open editor and the installed player alone. For uncommitted changes, export the staged tree with `git checkout-index --all --prefix="$check/"` in place of the archive line.

```bash
(
set -eo pipefail
check=$(mktemp -d)
echo "Verification directory $check"
git archive HEAD Assets Packages ProjectSettings | tar -x -C "$check"
cd "$check"
set -u
unity="$HOME/Unity/Hub/Editor/6000.7.1f1/Editor/Unity"
mkdir -p Logs
for method in StateCheck.Run ViewCheck.Run RegionCheck.Run GripBench.Run WeatherCheck.Run DriveCheck.Run MakeTrial.BuildLinux
do
    log="$PWD/Logs/$method.log"
    extra=()
    if [[ "$method" == DriveCheck.Run ]]; then extra+=(-sweep); fi
    echo "Running $method"
    "$unity" -batchmode -nographics -quit -projectPath "$PWD" -executeMethod "$method" "${extra[@]}" -logFile "$log"
    grep -E '^(STATE OK|VIEW OK|CHECK |BENCH |WEATHER |DRIVE .* RESULT |BUILD OK)' "$log"
done
)
```

Inspect the `RESULT` lines for cargo retention. The full-throttle `rush` run deliberately skips braking. The 25 km/h cases should finish the loop and make the stop. The original sweep kept all four crates through 40 km/h and two at 45–55 km/h. Treat those results as a handling reference when tuning.

## v0.8 reference captures

Open [the 14-view weather comparison](Docs/v0.8/conditions.html) locally and use the arrow keys. Compare the [idle HUD](Docs/v0.8/idle.png) with the menu and map. The UI renders at 840×450 independently of world resolution.

| Recorded check | What to compare |
| --- | --- |
| [Course and climate](Docs/v0.8/course.txt) | Steering, grip, cargo, clock, weather, IDs and camera clearance |
| [Player](Docs/v0.8/player.txt) | 115 checks including keyboard, controller, lighting, UI and resets |
| [Jump](Docs/v0.8/jump.txt) · [Cargo](Docs/v0.8/crate-carry.txt) | Landing, ledge grace, pickup and driving away with a 70 kg crate |
| [Map](Docs/v0.8/map-test.txt) · [Rock collision](Docs/v0.8/stones.txt) | Tile capture, navigation and individual collider hits |

These are snapshots of the v0.8 tests. The batch commands rerun the editor checks. The player measurements used temporary probes outside the shipped game. Use the playtest above to spot-check a new player.
