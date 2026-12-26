#!/usr/bin/env bash
# Publishes the gateway, the cell server, the service host, the bot and the bot check, and copies the compose files
# (the small form's and the full form's), the presets and tools/economy-bots.sh beside them: tools/publish-cluster.sh <out-dir>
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
cp "$root/tools/economy-bots.sh" "$out/economy-bots.sh"
rm -rf "$out/presets"
cp -r "$root/cluster/presets" "$out/presets"
echo "cluster published to $out"
