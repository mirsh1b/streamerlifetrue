#!/usr/bin/env python3
"""Prepare a verified earlier -> later game delta read-only, then promote one complete draft.
No licensed Unity invocation in either phase. The write phase requires exact plan digest.
"""
from __future__ import annotations
import argparse
import base64
from datetime import datetime, timezone
from email.utils import parsedate_to_datetime
import hashlib
import json
import math
import os
from pathlib import Path
import re
import subprocess
import tempfile
import time
import urllib.error
import urllib.parse
import urllib.request
import zipfile

import publish_game_delta as delta
from verify_release_pair import verify

REPO = delta.REPO
BASE_TAG, TARGET_TAG = "game-0.1.1", "game-0.1.2"
BASE_COMMIT = "f3db2c20cc42ac15b8c990efaa67cc01deee68c7"
BASE_SHA = "8a2cb5714baa647fbf923b4a0d73e253891f738ac9439f0afff7925d656a570d"
BASE_SIZE = 88368764
PACKER = "d208c708f7b8931a626ce12ae1ecd513f1aba666"
ZIP, MAN, INDEX, PATCH, META = delta.ZIP, delta.MAN, delta.INDEX, delta.PATCH, delta.META
MANDATORY = (ZIP, MAN)
OPTIONAL = (PATCH, INDEX, META)
VALIDATION = "windows-warp-smoke-confirmed"
PLAN = "plan.json"
HEX40 = re.compile(r"[a-f0-9]{40}", re.ASCII)
HEX64 = re.compile(r"[a-f0-9]{64}", re.ASCII)
HASH = re.compile(r"sha256:[a-f0-9]{64}", re.ASCII)


def need(ok, reason):
    if not ok:
        raise ValueError(reason)


SEMVER = re.compile(r"(?:0|[1-9][0-9]{0,4})(?:\.(?:0|[1-9][0-9]{0,4})){2}", re.ASCII)


def configure_scope(data):
    """Use an explicit, pinned base and later ordinary target, from the same approved receipt.
    Historical tests and 0.1.2 recovery may omit scope; new releases must supply it.
    """
    global BASE_TAG, TARGET_TAG, BASE_COMMIT, BASE_SHA, BASE_SIZE
    need(type(data) is dict and set(data) == {"schemaVersion","repo","baseVersion","targetVersion",
         "baseCommit","baseArchiveSha256","baseArchiveSize"}, "Unexpected release scope")
    need(data["schemaVersion"] == 1 and data["repo"] == REPO and
         all(isinstance(data[k], str) and SEMVER.fullmatch(data[k]) for k in ("baseVersion","targetVersion")) and
         tuple(map(int,data["baseVersion"].split("."))) < tuple(map(int,data["targetVersion"].split("."))) and
         HEX40.fullmatch(data["baseCommit"]) and HEX64.fullmatch(data["baseArchiveSha256"]) and
         type(data["baseArchiveSize"]) is int and 0 < data["baseArchiveSize"] <= 2*1024**3-1,
         "Expected an independently pinned forward ordinary release scope")
    BASE_TAG, TARGET_TAG = "game-" + data["baseVersion"], "game-" + data["targetVersion"]
    BASE_COMMIT, BASE_SHA, BASE_SIZE = data["baseCommit"],data["baseArchiveSha256"],data["baseArchiveSize"]


def scope_snapshot():
    return dict(schemaVersion=1,repo=REPO,baseVersion=BASE_TAG.removeprefix("game-"),
                targetVersion=TARGET_TAG.removeprefix("game-"),baseCommit=BASE_COMMIT,
                baseArchiveSha256=BASE_SHA,baseArchiveSize=BASE_SIZE)


def sha(path: Path) -> str:
    return delta.digest(path).removeprefix("sha256:")


def file_binding(path: Path):
    need(path.is_file() and not path.is_symlink(), "Expected regular qualified artifact")
    size = path.stat().st_size
    need(size > 0, "Empty artifact")
    return [size, "sha256:" + sha(path)]


def exact_files(root: Path, wanted):
    need(root.is_dir() and not root.is_symlink(), "Expected a regular artifact directory")
    need({p.name for p in root.iterdir()} == set(wanted), "Unexpected prepared artifact set")
    need(all(p.is_file() and not p.is_symlink() for p in root.iterdir()), "Nonregular prepared artifact")


def read_json(path, limit):
    need(path.is_file() and not path.is_symlink() and 0 < path.stat().st_size <= limit, "Invalid small metadata artifact")
    result = json.loads(path.read_text(encoding="utf-8"))
    need(type(result) is dict, "Expected JSON object")
    return result


def json_bytes(value):
    return (json.dumps(value, sort_keys=True, indent=2, ensure_ascii=False) + "\n").encode("utf-8")


