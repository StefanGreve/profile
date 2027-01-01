#!/usr/bin/env bash
set -euo pipefail

workspace="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$workspace"

sudo chown vscode:vscode src/*/bin src/*/obj
git config --global --add safe.directory "$workspace"
make setup

profile_directory="$(dirname "$(pwsh -NoProfile -Command '$PROFILE.CurrentUserAllHosts')")"
config="$profile_directory/profile.config.json"
install -D -m 644 profile.config.json "$config"
sed -i -E 's/("Enable(BatteryStatus|Timestamp)":[[:space:]]*)false/\1true/' "$config"
