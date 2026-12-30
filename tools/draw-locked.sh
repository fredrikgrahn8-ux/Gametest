#!/usr/bin/env bash
# Draws all that is locked by a picture or a measure, in one go: tools/draw-locked.sh <out-dir>
#
# Today that is the weapons' two sheets, their measures and the telephone pages, from <repo>/recipes/weapons.tsv
# (tools/draw-sheet.sh, which says what is written and what RECIPES, GODOT and APPROVED mean).
# Exit 0 only when all of it is drawn.
set -euo pipefail

if [[ $# -ne 1 ]]; then
    echo "usage: draw-locked.sh <out-dir>" >&2
    exit 1
fi
tools="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

"$tools/draw-sheet.sh" "$1" weapons

# What else is locked is drawn here, each into a folder of its own under <out-dir>.

echo "drew all that is locked into $1"
