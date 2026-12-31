"""Fetch and verify only the reviewed Git blobs, without the upstream model collection."""
import hashlib
from pathlib import Path
import shutil
import sys
import urllib.request

manifest = Path(__file__).with_name("native-sources.txt").read_text().splitlines()
revision = manifest[0]
root = Path(sys.argv[1])
cache = Path(sys.argv[2]) if len(sys.argv) > 2 else None
for line in manifest[1:]:
    expected, name = line.split()
    path = root / name
    path.parent.mkdir(parents=True, exist_ok=True)
    if cache:
        shutil.copyfile(cache / name, path)
    else:
        url = f"https://raw.githubusercontent.com/dkaraush/tinyasr/{revision}/{name}"
        with urllib.request.urlopen(url, timeout=30) as response:
            path.write_bytes(response.read())
    data = path.read_bytes()
    blob = f"blob {len(data)}\0".encode() + data
    if hashlib.sha1(blob).hexdigest() != expected:
        raise SystemExit(f"Unexpected source content in {name}.")
