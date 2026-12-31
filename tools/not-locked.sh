# Sourced by the scripts that draw. refuse_locked <folder>: ends the script when the folder lies in a locked one.

# The locked folders (README.md). realpath -m also resolves symlinks and .., so nothing need be there yet.
refuse_locked() {
    local root locked
    root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
    for locked in baselines measures recipes sentences look proportions thresholds bank .github .claude; do
        if [[ "$(realpath -m "$1")/" == "$(realpath -m "$root/$locked")"/* ]]; then
            echo "${0##*/} does not draw into $locked/ (it is locked); give a folder under out/" >&2
            exit 1
        fi
    done
}
