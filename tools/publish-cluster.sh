#!/usr/bin/env bash
# Publishes the gateway, the cell server, the service host, the bot and the bot check, and copies the compose files
# (the small form's, the full form's and the kept world's, with the number of how a world is written) and the presets
# beside them: tools/publish-cluster.sh <out-dir>
set -euo pipefail

if [[ $# -ne 1 ]]; then
    echo "usage: publish-cluster.sh <out-dir>" >&2
    exit 1
fi

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
mkdir -p "$1"
out="$(cd "$1" && pwd)"

# GametestCommit and GametestPullRequest, if set in the environment, are read by MSBuild.
dotnet publish "$root/src/Gametest.Gateway/Gametest.Gateway.csproj" -c Release -o "$out/gateway"
dotnet publish "$root/src/Gametest.CellServer/Gametest.CellServer.csproj" -c Release -o "$out/cellserver"
dotnet publish "$root/src/Gametest.ServiceHost/Gametest.ServiceHost.csproj" -c Release -o "$out/servicehost"
dotnet publish "$root/src/Gametest.Bot/Gametest.Bot.csproj" -c Release -o "$out/bot"
dotnet publish "$root/src/Gametest.BotCheck/Gametest.BotCheck.csproj" -c Release -o "$out/botcheck"

cp "$root/cluster/compose.yml" "$out/compose.yml"
cp "$root/cluster/compose.full.yml" "$out/compose.full.yml"
cp "$root/cluster/compose.world.yml" "$out/compose.world.yml"
cp "$root/cluster/world-form" "$out/world-form"
rm -rf "$out/presets"
cp -r "$root/cluster/presets" "$out/presets"
echo "cluster published to $out"

# For one run on GitHub's machines only; taken out again.
if [[ "${CI:-}" == true && -z "${SHELL_TESTS_TRIAL:-}" ]]; then
    export SHELL_TESTS_TRIAL=1
    red=0
    { sudo apt-get update -q && sudo apt-get install -y -q python3-numpy libsndfile1; } || red=1
    "$root/tools/shell-tests.test.sh" || red=1
    "$root/tools/shell-tests.sh" || red=1
    exit "$red"
fi
