#!/usr/bin/env python3
"""Release only the explicitly approved, exact Windows-qualified 1.2.1 pair.
Never build, activate Unity, rewrite a tag, replace assets or move the public signal.
Publishes draft-first; existing exact release is safe to reverify. Main-only dispatch.
"""
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import subprocess
import tempfile
import urllib.request

from verify_release_pair import verify, REPO

TAG = "launcher-1.2.1"
OLD = "launcher-1.2.0"
GAME = "game-0.1.2"
GAME_HASH = "791fea5f500064d597a82d00b06296ca87ca9336d331ba82e805cb83ac0161cb"
INDEX_HASH = "9eeab413a62b7afa7993cf461bc29fd6a78affdec0978cc01e228455381846e8"
ZIP = "StreamerLifeTrue-Launcher-Windows-x64.zip"
MAN = "streamerlifetrue-launcher-win-x64.json"
PAIR = {ZIP, MAN}
NOTES = ("Streamer Life Launcher 1.2.1 — игра и данные лаунчера рядом с выбранной папкой. "
         "Официальная 0.1.2 переносится без повторного скачивания при совпадении всех файлов; старая установка сохраняется. "
         "Сохранения игры 0.1.2 пока остаются в прежнем каталоге Unity; не удаляйте его. "
         "Перенос карьеры потребует совместимого игрового обновления и вашего выбора. "
         "При переходе с 1.2.0 Windows может попросить обычное подтверждение. "
         "Не отключайте защиту; автоматическая передача без подтверждения не заявлена. "
         "Это только лаунчер, не новый релиз игры.")


def need(ok, text):
    if not ok:
        raise ValueError(text)


def cmd(*args):
    return subprocess.check_output(args)


def sha(path):
    with path.open("rb") as f:
        return hashlib.file_digest(f, "sha256").hexdigest()


