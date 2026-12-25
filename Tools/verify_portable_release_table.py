#!/usr/bin/env python3
"""Build or verify an offline-import file index from an independently pinned shipping ZIP.

Run only on the exact ordinary release pair (ZIP and JSON) and its existing tag commit.
If a delta index was published, supply its asset and separately obtained digest to
reuse those exact bytes. Does not contact GitHub, modify the game/launcher, stage a
release, or confer portable-save support. Writes only a newly named output file.
"""
from __future__ import annotations

import argparse
import hashlib
import json
from pathlib import Path
import re
import zipfile

from verify_release_pair import NAMES, REPO, verify

SHA = re.compile(r"[a-f0-9]{64}", re.ASCII)
VERSION = re.compile(r"(?:0|[1-9][0-9]{0,4})(?:\.(?:0|[1-9][0-9]{0,4})){2}", re.ASCII)


def need(ok, message):
    if not ok:
        raise ValueError(message)


def unique(pairs):
    result = {}
    for key, value in pairs:
        need(key not in result, "Duplicate JSON member")
        result[key] = value
    return result


def table(pair, version, commit, archive_hash, published=None, table_hash=None):
    need(VERSION.fullmatch(version) and SHA.fullmatch(archive_hash), "Use immutable release coordinates")
    need((published is None) == (table_hash is None), "Published index and digest must be supplied together")
    m = verify("game", pair, commit)  # rejects development, wrong PE, unsafe paths, personal saves and invalid byte counts
    need(m["version"] == version and m["sha256"] == archive_hash, "Release coordinates do not match the verified ZIP")
    records = []
    with zipfile.ZipFile(pair / NAMES["game"][0]) as z:
        file_names = [e.filename for e in z.infolist() if not e.is_dir()]
        keys = {n.casefold() for n in file_names}
        need(".installed.json" not in keys, "Owned install marker cannot come from a package")
        need({"StreamerLifeTrue.exe", "UnityPlayer.dll", "StreamerLifeTrue_Data/globalgamemanagers"} <= set(file_names),
             "Exact reinstall file names missing")
        for name in keys:
            parts = name.split("/")
            need(not any("/".join(parts[:i]) in keys for i in range(1, len(parts))),
                 "A file shadows another file's parent directory")
        for entry in sorted(z.infolist(), key=lambda e: e.filename.encode("utf-16be")):
            if entry.is_dir():
                continue
            with z.open(entry) as stream:
                digest = hashlib.file_digest(stream, "sha256").hexdigest()
            records.append(dict(path=entry.filename, sha256=digest, sizeBytes=entry.file_size))
    expected = dict(archiveSha256=archive_hash, commit=commit, files=records, repo=REPO, schemaVersion=1, version=version)
    if published is None:
        # Match Wire.Write(GameFiles) for the ordinary ASCII Unity package paths.
        # JSON escapes for a future non-ASCII path do not change its Unicode spelling.
        data = json.dumps(expected, ensure_ascii=True, separators=(",", ":")).replace("/", "\\/").encode("ascii")
    else:
        need(SHA.fullmatch(table_hash) and published.is_file() and not published.is_symlink() and
             0 < published.stat().st_size <= 16 * 1024 * 1024, "Invalid published index")
        data = published.read_bytes()
        need(hashlib.sha256(data).hexdigest() == table_hash, "Published index digest mismatch")
        got = json.loads(data.decode("utf-8"), object_pairs_hook=unique)
        # bool compares equal to 1 in Python. Compare canonical JSON strings so strict
        # JSON numbers, booleans and strings cannot be interchanged.
        need(json.dumps(got, sort_keys=True) == json.dumps(expected, sort_keys=True), "Published index differs from independently hashed ZIP")
    need(0 < len(data) <= 16 * 1024 * 1024, "Index exceeds bounds")
    return data, dict(version=version, commit=commit, archiveBytes=m["sizeBytes"], archiveSha256=archive_hash,
                      fileCount=len(records), indexBytes=len(data), indexSha256=hashlib.sha256(data).hexdigest())


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--pair", required=True, type=Path)
    parser.add_argument("--version", required=True)
    parser.add_argument("--commit", required=True)
    parser.add_argument("--archive-sha256", required=True)
    parser.add_argument("--published-index", type=Path)
    parser.add_argument("--index-sha256")
    parser.add_argument("--new-output", required=True, type=Path)
    a = parser.parse_args()
    data, receipt = table(a.pair, a.version, a.commit, a.archive_sha256, a.published_index, a.index_sha256)
    with a.new_output.open("xb") as dest:  # never replace an old contract or an input
        dest.write(data)
    print(json.dumps(receipt, sort_keys=True))


if __name__ == "__main__":
    main()
