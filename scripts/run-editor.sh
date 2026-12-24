#!/bin/zsh
# Builds and starts the AGS Editor for macOS. Optional argument: path to a Game.agf to open.
# Build/Run inside the editor need the AGS tools (scripts/build-upstream-tools.sh) and rooms need
# libagsnative (scripts/build-native.sh).
# Built self-contained, with the .NET 10 runtime the app ships with, so a newer SDK (e.g. .NET 11 from
# Homebrew) works without an installed .NET 10 runtime.
set -euo pipefail
ROOT=${0:A:h:h}
dotnet build "$ROOT/src/AGS.Editor.Avalonia" -r osx-arm64 --self-contained true -v q
exec "$ROOT/src/AGS.Editor.Avalonia/bin/Debug/net10.0/osx-arm64/AGSEditor" "$@"
