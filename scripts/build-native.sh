#!/usr/bin/env bash
set -euo pipefail

scripts=$(cd "$(dirname "$0")" && pwd)
root=$(dirname "$scripts")
read -r revision < "$scripts/native-sources.txt"
revision=${revision%$'\r'}
if [[ ${1:-} == --check ]]; then
    latest=$(curl -fsSL --max-time 30 https://api.github.com/repos/dkaraush/tinyasr/commits/main |
        python3 -c 'import json,sys; print(json.load(sys.stdin)["sha"])')
    echo "Approved $revision | upstream $latest"
    if [[ $latest != "$revision" ]]; then echo 'Upstream changes require audit before rebuilding.'; fi
    exit 0
fi
if [[ ${1:-$revision} != "$revision" ]]; then
    echo 'Unaudited revision. Review the ABI and update the source manifest first.' >&2
    exit 1
fi

case "$(uname -s):$(uname -m)" in
    Linux:x86_64) rid=linux-x64; name=libtinyasr.so ;;
    Darwin:arm64) rid=osx-arm64; name=libtinyasr.dylib ;;
    Darwin:x86_64) rid=osx-x64; name=libtinyasr.dylib ;;
    *) echo 'Unsupported native build host.' >&2; exit 1 ;;
esac
work=$(mktemp -d)
staged=
trap 'rm -rf "$work"; if [[ -n $staged ]]; then rm -f "$staged"; fi' EXIT
echo "Building $revision for $rid"
rustc --version
cargo --version
python3 "$scripts/fetch-native.py" "$work" "${@:2}"
CARGO_TARGET_DIR="$work/target" cargo rustc --offline --release --lib --features c-api \
    --crate-type cdylib --manifest-path "$work/Cargo.toml"
library="$work/target/release/$name"
file "$library"
if [[ $rid == linux-x64 ]]; then
    readelf -h "$library" | grep -q 'X86-64'
    readelf -d "$library" | grep NEEDED
    readelf --version-info "$library" | grep -oE 'GLIBC_[0-9.]+' | sort -Vu | tail -1
    nm -D --defined-only "$library" > "$work/exports"
else
    [[ $(lipo -archs "$library") == "$(uname -m)" ]]
    otool -L "$library"
    otool -l "$library" | grep -A 4 LC_BUILD_VERSION
    nm -gU "$library" > "$work/exports"
fi
python3 - "$work" <<'PY'
from pathlib import Path
import re, sys
root = Path(sys.argv[1])
header = re.sub(r"/\*.*?\*/", "", (root / "include/tinyasr.h").read_text(), flags=re.S)
expected = set(re.findall(r"\b(tinyasr_\w+)\(", header))
actual = set(re.findall(r"\b_?(tinyasr_\w+)$", (root / "exports").read_text(), flags=re.M))
if len(expected) != 26 or actual != expected:
    raise SystemExit(f"Unexpected ASR exports: {actual ^ expected}")
print("Verified 26 ASR exports")
PY
python3 "$root/tests/native/smoke.py" --dll "$library"
destination="$root/runtimes/$rid/native"
mkdir -p "$destination"
cp "$work/LICENSE" "$destination/TinyASR-LICENSE.txt"
staged=$(mktemp "$destination/.tinyasr.XXXXXXXX")
cp "$library" "$staged"
cmp "$library" "$staged"
mv -f "$staged" "$destination/$name"
staged=
shasum -a 256 "$destination/$name"