def verify_pair(pair, source, digest):
    need(isinstance(source, str) and HEX40.fullmatch(source), "Invalid verified source SHA")
    need(isinstance(digest, str) and HEX64.fullmatch(digest), "Invalid verified archive SHA")
    info = verify("game", pair, source)
    need(info["version"] == TARGET_TAG.removeprefix("game-") and info.get("buildKind") == "release" and info["sha256"] == digest,
         "Only the exact verified ordinary shipping target pair is allowed")
    return info


def verify_base(binding):
    need(type(binding) is dict and binding.get("tag") == BASE_TAG and binding.get("commit") == BASE_COMMIT
         and type(binding.get("id")) is int and binding["id"] > 0, "Unexpected official base release")
    files = binding.get("assets")
    need(type(files) is dict and set(files) == set(MANDATORY), "Unexpected base artifact set")
    for f in MANDATORY:
        a = files[f]
        need(type(a) is list and len(a) == 3 and type(a[0]) is int and a[0] > 0
             and type(a[1]) is int and a[1] > 0 and isinstance(a[2], str) and HASH.fullmatch(a[2]),
             "Invalid base asset ID, size or digest")
    need(files[ZIP][1:] == [BASE_SIZE, "sha256:" + BASE_SHA], "Original pinned public base archive changed")
    return binding


def verify_index(path, pair, target):
    table = read_json(path, 8 * 1024 * 1024)
    need(table.get("schemaVersion") == 1 and table.get("repo") == REPO and table.get("version") == target["version"]
         and table.get("commit") == target["commit"] and table.get("archiveSha256") == target["sha256"],
         "Index must bind the exact target")
    files = table.get("files")
    need(type(files) is list and 0 < len(files) <= 35000, "Invalid target file table")
    expected = {}
    previous = None
    for v in files:
        name = v.get("path")
        size, digest = v.get("sizeBytes"), v.get("sha256")
        need(isinstance(name, str) and (previous is None or name > previous) and name not in expected
             and type(size) is int and size >= 0 and isinstance(digest, str) and HEX64.fullmatch(digest),
             "Invalid or unordered target entry")
        expected[name] = (size, digest)
        previous = name
    # Independent post-packer check: each table member is an exact file of the
    # verified shipping ZIP. No extraction and no unverified path is ever used.
    with zipfile.ZipFile(pair / ZIP) as archive:
        names = {x.filename for x in archive.infolist() if not x.is_dir()}
        need(names == set(expected), "Target file table differs from shipping ZIP")
        for name, (size, digest) in expected.items():
            need(archive.getinfo(name).file_size == size, "Target file length mismatch")
            with archive.open(name) as f:
                need(hashlib.file_digest(f, "sha256").hexdigest() == digest, "Target file SHA mismatch")
    return expected


def verify_optional(out, pair, target, kind, base=None):
    index = verify_index(out / INDEX, pair, target)
    if kind == "no-savings":
        return
    need(kind == "beneficial", "Unknown delta result")
    meta = read_json(out / META, 32768)
    required = {
        "schemaVersion": 1, "repo": REPO, "targetVersion": target["version"],
        "targetCommit": target["commit"], "targetArchiveSha256": target["sha256"],
        "targetFilesManifest": INDEX, "targetFilesManifestSha256": sha(out / INDEX),
        "baseVersion": BASE_TAG.removeprefix("game-"), "baseCommit": BASE_COMMIT, "baseArchiveSha256": BASE_SHA,
        "archive": PATCH, "sha256": sha(out / PATCH), "sizeBytes": (out / PATCH).stat().st_size,
    }
    need(all(meta.get(k) == v for k, v in required.items()), "Patch descriptor mismatches exact base/target/bytes")
    need(sum((out / n).stat().st_size for n in OPTIONAL) < target["sizeBytes"], "Patch does not save download bytes")
    with zipfile.ZipFile(out / PATCH) as changed:
        entries = changed.infolist()
        need(len(entries) <= len(index), "Oversized patch entry list")
        seen = set()
        for entry in entries:
            name = entry.filename
            need(not entry.is_dir() and name in index and name not in seen and entry.file_size == index[name][0],
                 "Patch member not in exact target index")
            need(not entry.flag_bits & 1 and (entry.external_attr >> 16 & 0o170000) != 0o120000,
                 "Linked or encrypted patch member")
            with changed.open(entry) as f:
                need(hashlib.file_digest(f, "sha256").hexdigest() == index[name][1], "Patch member digest mismatch")
            seen.add(name)
        # During read-only preparation the complete base ZIP is already independently
        # authenticated. Prove the changed/new set exactly, not just correct bytes in
        # whichever entries the packer happened to emit. Deletions live in the index.
        # The write phase binds this proof via the immutable plan hash.
        if base is not None:
            with zipfile.ZipFile(base / ZIP) as original:
                old = {}
                for entry in original.infolist():
                    if entry.is_dir():
                        continue
                    need(entry.filename not in old, "Duplicate base ZIP member")
                    # Only target-path entries can affect changed/new membership.
                    if entry.filename in index and entry.file_size == index[entry.filename][0]:
                        with original.open(entry) as f:
                            old[entry.filename] = (entry.file_size, hashlib.file_digest(f, "sha256").hexdigest())
                expected_changes = {name for name, binding in index.items() if old.get(name) != binding}
            need(seen == expected_changes, "Patch omitted or unnecessarily duplicated changed/new file")


