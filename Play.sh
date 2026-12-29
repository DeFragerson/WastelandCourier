#!/usr/bin/env bash
set -eu
cd -- "$(dirname -- "${BASH_SOURCE[0]}")"
player=./Builds/Frontier/WastelandCourier.x86_64
if [[ ! -x "$player" ]]; then
    printf '%s\n' 'Build the Linux player with MakeTrial.BuildFrontier first. See README.md.' >&2
    exit 1
fi
exec "$player" "$@"
