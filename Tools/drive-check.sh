#!/usr/bin/env bash
# Build and drive from the current source, including uncommitted work.
set -euo pipefail
cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.."
unity=${UNITY:-"$HOME/Unity/Hub/Editor/6000.7.1f1/Editor/Unity"}
check=$(mktemp -d "${TMPDIR:-/tmp}/courier-drive.XXXXXXXX")
printf 'Isolated Unity project and logs in %s\n' "$check"
cp -a Assets Packages ProjectSettings "$check/"
cp Tools/BasinDrive.cs "$check/Assets/"
cd "$check"
mkdir -p Logs
"$unity" -batchmode -nographics -quit -projectPath "$PWD" \
    -executeMethod MakeTrial.BuildFrontier -logFile "$PWD/Logs/build.log"
grep '^BUILD OK' Logs/build.log
for route in recovery main shortcut works trade
do
    save=$route
    if [[ "$route" == works || "$route" == trade ]]; then save=main; fi
    export XDG_CONFIG_HOME="$check/saves/$save"
    mkdir -p "$XDG_CONFIG_HOME"
    log="$check/Logs/$route.log"
    status=0
    timeout 600 Builds/Frontier/WastelandCourier.x86_64 -batchmode -nographics \
        -drive-basin "$route" -logFile "$log" >"Logs/$route-stdout.txt" 2>&1 || status=$?
    grep -E '^(ROAD |Exception|.*Exception:|Error:)' "$log" || true
    if [[ "$status" -ne 0 ]] || ! grep -q '^ROAD PASS' "$log"; then
        printf 'Drive failed. See %s\n' "$log" >&2
        exit 1
    fi
done