def run_packer(project, base, pair, out):
    project = project.resolve(strict=True)
    root = project.parents[2]
    need(project.relative_to(root).as_posix() == "Launcher/Packaging/PackageGameDelta.csproj",
         "Unexpected retained packer project")
    actual = subprocess.check_output(["git", "-C", str(root), "rev-parse", "HEAD"], text=True).strip()
    need(actual == PACKER, "Use the immutable released 1.2.0 delta packer checkout")
    subprocess.run(["git", "-C", str(root), "diff", "--quiet", "HEAD", "--", "Launcher/Packaging", "Launcher/Source"], check=True)
    subprocess.run(["dotnet", "run", "--project", str(project), "-c", "Release", "--",
                    str(base / ZIP), str(base / MAN), str(pair / ZIP), str(pair / MAN), str(out)], check=True)


def prepare(pair, out, source, digest, project, gateway=None, packer=None):
    pair, out = Path(pair).absolute(), Path(out).absolute()
    need(not out.exists() and not out.is_symlink(), "Plan directory must be new")
    target = verify_pair(pair, source, digest)
    gateway = gateway or GhReleaseGateway()
    packer = packer or run_packer
    with tempfile.TemporaryDirectory(prefix="stl-atomic-plan-") as tmp:
        base = Path(tmp) / "base"
        bound = verify_base(gateway.obtain_base(base))
        # Existing obtain() authenticates downloaded official source and IDs. Verify again
        # here even if a caller supplies an alternative read-only transport.
        base_info = verify("game", base, BASE_COMMIT)
        need(base_info["version"] == BASE_TAG.removeprefix("game-") and base_info["sha256"] == BASE_SHA, "Wrong base archive")
        need(all(file_binding(base / n) == bound["assets"][n][1:] for n in MANDATORY), "Downloaded base differs from binding")
        packer(Path(project), base, pair, out)
        names = {p.name for p in out.iterdir()}
        if names == {INDEX}:
            kind = "no-savings"  # only positive packer exit plus exact INDEX witness
        else:
            need(names == set(OPTIONAL), "Packer did not produce a complete patch or positive no-saving result")
            kind = "beneficial"
        exact_files(out, names)
        verify_optional(out, pair, target, kind, base)
        need(verify_base(gateway.base_snapshot()) == bound, "Official base changed while preparing")
        files = {n: file_binding(pair / n) for n in MANDATORY}
        if kind == "beneficial":
            files.update({n: file_binding(out / n) for n in OPTIONAL})
        plan = dict(schemaVersion=1, repo=REPO, validation=VALIDATION, packerCommit=PACKER,
                    source=source, targetTag=TARGET_TAG, targetSha=digest, base=bound, scope=scope_snapshot(),
                    deltaKind=kind, assets=files, indexWitness=file_binding(out / INDEX))
        with (out / PLAN).open("xb") as f:
            f.write(json_bytes(plan))
            f.flush()
            os.fsync(f.fileno())
    result = sha(out / PLAN)
    print("Prepared " + kind + " plan SHA256 " + result + "; no release mutation")
    return result


def load_plan(pair, out, source, digest, plan_hash):
    need(isinstance(plan_hash, str) and HEX64.fullmatch(plan_hash), "Missing immutable read-only plan SHA")
    need(out.is_dir() and not out.is_symlink() and (out / PLAN).is_file() and not (out / PLAN).is_symlink(),
         "Expected regular immutable plan")
    need(sha(out / PLAN) == plan_hash, "Atomic plan changed after read-only verification")
    target = verify_pair(pair, source, digest)
    plan = read_json(out / PLAN, 65536)
    need(plan.get("schemaVersion") == 1 and plan.get("repo") == REPO and plan.get("validation") == VALIDATION
         and plan.get("packerCommit") == PACKER and plan.get("source") == source and plan.get("targetTag") == TARGET_TAG
         and plan.get("targetSha") == digest and plan.get("scope")==scope_snapshot(), "Atomic plan does not match exact verified build")
    verify_base(plan.get("base"))
    kind = plan.get("deltaKind")
    need(kind in ("beneficial", "no-savings"), "Not a positive prepared result")
    names = set(OPTIONAL) if kind == "beneficial" else {INDEX}
    exact_files(out, names | {PLAN})
    expected = {n: file_binding(pair / n) for n in MANDATORY}
    if kind == "beneficial":
        expected.update({n: file_binding(out / n) for n in OPTIONAL})
    need(plan.get("assets") == expected and plan.get("indexWitness") == file_binding(out / INDEX),
         "Prepared asset set changed")
    verify_optional(out, pair, target, kind)
    return plan