def obj(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def api(route, method="GET", value=None, allow_missing=False):
    args = ["gh", "api", "--include", "--method", method, f"repos/{REPO}/{route}"]
    if value is not None:
        args += ["--input", "-"]
    p = subprocess.run(args, input=None if value is None else json.dumps(value).encode(),
                       stdout=subprocess.PIPE, stderr=subprocess.PIPE)
    # gh emits HTTP response (including 404 JSON) to stdout even when command fails.
    # Never interpret a nonempty body as proof of a successful lookup.
    raw = p.stdout.replace(b"\r\n", b"\n")
    head, sep, body = raw.partition(b"\n\n")
    status_line = head.split(b"\n", 1)[0]
    match = re.fullmatch(rb"HTTP/\S+ ([0-9]{3})(?: .*?)?", status_line)
    need(sep and match is not None, "No genuine HTTP status for " + route)
    code = int(match.group(1))
    payload = json.loads(body)
    if allow_missing and code == 404 and p.returncode != 0 and isinstance(payload, dict) and payload.get("message") == "Not Found":
        return None
    need(p.returncode == 0 and 200 <= code <= 299, "GitHub API failed: " + route + " HTTP " + str(code))
    return payload


def verify_qa(run_id, qa_sha, source, digest, work, expected_artifacts=None):
    r = api(f"actions/runs/{run_id}")
    need(r.get("id") == run_id and r.get("head_sha") == qa_sha and r.get("event") == "pull_request" and
         r.get("name") == "Qualify exact portable 1.2.1 on Windows (candidate only)" and
         r.get("path") == ".github/workflows/qualify-portable-121-candidate.yml" and r.get("conclusion") == "success" and
         r.get("head_repository", {}).get("full_name") == REPO and
         r.get("head_branch") == "qa/isolated-portable-121-candidate", "Wrong or unsuccessful isolated QA run")
    jobs = api(f"actions/runs/{run_id}/attempts/{r['run_attempt']}/jobs?per_page=100")
    expected = {
        "gui": {"Real packaged GUI and relocated game while the process proxy rejects GitHub",
                "Actual official archive managed rollback and Save migration regressions on Windows",
                "Preserve the exact binary pair that passed the native gate"},
        "sender": {"Obtain exact published launcher 1.2.0, never recompile it",
                   "Observe actual old-to-new sender, never confirm OS security or choose a folder"},
    }
    for name, steps in expected.items():
        found = [j for j in jobs["jobs"] if j["name"] == name and j["conclusion"] == "success"]
        need(len(found) == 1 and steps <= {s["name"] for s in found[0]["steps"] if s["conclusion"] == "success"},
             "Missing actual native evidence job: " + name)
    names = {"qualified-portable-121-pair": "pair", "portable-migration-acceptance": "migration",
             "portable-121-published-sender": "sender"}
    artifacts = api(f"actions/runs/{run_id}/artifacts?per_page=100")["artifacts"]
    for name, dest in names.items():
        found = [a for a in artifacts if a["name"] == name and not a["expired"]]
        need(len(found) == 1 and re.fullmatch(r"sha256:[a-f0-9]{64}", found[0].get("digest") or ""),
             "Exact immutable QA artifact absent: " + name)
        if expected_artifacts is not None:
            pinned = expected_artifacts[name]
            need(found[0]["id"] == pinned["id"] and found[0]["digest"] == pinned["digest"], "Artifact identity changed: " + name)
        subprocess.run(["gh", "run", "download", str(run_id), "--repo", REPO, "--name", name,
                        "--dir", str(work / dest)], check=True)
    pair = work / "pair"
    m = verify("launcher", pair, source)
    need(m["version"] == "1.2.1" and m["sha256"] == digest and
         (pair / MAN).read_bytes() == (work / "migration" / "qualified-candidate-manifest.json").read_bytes(),
         "Migration and packaged binary do not bind the same archive")
    migration = (work / "migration" / "native-portable-gui.txt").read_text(encoding="utf-8-sig")
    need(migration.startswith("PASS: actual packaged 1.2.1 UI; 0.1.2 / " + GAME_HASH) and
         "189 file digests matched" in migration and "origin retained" in migration and
         "Play enabled after moving chosen root" in migration, "Wrong actual game migration receipt")
    import zipfile
    with zipfile.ZipFile(pair / ZIP) as z:
        exe_hash = hashlib.sha256(z.read("StreamerLifeTrue.Launcher.exe")).hexdigest()
    for phase in ("migrated", "relocated"):
        note = (work / "migration" / f"launcher-{phase}-window.txt").read_text(encoding="utf-8-sig")
        frames = list((work / "migration").glob(f"launcher-{phase}-*.png"))
        need(len(frames) == 1 and "EXE SHA256 " + exe_hash in note and "image SHA256 " + sha(frames[0]) in note,
             "Missing exact native window proof")
    sender = obj(work / "sender" / "native-sender.json")
    need(sender.get("previous") == "1.2.0" and sender.get("candidate") == "1.2.1" and
         sender.get("source") == source and sender.get("sha256") == digest and
         sender.get("oldPreserved") is True and sender.get("internetZoneVerified") is True and
         sender.get("automaticHandoffVerified") is False and sender.get("folderConfirmed") is False and
         sender.get("mode") in ("manual-confirmation-required", "handoff-awaiting-portable-folder"), "Wrong actual old sender receipt")
    if sender["mode"] == "manual-confirmation-required":
        need(sender.get("observedWarning") == "Open File - Security Warning" and sender.get("state") == "old-active-ticket",
             "No actual ordinary Windows consent boundary")
    else:
        need(sender.get("state") in ("old-active-ticket", "candidate-active-old-rollback"), "No authenticated folder-choice boundary")
    return pair, m, sender


def find_release():
    # Authenticated complete release list includes drafts; detect duplicates rather than creating a second release.
    all_pages = json.loads(cmd("gh", "api", "--paginate", "--slurp", f"repos/{REPO}/releases?per_page=100"))
    matches = [r for page in all_pages for r in page if r["tag_name"] == TAG]
    need(len(matches) <= 1, "Ambiguous releases for requested immutable tag")
    return matches[0] if matches else None


def tag(source):
    path = "git/ref/tags/" + TAG
    ref = api(path, allow_missing=True)
    if ref is None:
        api("git/refs", "POST", dict(ref="refs/tags/" + TAG, sha=source))
        ref = api(path)
    need(ref.get("ref") == "refs/tags/" + TAG and ref.get("object", {}).get("type") == "commit" and
         ref["object"]["sha"] == source, "Immutable tag exists with another identity; do not rewrite")


def assets(r, pair):
    need(r.get("tag_name") == TAG and r.get("prerelease") is False, "Wrong release type")
    present = {}
    for a in r["assets"]:
        n = a["name"]
        need(n in PAIR and n not in present and a.get("state") == "uploaded" and
             a.get("digest") == "sha256:" + sha(pair / n) and a.get("size") == (pair / n).stat().st_size,
             "Existing asset differs; never replace/clobber it")
        present[n] = a
    return present


def exact_download(r, pair, public=False):
    have = assets(r, pair)
    need(set(have) == PAIR, "Complete qualified pair not present")
    for name, a in have.items():
        if public:
            req = urllib.request.Request(f"https://github.com/{REPO}/releases/download/{TAG}/{name}",
                                         headers={"User-Agent": "StreamerLife-release-verifier"})
            with urllib.request.urlopen(req, timeout=60) as f:
                data = f.read((pair / name).stat().st_size + 1)
        else:
            # Authenticated exact draft asset; neither its tag name nor the pointer is public yet.
            data = cmd("gh", "api", "-H", "Accept: application/octet-stream",
                       f"repos/{REPO}/releases/assets/{a['id']}")
        need(data == (pair / name).read_bytes(), "Remote qualified bytes do not match: " + name)


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--qa-run", type=int)
    p.add_argument("--qa-sha")
    p.add_argument("--source")
    p.add_argument("--sha256")
    p.add_argument("--request", type=Path, help="Deliberate trusted-main immutable release receipt")
    p.add_argument("--publish", action="store_true", help="Explicitly authorized draft creation/promotion")
    v = p.parse_args()
    expected_artifacts = None
    if v.request is not None:
        need(all(x is None for x in (v.qa_run, v.qa_sha, v.source, v.sha256)) and not v.publish,
             "Do not mix receipt and ad hoc inputs")
        need(v.request == Path(".github/release-requests/launcher-1.2.1.json"), "Wrong release request path")
        r = obj(v.request)
        need(set(r) == {"schemaVersion", "repo", "tag", "gameTag", "previousTag", "qualifyingRun",
                        "qaSha", "candidateSource", "archiveSha256", "artifacts", "action"} and
             r["schemaVersion"] == 1 and r["repo"] == REPO and r["tag"] == TAG and r["gameTag"] == GAME and
             r["previousTag"] == OLD and r["action"] == "publish", "Wrong deliberate release receipt")
        v.qa_run, v.qa_sha, v.source, v.sha256 = r["qualifyingRun"], r["qaSha"], r["candidateSource"], r["archiveSha256"]
        v.publish = True
        expected_artifacts = r["artifacts"]
        need(set(expected_artifacts) == {"qualified-portable-121-pair", "portable-migration-acceptance", "portable-121-published-sender"} and
             all(set(a) == {"id", "digest"} and type(a["id"]) is int and a["id"] > 0 and
                 re.fullmatch(r"sha256:[a-f0-9]{64}", a["digest"]) for a in expected_artifacts.values()), "Wrong immutable artifact receipt")
    need(all(x is not None for x in (v.qa_run, v.qa_sha, v.source, v.sha256)), "Complete approved qualification coordinates required")
    need(os.environ.get("GITHUB_ACTIONS") == "true" and os.environ.get("GITHUB_REPOSITORY") == REPO and
         os.environ.get("GITHUB_REF") == "refs/heads/main" and v.qa_run > 0 and
         all(re.fullmatch(r"[a-f0-9]{40}", x) for x in (v.qa_sha, v.source)) and re.fullmatch(r"[a-f0-9]{64}", v.sha256),
         "Main-only trusted release invocation required")
    subprocess.run(["git", "merge-base", "--is-ancestor", v.source, "HEAD"], check=True)
    signal = obj(Path("Launcher/release-signal.json"))
    need(signal["gameTag"] == GAME and signal["launcherTag"] == OLD, "Signal changed; requalify current migration target")
    index = cmd("git", "show", v.source + ":Launcher/Migration/game-0.1.2-files.json")
    need(hashlib.sha256(index).hexdigest() == INDEX_HASH, "Candidate lacks exact current game migration index")
    with tempfile.TemporaryDirectory() as d:
        pair, m, sender = verify_qa(v.qa_run, v.qa_sha, v.source, v.sha256, Path(d), expected_artifacts)
        if not v.publish:
            print("Qualified exact native release pair; no tag or release mutation.")
            return
        tag(v.source)
        r = find_release()
        if r is None:
            r = api("releases", "POST", dict(tag_name=TAG, name="Streamer Life Launcher 1.2.1",
                                            body=NOTES, draft=True, prerelease=False, make_latest="false"))
        rid = r["id"]
        if r.get("draft") is True:
            present = assets(r, pair)
            for name in sorted(PAIR - set(present)):
                subprocess.run(["gh", "release", "upload", TAG, str(pair / name), "--repo", REPO], check=True)
                r = api(f"releases/{rid}")
                need(r.get("draft") is True, "Release was unexpectedly promoted during upload; stop")
                assets(r, pair)
            exact_download(r, pair)
            tag(v.source)
            r = api(f"releases/{rid}", "PATCH", dict(draft=False, make_latest="false"))
        need(r.get("draft") is False and r.get("prerelease") is False, "Ordinary release not confirmed")
        exact_download(r, pair, public=True)
        print(json.dumps(dict(tag=TAG, source=v.source, archiveSha256=m["sha256"], mode=sender["mode"],
                              actualPublicPairVerified=True, signalUnchanged=True), sort_keys=True))


if __name__ == "__main__":
    main()
