#!/bin/sh
# AGS4MAC_SCREENSHOTS=1 scripts/test-all.sh also updates the screenshots in docs/screenshots.
# Builds once (no MSBuild node reuse: reused idle nodes can deadlock) and runs every test project.
# The tests are built self-contained, with the .NET 10 runtime the app ships with, so a newer SDK
# (e.g. .NET 11 from Homebrew) works without an installed .NET 10 runtime.
# Exit status: 0 only if every project builds and all its tests pass.
export MSBUILDDISABLENODEREUSE=1
export DOTNET_CLI_USE_MSBUILD_SERVER=0
cd "$(dirname "$0")/.." || exit 1
log=$(mktemp -t ags4mac-tests) || exit 1
trap 'rm -f "$log"' EXIT
for t in tests/*/; do
  if ! dotnet build "$t" -r osx-arm64 --self-contained true -v q -nodeReuse:false >"$log" 2>&1; then
    echo "Build failed: $t"
    grep -E "error" "$log" | sort -u || cat "$log"
    exit 1
  fi
done
status=0
for t in tests/*/; do
  name=$(basename "$t")
  (cd "$t" && "./bin/Debug/net10.0/osx-arm64/$name") >"$log" 2>&1
  result=$?
  # summary line, and for failures the message and the first stack lines
  grep -E -A6 "Total:|\[FAIL\]" "$log" | grep -vE "^\s*(\x1b\[[0-9;]*m)*\s*$|^--$"
  if [ $result -ne 0 ]; then
    status=1
    # no summary: the test program itself did not start or crashed
    grep -q "Total:" "$log" || { echo "$name stopped with exit code $result:"; tail -20 "$log"; }
  fi
done
exit $status
