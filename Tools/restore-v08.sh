#!/usr/bin/env bash
# Extract beside the current work. Never write over an existing project.
set -euo pipefail
parent=$(cd -- "${1:-$HOME}" && pwd -P)
cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.."
archive=Builds/Backups/WastelandCourier-v0.8-before-expansion.tar.gz
if [[ ! -r "$archive" || ! -r "$archive.sha256" ]]; then
    printf 'Keep the original archive and its checksum together in Builds/Backups/.\n' >&2
    exit 1
fi
sha256sum --check "$archive.sha256"
target=$(mktemp -d "$parent/WastelandCourier-v08.XXXXXXXX")
tar -xzf "$archive" -C "$target"
tar -dzf "$archive" -C "$target"
printf 'Restored and verified v0.8 in %s\n' "$target"