class ApiFailure(RuntimeError):
    def __init__(self, status):
        self.status = status
        super().__init__("GitHub request did not complete safely (status " + str(status or "unavailable") + ")")


def parse_gh_response(result, allow_missing=False):
    # --include emits real HTTP status/headers on stdout, even for a 404 with a JSON
    # error body. Never treat nonempty stdout, a jq result, or stderr as an existing ref.
    raw = result.stdout.replace(b"\r\n", b"\n")
    header, separator, body = raw.partition(b"\n\n")
    first = header.split(b"\n", 1)[0]
    match = re.fullmatch(rb"HTTP/\d+(?:\.\d+)?\s+(\d{3})(?:\s+.*)?", first)
    status = int(match.group(1)) if match and separator else 0
    if status == 404 and allow_missing:
        return None
    if result.returncode != 0 or not 200 <= status < 300:
        raise ApiFailure(status)
    return json.loads(body) if body.strip() else {}


class SafePublicRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        u = urllib.parse.urlsplit(newurl)
        allowed = (u.hostname in ("release-assets.githubusercontent.com", "objects.githubusercontent.com")
                   and u.path.startswith("/github-production-release-asset"))
        if not (u.scheme == "https" and allowed and u.port in (None, 443)
                and not u.username and not u.password and not u.fragment):
            raise ApiFailure(code)
        return super().redirect_request(req, fp, code, msg, headers, newurl)


class NoUploadRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        raise ApiFailure(code)


# The anonymous verification is an independent witness of what an ordinary
# launcher can see. Throttling is neither absence nor evidence of a private draft.
ANONYMOUS_RATE_BUDGET = 13 * 60
ANONYMOUS_MAX_ATTEMPTS = 5
PUBLIC_VISIBILITY_DELAYS = (2, 4, 8, 16, 30)


