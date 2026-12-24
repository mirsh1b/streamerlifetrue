"""Reject real exception headers even when Unity logged PASS before teardown."""
import re
import sys
from pathlib import Path

_EXCEPTION = re.compile(r"^\s*(?:(?:[A-Za-z_]\w*)\.)*[A-Za-z_][A-Za-z0-9_]*Exception\s*:", re.MULTILINE)
_FAIL_MARKER = re.compile(r"^\s*(STL_[A-Z0-9_]+_(?:FAIL|SKIP))\b", re.MULTILINE)

def failure(text):
    marker = _FAIL_MARKER.search(text)
    if marker:
        return marker.group(1)
    exc = _EXCEPTION.search(text)
    if exc:
        return exc.group().strip().rstrip(":")
    return None

def main(args):
    if len(args) != 1:
        return 2
    src = Path(args[0])
    if not src.is_file() or src.stat().st_size == 0 or src.stat().st_size > 64*1024*1024:
        print("Missing, empty, or oversized Player log.")
        return 2
    name = failure(src.read_text(encoding="utf-8-sig", errors="replace"))
    if name:
        print("Native Player rejected: " + name + ". Inspect retained Player.log; no PASS is certified.")
        return 1
    return 0

if __name__ == "__main__":
    raise SystemExit(main(sys.argv[1:]))
