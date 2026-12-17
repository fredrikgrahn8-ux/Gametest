#!/usr/bin/env bash
# Publishes the gateway, the cell server and the service host, and copies the compose file and
# the presets beside them: tools/publish-cluster.sh <out-dir>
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

cp "$root/cluster/compose.yml" "$out/compose.yml"
rm -rf "$out/presets"
cp -r "$root/cluster/presets" "$out/presets"
echo "cluster published to $out"