def _safe_datetime(epoch):
    try:
        return datetime.fromtimestamp(epoch, timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    except (ValueError, OverflowError, OSError):
        return "outside supported UTC range"


def _header_seconds(value):
    if isinstance(value, str) and re.fullmatch(r"[0-9]{1,12}", value.strip(), re.ASCII):
        return int(value.strip())
    return None


def _retry_after(value, now):
    seconds = _header_seconds(value)
    if seconds is not None:
        return seconds
    if not isinstance(value, str) or len(value) > 128:
        return None
    try:
        date = parsedate_to_datetime(value)
        return max(0, math.ceil(date.timestamp() - now)) if date is not None and date.tzinfo is not None else None
    except (ValueError, TypeError, OverflowError, OSError):
        return None


def anonymous_throttle_delay(error, now, attempt):
    """Return a safe minimum delay, or None for anything but observed throttling."""
    if error.code not in (403, 429):
        return None
    headers = error.headers or {}
    retry_after = _retry_after(headers.get("Retry-After"), now)
    reset = _header_seconds(headers.get("X-RateLimit-Reset"))
    primary = headers.get("X-RateLimit-Remaining") == "0" and reset is not None
    secondary = False
    if retry_after is None and not primary and error.code == 403:
        # GitHub's documented, explicit secondary-limit message in its JSON
        # error response is a rate signal. Never log arbitrary body text.
        try:
            body = error.read(16385)
            data = json.loads(body) if len(body) <= 16384 else None
            message = data.get("message") if type(data) is dict else None
            secondary = isinstance(message, str) and re.match(
                r"^(you have exceeded (?:a|the) secondary rate limit|secondary rate limit exceeded)(?:[\s.!:,]|$)",
                message.strip().casefold()) is not None
        except (OSError, ValueError, TypeError):
            pass
    if error.code != 429 and retry_after is None and not primary and not secondary:
        return None
    declared = [retry_after] if retry_after is not None else []
    if primary:
        # Wait through the stated reset; a small margin avoids rounding just
        # before that second. Respect both headers if GitHub returns both.
        declared.append(max(1, math.ceil(reset - now) + 1))
    return max(1, *declared) if declared else 60 * (2 ** attempt)


class GhReleaseGateway:
    """Exact repo-scoped API calls; fake gateways can exercise the transaction without writes."""
    def __init__(self, *, monotonic=time.monotonic, wall_clock=time.time, sleep=time.sleep):
        self.public = urllib.request.build_opener(SafePublicRedirect())
        self.auth_upload = urllib.request.build_opener(NoUploadRedirect())
        self._monotonic, self._wall_clock, self._sleep = monotonic, wall_clock, sleep
        self._anonymous_deadline = None

    def api(self, route, method="GET", body=None, allow_missing=False):
        args = ["gh", "api", "--include", "--method", method, "repos/" + REPO + "/" + route]
        if body is not None:
            args += ["--input", "-"]
        r = subprocess.run(args, input=json_bytes(body) if body is not None else None,
                           stdout=subprocess.PIPE, stderr=subprocess.PIPE, timeout=120)
        return parse_gh_response(r, allow_missing)

    def base_snapshot(self):
        return delta.snapshot(BASE_TAG)[0]

    def obtain_base(self, path):
        return delta.obtain(BASE_TAG, path)

    def tag_commit(self, tag):
        info = self.api("git/ref/tags/" + tag, allow_missing=True)
        if info is None:
            return None
        o = info["object"]
        if o["type"] == "tag":
            need(HEX40.fullmatch(o["sha"]), "Unexpected annotated tag")
            o = self.api("git/tags/" + o["sha"])["object"]
        need(o["type"] == "commit" and HEX40.fullmatch(o["sha"]), "Invalid tag commit")
        return o["sha"]

    def ensure_tag(self, source):
        found = self.tag_commit(TARGET_TAG)
        if found is None:
            self.api("git/refs", "POST", {"ref": "refs/tags/" + TARGET_TAG, "sha": source})
        need(self.tag_commit(TARGET_TAG) == source, "Existing or new target tag is not the exact source")

    def _listed(self, getter):
        values = []
        for page in range(1, 21):
            batch = getter("releases?per_page=100&page=" + str(page))
            need(type(batch) is list, "Expected GitHub releases list")
            values.extend(batch)
            if len(batch) < 100:
                return values
        raise ValueError("Release listing too large to prove uniqueness")

    def find_release(self, tag):
        matches = [r for r in self._listed(self.api) if r.get("tag_name") == tag]
        need(len(matches) <= 1, "Multiple releases with same target tag")
        return matches[0] if matches else None

    def create_draft(self, source, marker):
        return self.api("releases", "POST", {"tag_name": TARGET_TAG, "target_commitish": source,
             "name": "Streamer Life " + TARGET_TAG.removeprefix("game-"), "body": "Тестовая сборка Windows x64. Реальная проверка Windows WARP на программном рендере; это не замер FPS или требований к железу. Подробности проверенного изменения — в репозитории.\n\n" + marker,
             "draft": True, "prerelease": False})

    def release_by_id(self, ident):
        need(type(ident) is int and ident > 0, "Invalid release ID")
        return self.api("releases/" + str(ident))

    def upload(self, ident, path):
        need(type(ident) is int and ident > 0 and path.name in MANDATORY + OPTIONAL, "Unexpected upload target")
        # GitHub's official upload endpoint is keyed by release ID, not by tag.
        # Scoped token stays in memory and cannot be forwarded to a redirect.
        token = os.environ.get("GH_TOKEN")
        need(bool(token), "Scoped release-write token required")
        url = "https://uploads.github.com/repos/" + REPO + "/releases/" + str(ident) + "/assets?name=" + urllib.parse.quote(path.name)
        try:
            with path.open("rb") as stream:
                req = urllib.request.Request(url, data=stream, method="POST", headers={
                    "Authorization": "Bearer " + token, "Content-Type": "application/octet-stream",
                    "Content-Length": str(path.stat().st_size), "Accept": "application/vnd.github+json",
                    "User-Agent": "StreamerLife-release-validation"})
                with self.auth_upload.open(req, timeout=300) as response:
                    data = response.read(1024 * 1024 + 1)
                    need(response.status == 201 and len(data) <= 1024 * 1024, "Unexpected asset upload response")
                    return json.loads(data)
        except urllib.error.HTTPError as e:
            raise ApiFailure(e.code) from None
        except urllib.error.URLError:
            raise ApiFailure(0) from None

    def promote(self, ident):
        return self.api("releases/" + str(ident), "PATCH", {"draft": False, "prerelease": False})

    def _anonymous_json(self, route, allow_missing=False):
        # This opener sends no GH token. Never substitute an authenticated
        # response to prove anonymous discovery or anonymous draft invisibility.
        req = urllib.request.Request("https://api.github.com/repos/" + REPO + "/" + route,
                                     headers={"User-Agent": "StreamerLife-release-validation", "Accept": "application/vnd.github+json"})
        for attempt in range(ANONYMOUS_MAX_ATTEMPTS):
            timeout = 60
            if attempt:
                remaining = self._anonymous_deadline - self._monotonic()
                if remaining <= 0:
                    raise ApiFailure(last_status)
                timeout = min(timeout, remaining)
            try:
                with self.public.open(req, timeout=timeout) as response:
                    body = response.read(8 * 1024 * 1024 + 1)
                    need(len(body) <= 8 * 1024 * 1024 and response.status == 200, "Unexpected anonymous API response")
                    payload = json.loads(body)
                    need(type(payload) in (dict, list), "Invalid anonymous API JSON object/list")
                    return payload
            except urllib.error.HTTPError as e:
                try:
                    if e.code == 404 and allow_missing:
                        return None
                    last_status = e.code
                    now = self._wall_clock()
                    delay = anonymous_throttle_delay(e, now, attempt)
                finally:
                    e.close()
                if delay is None:
                    raise ApiFailure(last_status) from None
                if self._anonymous_deadline is None:
                    self._anonymous_deadline = self._monotonic() + ANONYMOUS_RATE_BUDGET
                remaining = self._anonymous_deadline - self._monotonic()
                # All rate waits for this release share one deadline. Do not
                # sleep until the end just to retry in violation of a reset.
                if attempt + 1 >= ANONYMOUS_MAX_ATTEMPTS or delay >= remaining:
                    print("Anonymous GitHub throttled; retry due UTC " + _safe_datetime(now + delay) +
                          " exceeds retry budget/attempt limit. No anonymous proof.")
                    raise ApiFailure(last_status) from None
                print("Anonymous GitHub throttled (HTTP " + str(last_status) + "); retry in " +
                      str(delay) + " s, UTC " + _safe_datetime(now + delay) + ".")
                self._sleep(delay)
            except urllib.error.URLError:
                raise ApiFailure(0) from None
        raise ApiFailure(last_status)

    def anonymous_tag(self, tag):
        payload = self._anonymous_json("releases/tags/" + tag, allow_missing=True)
        need(payload is None or type(payload) is dict, "Invalid anonymous tag response")
        return payload

    def anonymous_list(self):
        return self._listed(self._anonymous_json)

    def public_asset_hash(self, tag, name, expected):
        need(tag == TARGET_TAG and name in MANDATORY + OPTIONAL, "Unexpected public download")
        url = "https://github.com/" + REPO + "/releases/download/" + tag + "/" + urllib.parse.quote(name)
        req = urllib.request.Request(url, headers={"User-Agent":"StreamerLife-release-validation"})
        count, digest = 0, hashlib.sha256()
        try:
            with self.public.open(req, timeout=120) as response:
                need(response.status == 200, "Public asset response not successful")
                while data := response.read(1024 * 1024):
                    count += len(data)
                    need(count <= expected[0], "Public asset exceeds exact verified size")
                    digest.update(data)
        except urllib.error.HTTPError as e:
            raise ApiFailure(e.code) from None
        except urllib.error.URLError:
            raise ApiFailure(0) from None
        return [count, "sha256:" + digest.hexdigest()]

    def read_signal(self):
        return self.api("contents/Launcher/release-signal.json?ref=main")

    def cas_signal(self, sha_before, document):
        body = {"message": "Signal verified complete " + TARGET_TAG, "content": base64.b64encode(json_bytes(document)).decode("ascii"),
                "sha": sha_before, "branch": "main"}
        try:
            self.api("contents/Launcher/release-signal.json", "PUT", body)
            return True
        except ApiFailure as e:
            if e.status in (409, 422):
                return False
            raise


def asset_map(release, files):
    actual = {}
    ids = set()
    for a in release.get("assets", []):
        n = a.get("name")
        ident = a.get("id")
        need(n in files and n not in actual and type(ident) is int and ident > 0 and ident not in ids,
             "Unknown, duplicate or unverified remote asset")
        need(a.get("state") == "uploaded" and type(a.get("size")) is int and
             [a.get("size"), a.get("digest")] == files[n], "Remote asset differs; never clobber it")
        actual[n] = ident
        ids.add(ident)
    return actual


def release_identity(release, source, marker, expect_draft, ident=None):
    need(type(release) is dict and release.get("tag_name") == TARGET_TAG and release.get("draft") is expect_draft
         and release.get("prerelease") is False and type(release.get("id")) is int and release["id"] > 0,
         "Unexpected release identity/state")
    need(ident is None or release["id"] == ident, "Release ID changed")
    # The tag's commit is separately verified. Draft creation also binds the
    # exact source and immutable plan marker. Never adopt another author's draft.
    if expect_draft:
        need(release.get("target_commitish") == source and marker in (release.get("body") or "").splitlines(),
             "Existing draft belongs to another source or plan")
    return release["id"]


def signal_document(old):
    need(old.get("type") == "file" and old.get("encoding") == "base64" and HEX40.fullmatch(old.get("sha") or ""),
         "Invalid signal version")
    document = json.loads(base64.b64decode("".join(old["content"].split()), validate=True))
    need(type(document) is dict and document.get("schemaVersion") == 1 and document.get("repo") == REPO
         and re.fullmatch(r"launcher-\d+\.\d+\.\d+", document.get("launcherTag") or ""),
         "Invalid current release signal")
    return document


def require_current_signal(gateway):
    document = signal_document(gateway.read_signal())
    need(document.get("gameTag") in (BASE_TAG, TARGET_TAG),
         "Game signal already moved to another version; refusing any publication mutation")


def checked_anonymous_listing(gateway):
    listing = gateway.anonymous_list()
    need(type(listing) is list and all(type(r) is dict and type(r.get("id")) is int and r["id"] > 0
         and isinstance(r.get("tag_name"), str) and bool(r["tag_name"]) for r in listing),
         "Invalid anonymous ordinary listing")
    return listing


def require_anonymous_invisible(gateway, ident=None):
    need(gateway.anonymous_tag(TARGET_TAG) is None, "Anonymous tag lookup exposed the draft")
    need(not any(r.get("tag_name") == TARGET_TAG or r.get("id") == ident for r in checked_anonymous_listing(gateway)),
         "Anonymous ordinary list exposed the draft")


def require_public_discovery(gateway, source, marker, ident, ids, files, sleep=None):
    """Wait briefly for propagation only after authenticated ordinary release proof."""
    sleep = time.sleep if sleep is None else sleep
    tag_verified = list_verified = False
    for attempt in range(len(PUBLIC_VISIBILITY_DELAYS) + 1):
        if not tag_verified:
            published = gateway.anonymous_tag(TARGET_TAG)
            if published is not None:  # Only an actual 404 can mean "not visible yet".
                release_identity(published, source, marker, False, ident)
                need(asset_map(published, files) == ids, "Public release metadata conflicts")
                tag_verified = True
        if not list_verified:
            listing = checked_anonymous_listing(gateway)
            # A matching tag OR ID is positive evidence. Any mismatch of the
            # other identity, public state or asset IDs must fail immediately.
            matches = [r for r in listing if r.get("tag_name") == TARGET_TAG or r.get("id") == ident]
            need(len(matches) <= 1, "Public ordinary listing duplicated release")
            if matches:
                release_identity(matches[0], source, marker, False, ident)
                need(asset_map(matches[0], files) == ids, "Public list asset IDs mismatch")
                list_verified = True
        if tag_verified and list_verified:
            return
        if attempt < len(PUBLIC_VISIBILITY_DELAYS):
            delay = PUBLIC_VISIBILITY_DELAYS[attempt]
            print("Ordinary release not yet visible in anonymous " +
                  ("tag and list" if not tag_verified and not list_verified else "tag" if not tag_verified else "list") +
                  "; retry in " + str(delay) + " s.")
            sleep(delay)
    raise ValueError("Public ordinary release discovery not ready; no signal advance")


def advance_signal(gateway):
    for _ in range(3):
        old = gateway.read_signal()
        document = signal_document(old)
        proposed = document.get("gameTag")
        if proposed == TARGET_TAG:
            return
        need(proposed == BASE_TAG, "Game signal changed; never overwrite another game release")
        document["gameTag"] = TARGET_TAG
        if gateway.cas_signal(old["sha"], document):
            readback = signal_document(gateway.read_signal())
            need(readback.get("gameTag") == TARGET_TAG, "Published game signal did not read back")
            return
    raise ValueError("Signal CAS conflict; complete release is public but poll hint needs a safe retry")


def publish(pair, out, source, digest, plan_hash, gateway=None, *, visibility_sleep=None):
    pair, out = Path(pair).absolute(), Path(out).absolute()
    plan = load_plan(pair, out, source, digest, plan_hash)
    files = plan["assets"]
    gateway = gateway or GhReleaseGateway()
    need(verify_base(gateway.base_snapshot()) == plan["base"], "Official base changed after preparation")
    require_current_signal(gateway)
    marker = "STL_ATOMIC_PLAN_V1 " + source + " " + digest + " " + plan_hash
    before = gateway.find_release(TARGET_TAG)
    if before is not None and not before.get("draft"):
        # An already public, exact and COMPLETE release may be resumed only by
        # re-verifying its public bytes. Never fill missing assets on a public release.
        need(gateway.tag_commit(TARGET_TAG) == source, "Existing public tag source conflict")
        ident = release_identity(before, source, marker, False)
        ids = asset_map(before, files)
        need(set(ids) == set(files), "Existing public release is incomplete; refusing public uploads")
    else:
        existing_tag = gateway.tag_commit(TARGET_TAG)
        need(existing_tag is None or existing_tag == source, "Target tag belongs to another source")
        if before is not None:
            release_identity(before, source, marker, True)
            asset_map(before, files)
        require_current_signal(gateway)
        gateway.ensure_tag(source)
        draft = before if before is not None else gateway.create_draft(source, marker)
        ident = release_identity(draft, source, marker, True)
        ids = asset_map(draft, files)
        # Prove the ordinary REST fallback cannot see a draft even before the
        # first upload (including an interrupted, partially staged draft).
        require_anonymous_invisible(gateway, ident)
        for name in MANDATORY + OPTIONAL:
            if name not in files:
                continue
            live = gateway.release_by_id(ident)
            release_identity(live, source, marker, True, ident)
            need(gateway.tag_commit(TARGET_TAG) == source, "Draft tag source changed")
            present = asset_map(live, files)
            need(all(present.get(n) == a for n, a in ids.items()), "A staged asset ID changed")
            ids = present
            if name not in ids:
                path = (pair if name in MANDATORY else out) / name
                need(file_binding(path) == files[name], "Local upload bytes changed")
                a = gateway.upload(ident, path)
                need(a.get("name") == name, "Upload returned another asset")
                added = asset_map({"assets":[a]}, files)[name]
                ids[name] = added
        complete = gateway.release_by_id(ident)
        release_identity(complete, source, marker, True, ident)
        need(asset_map(complete, files) == ids and set(ids) == set(files), "Draft not complete and exact")
        need(gateway.tag_commit(TARGET_TAG) == source and verify_base(gateway.base_snapshot()) == plan["base"],
             "Tag or official base changed before promotion")
        require_anonymous_invisible(gateway, ident)
        # A genuine rate-limit wait can outlive the earlier authenticated
        # observation. Re-read the same immutable binding before any promotion.
        complete = gateway.release_by_id(ident)
        release_identity(complete, source, marker, True, ident)
        need(asset_map(complete, files) == ids and gateway.tag_commit(TARGET_TAG) == source and
             verify_base(gateway.base_snapshot()) == plan["base"], "Draft or its base changed during anonymous proof")
        require_current_signal(gateway)
        promoted = gateway.promote(ident)
        release_identity(promoted, source, marker, False, ident)
        need(asset_map(promoted, files) == ids, "Promotion changed exact asset IDs/bytes")
    # Never advance the raw hint until anonymous public discovery and actual downloads
    # prove the now-ordinary release contains the exact full pair and all beneficial delta.
    require_public_discovery(gateway, source, marker, ident, ids, files, visibility_sleep)
    for name, expected in files.items():
        need(gateway.public_asset_hash(TARGET_TAG, name, expected) == expected, "Public download bytes differ")
    live = gateway.release_by_id(ident)
    release_identity(live, source, marker, False, ident)
    need(asset_map(live, files) == ids and gateway.tag_commit(TARGET_TAG) == source, "Release changed after public verification")
    advance_signal(gateway)
    print("Complete ordinary " + TARGET_TAG + " verified in public downloads; mode " + plan["deltaKind"])


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("mode", choices=("prepare","publish"))
    p.add_argument("pair",type=Path)
    p.add_argument("plan",type=Path)
    p.add_argument("source")
    p.add_argument("digest")
    p.add_argument("--project",type=Path)
    p.add_argument("--scope",type=Path, help="Reviewed immutable base/target scope; required by future guarded shipping workflow")
    a=p.parse_args()
    if a.scope is not None:
        configure_scope(read_json(a.scope, 8192))
    need(os.environ.get("VALIDATION") == VALIDATION, "Actual shipping WARP confirmation is required")
    if a.mode == "prepare":
        need(a.project is not None, "Read-only preparation requires the pinned packer project")
        result=prepare(a.pair,a.plan,a.source,a.digest,a.project)
        if os.environ.get("GITHUB_OUTPUT"):
            with Path(os.environ["GITHUB_OUTPUT"]).open("a",encoding="utf-8") as f:
                f.write("planSha256="+result+"\n")
    else:
        need(a.project is None, "Never run a packer in publication")
        need(os.environ.get("GITHUB_ACTIONS")=="true" and os.environ.get("GITHUB_REPOSITORY")==REPO
             and bool(os.environ.get("GH_TOKEN")), "Trusted scoped Actions publication only")
        publish(a.pair,a.plan,a.source,a.digest,os.environ.get("ATOMIC_PLAN_SHA256"))

if __name__ == "__main__":
    main()
