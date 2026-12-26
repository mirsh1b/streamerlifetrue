#!/usr/bin/env python3
"""Authenticate one exact trusted-main reviewed 0.1.3 RC2/RC3/RC4/RC5 or 0.1.4 RC1 Development artifact and qualify two independent
native storage probes. Never build Unity, run code from a PR, publish or manipulate real profiles.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import os
from pathlib import Path, PurePosixPath
import re
import shutil
import subprocess
import tempfile
import zipfile

from verify_release_pair import verify

REPO = "mirsh1b/streamerlifetrue"
WORKFLOW = ".github/workflows/portable-game-evidence.yml"
UNITY_WORKFLOW = ".github/workflows/unity-windows.yml"
VERSION = "0.1.3-rc.2" # Legacy synthetic fixture default, not an implicit runtime selection
# Finite reviewed candidate-to-ordinary-release mapping. Optional and
# launcher evidence cannot reinterpret a .3 candidate as .4 (or vice versa),
# even when the exact probe/writer bytes happen to be unchanged.
REVIEWED_ORDINARY_VERSIONS = {
    "0.1.3-rc.2":"0.1.3", "0.1.3-rc.3":"0.1.3",
    "0.1.3-rc.4":"0.1.3", "0.1.3-rc.5":"0.1.3",
    "0.1.4-rc.1":"0.1.4"
}
SUPPORTED_VERSIONS = frozenset(REVIEWED_ORDINARY_VERSIONS)
REQUEST_PATH = ".github/release-requests/portable-game-evidence.json"
BUILD_REQUEST = ".github/release-requests/windows-player.json"
ARTIFACT = "Streamer-Life-True-Windows-x64-candidate"
ZIP = "StreamerLifeTrue-Windows-x64.zip"
MAN = "streamerlifetrue-win-x64.json"
RUN = "NativeStorageRun.json"
OLD_TAG = "game-0.1.2"
OLD_SOURCE = "8cf311a6fb1285890b7c2878e0400a05059bf88d"
HEX40 = re.compile(r"[a-f0-9]{40}", re.ASCII)
HEX64 = re.compile(r"[a-f0-9]{64}", re.ASCII)
BOUND_DIGEST = re.compile(r"sha256:[a-f0-9]{64}", re.ASCII)
PROBE_PINS = {
    "Tools/Invoke-PortableCareerSmoke.ps1": "af14235d9a8268228800c338785e43896193fa6a",
    "Tools/Invoke-BrandStorageSmoke.ps1": "da407a401da6bc1276b9f976721e5a288036c6e2",
    "Tools/prepare_native_brand_fixture.py": "c0a06209d2c64b320c69158d704086a0db483ad4",
    "Tools/LegacySaveProof/BrandV5Writer.cs": "65faf025fa141562591adb40fba7017538578a4e",
    "Assets/StreamerLife/Integration/PortableCareerProbe.cs": "27886c61e0939ac3dfd046d1c605883c39b5ee9b",
    "Assets/StreamerLife/Integration/BrandStorageProbe.cs": "e269590413db23c0795209a0a1c4f0b40383893e",
    "Assets/StreamerLife/Persistence/PortableCareerPaths.cs": "3ab074f1737ae4978adfcd1785d0b60d0b96abe6",
    "Assets/StreamerLife/Persistence/StandaloneCareerPaths.cs": "7390f9165404c235d1c35cb380de7911f5fe54d8"
}
RC3_PROBE_PINS = {
    "Tools/Invoke-PortableCareerSmoke.ps1": "88f7ab70614560eb8c456bf55f2e76a1e3ea1581",
    "Tools/Invoke-BrandStorageSmoke.ps1": "da258266b09d92d4f2ef30f87c1600d664fd9c3d",
    "Tools/prepare_native_brand_fixture.py": "c0a06209d2c64b320c69158d704086a0db483ad4",
    "Tools/LegacySaveProof/BrandV5Writer.cs": "65faf025fa141562591adb40fba7017538578a4e",
    "Assets/StreamerLife/Integration/PortableCareerProbe.cs": "95760f60008c16e5bbe2f66965c1bc295cbc3b2b",
    "Assets/StreamerLife/Integration/BrandStorageProbe.cs": "09854cb37774c4284d187fdddfcee7bb7ea925bb",
    "Assets/StreamerLife/Persistence/PortableCareerPaths.cs": "3ab074f1737ae4978adfcd1785d0b60d0b96abe6",
    "Assets/StreamerLife/Persistence/StandaloneCareerPaths.cs": "7390f9165404c235d1c35cb380de7911f5fe54d8",
    "Assets/StreamerLife/Integration/Editor/PlayerBuild.cs": "d88faaf331961a11420aa80bf7e24732774fca08",
    "Assets/StreamerLife/Integration/WindowsGameIdentityContract.cs": "be6128559d89ff270c2a435f5f86cda99498c4d8",
    "Assets/StreamerLife/Integration/WindowsNativeIdentity.cs": "3c6d790a4b929d8ed129f248fc55edf65f16f8be"
}
# RC4 retains the checked Windows identity/runtime probes. Only the two
# fixture input/compiler files changed after actual RC3 exposed the zero seeds.
RC4_PROBE_PINS = {
    **RC3_PROBE_PINS,
    "Tools/Invoke-BrandStorageSmoke.ps1": "be758bdea3099022ca4b6a3478930794dd13e501",
    "Tools/prepare_native_brand_fixture.py": "9397cfb13240f6bb5571b5e94006ab53ffc4ed9a"
}
# RC5 deliberately reuses the exact reviewed RC4 runtime/probe/writer
# blobs, not a wildcard for later candidates. Its own manifest, source and
# actual native log version must still be RC5.
RC5_PROBE_PINS = {**RC4_PROBE_PINS}
# The deliberately small .4 RC1 preserves the exact reviewed .3
# storage runtime, fixture writer and probes. Verify every blob again at
# actual source freeze/prepare. A changed blob must be reviewed, not waived.
V14_RC1_PROBE_PINS = {**RC5_PROBE_PINS}
PHASES = {"brand": ("legacy", "current"), "adjacent": ("write", "read")}


def need(ok, why):
    if not ok:
        raise ValueError(why)


def sha(path):
    need(path.is_file() and not path.is_symlink(), "Expected a regular evidence file")
    with path.open("rb") as f:
        return hashlib.file_digest(f, "sha256").hexdigest()


def read_json(path, limit=65536):
    need(path.is_file() and not path.is_symlink() and 0 < path.stat().st_size <= limit, "Invalid small metadata file")
    result = json.loads(path.read_text(encoding="utf-8-sig"))
    need(type(result) is dict, "Expected JSON object")
    return result


def write_json(path, value):
    with path.open("x", encoding="utf-8", newline="\n") as f:
        json.dump(value, f, indent=2, sort_keys=True)
        f.write("\n")


def command(*args, cwd=None):
    return subprocess.check_output(args, cwd=cwd, timeout=180).decode("utf-8").strip()


def github(path):
    return json.loads(command("gh", "api", "repos/" + REPO + "/" + path))


def positive_int(value):
    return type(value) is int and 0 < value < 10**20


def current_run():
    need(os.environ.get("GITHUB_ACTIONS") == "true" and os.environ.get("GITHUB_REPOSITORY") == REPO and
         os.environ.get("GITHUB_REF") == "refs/heads/main", "Trusted main-only Actions workflow required")
    r, a = os.environ.get("GITHUB_RUN_ID", ""), os.environ.get("GITHUB_RUN_ATTEMPT", "")
    need(re.fullmatch(r"[0-9]{1,20}", r) and re.fullmatch(r"[0-9]{1,20}", a)
         and positive_int(int(r)) and positive_int(int(a)), "Missing exact native validation workflow run identity")
    return int(r), int(a)


def build_source(run, expected_id):
    need(positive_int(expected_id) and run.get("id") == expected_id and run.get("status") == "completed" and
         run.get("conclusion") == "success" and run.get("path") == UNITY_WORKFLOW and
         run.get("head_branch") == "main" and run.get("head_repository", {}).get("full_name") == REPO and
         run.get("event") in ("push", "workflow_dispatch") and positive_int(run.get("run_attempt")), "Not successful trusted-main licensed Unity build")
    source = run.get("head_sha")
    need(isinstance(source, str) and HEX40.fullmatch(source), "Invalid source SHA")
    return source


def eligible_request(record):
    # Unrelated successful Unity runs are expected. They are not storage tests.
    return type(record) is dict and set(record) == {"version","kind"} and record["kind"]=="development" and isinstance(record["version"],str) and record["version"] in SUPPORTED_VERSIONS


def guarded_request(data):
    need(type(data) is dict and set(data)=={"schemaVersion","action","buildRunId","expectedSource","expectedArchiveSha256","expectedVersion"} and
         type(data["schemaVersion"]) is int and data["schemaVersion"]==1 and data["action"]=="verify-only" and
         positive_int(data["buildRunId"]) and isinstance(data["expectedSource"],str) and HEX40.fullmatch(data["expectedSource"]) and
         isinstance(data["expectedArchiveSha256"],str) and HEX64.fullmatch(data["expectedArchiveSha256"]) and
         isinstance(data["expectedVersion"],str) and data["expectedVersion"] in SUPPORTED_VERSIONS,
         "Trusted read-only request must bind a deliberate reviewed 0.1.3 RC2–RC5 or 0.1.4 RC1 actual Development run/source/archive/version")
    return data


def actions_zip_command(artifact_id):
    # GitHub's Actions ZIP endpoint is a JSON REST API request that returns a redirect.
    # The returned archive bytes are verified independently; do not use this for release assets.
    need(positive_int(artifact_id),"Invalid exact Actions artifact ID")
    return ["gh","api","-H","Accept: application/vnd.github+json",f"repos/{REPO}/actions/artifacts/{artifact_id}/zip"]


def check_build_steps(jobs):
    expected = {"Build Windows Mono x64 with official Unity 6000.7.1f1 image",
                "Validate and package candidate build (not a release)",
                "Verify the exact candidate ZIP against the shipping contract",
                "Store candidate for manual Windows playtest"}
    found = [j for j in jobs if j.get("conclusion") == "success" and
             expected <= {s.get("name") for s in j.get("steps", []) if s.get("conclusion") == "success"}]
    need(len(found) == 1, "Actual licensed build, package and verified artifact steps were not all observed")


def ordinary_game_version(development_version):
    need(isinstance(development_version,str) and development_version in REVIEWED_ORDINARY_VERSIONS,
         "Unknown exact reviewed Development-to-ordinary target version")
    return REVIEWED_ORDINARY_VERSIONS[development_version]


def probe_pins(version):
    need(version in SUPPORTED_VERSIONS,"Unknown exact Development probe contract")
    return {VERSION:PROBE_PINS, "0.1.3-rc.3":RC3_PROBE_PINS, "0.1.3-rc.4":RC4_PROBE_PINS, "0.1.3-rc.5":RC5_PROBE_PINS, "0.1.4-rc.1":V14_RC1_PROBE_PINS}[version]


def verify_probe_source(repo_path, source, version=VERSION):
    expected=probe_pins(version)
    actual = {p: command("git", "rev-parse", source + ":" + p, cwd=repo_path) for p in expected}
    need(actual == expected, "Approved current native storage probe sources changed; review and pin the new actual source first")
    return actual


def require_exact_git(repo_path, source, source_tree, version=VERSION):
    need(command("git", "rev-parse", "HEAD", cwd=repo_path) == source and
         command("git", "rev-parse", "HEAD^{tree}", cwd=repo_path) == source_tree and
         not command("git", "status", "--porcelain", "--untracked-files=no", cwd=repo_path),
         "Native scripts were not checked out cleanly from the actual Player's source")
    verify_probe_source(repo_path, source, version)


def select_artifact(artifacts, run_id):
    found = [a for a in artifacts if a.get("name") == ARTIFACT and a.get("expired") is False]
    need(len(found) == 1, "Expected exactly one retained successful build candidate artifact")
    a = found[0]
    need(positive_int(a.get("id")) and type(a.get("size_in_bytes")) is int and 0 < a["size_in_bytes"] <= 2*1024**3 and
         isinstance(a.get("digest"),str) and BOUND_DIGEST.fullmatch(a["digest"]) and
         a.get("workflow_run",{}).get("id") == run_id, "Candidate artifact identity/digest does not bind the actual run")
    return a


def materialize_outer(outer, artifact, pair):
    need(outer.stat().st_size == artifact["size_in_bytes"] and "sha256:" + sha(outer) == artifact["digest"], "Authentic outer GitHub artifact bytes differ")
    need(not pair.exists(), "Use a new exact verified candidate pair directory")
    pair.mkdir()
    with zipfile.ZipFile(outer) as z:
        entries=z.infolist()
        need(len(entries)==2 and {e.filename for e in entries}=={ZIP,MAN}, "Unexpected build artifact members")
        for item in entries:
            limit=2*1024**3-1 if item.filename==ZIP else 16384
            need(not item.is_dir() and 0 < item.file_size <= limit and not item.flag_bits & 1
                 and ((item.external_attr>>16)&0o170000)!=0o120000 and not item.external_attr & 0x400,
                 "Invalid build artifact member")
            with z.open(item) as src,(pair/item.filename).open("xb") as dst:
                shutil.copyfileobj(src,dst,1024*1024)


def verify_development_pair(pair,source,expected_version):
    m=verify("game",pair,source,allow_development=True)
    need(isinstance(expected_version,str) and expected_version in SUPPORTED_VERSIONS and m["version"] == expected_version and m.get("buildKind") == "development", "Only the exact deliberate reviewed 0.1.3 RC2–RC5 or 0.1.4 RC1 Development artifact may enter native tests")
    with zipfile.ZipFile(pair/ZIP) as z:
        for entry in z.infolist():
            name=PurePosixPath(entry.filename).name.casefold()
            need(name not in {"streamer-portable-save-v1.txt","career.json","career.json.bak","career.lock","settings.json","settings.json.bak","presenter.studioactor","arthas.zip"}
                 and not name.endswith(".studioactor") and not entry.external_attr & 0x400,
                 "Unqualified shipping marker, profile/private performer or linked asset in fixture artifact")
    return m


def prepare(run_id,pair,receipt,expected_source=None,expected_archive=None,expected_version=None):
    native_id,native_attempt=current_run()
    run=github(f"actions/runs/{run_id}")
    source=build_source(run,run_id)
    event=os.environ.get("GITHUB_EVENT_NAME")
    manual=event in ("workflow_dispatch","push")
    if event=="push":
        request=guarded_request(read_json(Path(REQUEST_PATH)))
        need((run_id,expected_source,expected_archive,expected_version)==(request["buildRunId"],request["expectedSource"],
             request["expectedArchiveSha256"],request["expectedVersion"]),"Trusted-main request coordinates changed")
    if manual:
        need(expected_source and expected_archive and HEX40.fullmatch(expected_source) and HEX64.fullmatch(expected_archive)
             and source==expected_source and expected_version in SUPPORTED_VERSIONS,
             "Deliberate native qualification must name the exact already built source, archive and Development version")
    else:
        need(event=="workflow_run" and not expected_source and not expected_archive and not expected_version,
             "Only trusted completion or deliberately pinned read-only native qualification may prepare evidence")
    subprocess.run(["git","merge-base","--is-ancestor",source,"HEAD"],check=True)
    request=json.loads(command("git","show",source+":"+BUILD_REQUEST))
    if not eligible_request(request):
        need(not manual,"Explicit request names an unrelated/non-Development candidate")
        print("Unrelated version/build request; no storage probe was run.")
        with Path(os.environ["GITHUB_OUTPUT"]).open("a",encoding="utf-8") as f:f.write("eligible=false\n")
        return
    version=request["version"]
    need(not manual or version==expected_version,"Explicit expected version differs from actual committed build request")
    pins=verify_probe_source(Path.cwd(),source,version)
    tree=command("git","rev-parse",source+"^{tree}")
    need(HEX40.fullmatch(tree), "Invalid actual source tree")
    j=github(f"actions/runs/{run_id}/attempts/{run['run_attempt']}/jobs?per_page=100")
    check_build_steps(j["jobs"])
    artifacts=github(f"actions/runs/{run_id}/artifacts?per_page=100")["artifacts"]
    a=select_artifact(artifacts,run_id)
    with tempfile.TemporaryDirectory(prefix="stl-storage-pair-") as temp:
        outer=Path(temp)/"artifact.zip"
        with outer.open("xb") as f:
            subprocess.run(actions_zip_command(a["id"]),
                           stdout=f,check=True,timeout=300)
        materialize_outer(outer,a,pair)
    m=verify_development_pair(pair,source,version)
    need(not expected_archive or m["sha256"]==expected_archive,"Manual qualification supplied a different actual archive")
    metadata=dict(schemaVersion=1,repo=REPO,workflowPath=WORKFLOW,workflowRunId=native_id,workflowRunAttempt=native_attempt,
                  buildRunId=run_id,buildRunAttempt=run["run_attempt"],sourceCommit=source,sourceTreeSha=tree,
                  archiveSha256=m["sha256"],archiveSizeBytes=m["sizeBytes"],version=version,buildKind="development",
                  candidateArtifactId=a["id"],candidateArtifactSha256=a["digest"],probeBlobShas=pins,shippingMarkerPresent=False)
    write_json(receipt,metadata)
    with Path(os.environ["GITHUB_OUTPUT"]).open("a",encoding="utf-8") as f:
        f.write(f"eligible=true\nsource={source}\nversion={version}\n")
    print("Eligible exact authenticated Development artifact; no Player was executed in preparation.")


def validate_run(r):
    native_id,native_attempt=current_run()
    expected={"schemaVersion","repo","workflowPath","workflowRunId","workflowRunAttempt","buildRunId","buildRunAttempt",
              "sourceCommit","sourceTreeSha","archiveSha256","archiveSizeBytes","version","buildKind","candidateArtifactId",
              "candidateArtifactSha256","probeBlobShas","shippingMarkerPresent"}
    need(set(r)==expected and r["schemaVersion"]==1 and r["repo"]==REPO and r["workflowPath"]==WORKFLOW and
         r["workflowRunId"]==native_id and r["workflowRunAttempt"]==native_attempt and isinstance(r["version"],str) and r["version"] in SUPPORTED_VERSIONS and
         r["buildKind"]=="development" and r["shippingMarkerPresent"] is False and r["probeBlobShas"]==probe_pins(r["version"]) and
         all(positive_int(r[k]) for k in ("buildRunId","buildRunAttempt","candidateArtifactId","archiveSizeBytes")) and
         HEX40.fullmatch(r["sourceCommit"]) and HEX40.fullmatch(r["sourceTreeSha"]) and HEX64.fullmatch(r["archiveSha256"])
         and BOUND_DIGEST.fullmatch(r["candidateArtifactSha256"]), "Wrong or stale authenticated input snapshot")
    return r


def extract(pair,receipt,source_dir,out):
    r=validate_run(read_json(receipt))
    need(os.environ.get("GITHUB_JOB") in PHASES, "A non-native job may not extract or execute the candidate")
    require_exact_git(source_dir,r["sourceCommit"],r["sourceTreeSha"],r["version"])
    committed=json.loads(command("git","show",r["sourceCommit"]+":"+BUILD_REQUEST,cwd=source_dir))
    need(eligible_request(committed) and committed["version"]==r["version"],"Actual checkout build request version changed")
    m=verify_development_pair(pair,r["sourceCommit"],r["version"])
    need(m["sha256"]==r["archiveSha256"] and m["sizeBytes"]==r["archiveSizeBytes"], "Test input ZIP no longer matches the shared authenticated snapshot")
    need(not out.exists() and not out.is_symlink(), "Expected fresh native Player directory")
    out.mkdir()
    with zipfile.ZipFile(pair/ZIP) as z:
        z.extractall(out)
    print("Verified exact same immutable Player/archive and reviewed probe checkout for this independent native job.")


def text_file(path, limit=32*1024*1024):
    need(path.is_file() and not path.is_symlink() and 0 < path.stat().st_size <= limit,"Missing or invalid native text evidence")
    return path.read_text(encoding="utf-8-sig")


def complete(kind,receipt,evidence):
    r=validate_run(read_json(receipt))
    need(kind in PHASES and os.environ.get("GITHUB_JOB")==kind and os.environ.get("RUNNER_OS")=="Windows" and
         os.environ.get("VERIFIED_BUILD_SHA")==r["sourceCommit"] and os.environ.get("VERIFIED_VERSION")==r["version"],"Wrong actual independent native job/source/version")
    prefix="brand" if kind=="brand" else "portable"
    marker_prefix="STL_BRAND_STORAGE_PASS " if kind=="brand" else "STL_PORTABLE_CAREER_PASS "
    summary_name=prefix+"-native-result.txt"
    expected={summary_name}
    phases=[]
    for phase in PHASES[kind]:
        report=prefix+"-"+phase+".txt";log=prefix+"-"+phase+"-Player.log"
        expected|={report,log}
        marker=marker_prefix+phase
        content=text_file(evidence/report,4096)
        player=text_file(evidence/log)
        need(content.startswith(marker) and re.search(r"(?m)^"+re.escape(marker)+r"\s*$",player) is not None and
             "STL_BRAND_STORAGE_FAIL" not in player and "STL_PORTABLE_CAREER_FAIL" not in player,
             "Missing exact success report and independent actual Player log marker for "+phase)
        if r["version"]!=VERSION:
            # RC3+ uses the exact same source-proven phase semantics as the
            # release/optional consumer: brand has two identical Win32
            # identity observations bracketing bootstrap, adjacent only one.
            # Keep historical RC2 behavior for diagnostic records only.
            from qualified_portable_game import validate_phase_log
            validate_phase_log(player,kind,r["version"],marker)
        if kind=="brand":
            need("actual company/product Streamer Life; version "+r["version"] in content, "Actual renamed Player identity/version not in receipt")
        else:
            need("exact adjacent career, encoder, home, backup and mixer values" in content and
                 "Ordinary career absent; legacy settings unchanged." in content,"Actual portable path/ordinary isolation not in receipt")
        phases.append(dict(name=phase,marker=marker,reportFile=report,reportSha256=sha(evidence/report),
                           logFile=log,logSha256=sha(evidence/log)))
    need({f.name for f in evidence.iterdir()}==expected,"Refuse unrelated fixture contents in native evidence upload")
    summary=text_file(evidence/summary_name,8192).splitlines()
    final_brand="PASS: exact actual renamed Company/Product, candidate version and stable Application.identifier; legacy and current career slots never mixed; verified 0.1.2 source-written v5 career upgraded in place with retained wallet and backup; recognized old settings retained. SHA "+r["sourceCommit"]+". No GPU benchmark or automatic NVIDIA recognition."
    if r["version"]!=VERSION:
        final_brand=final_brand.replace("stable Application.identifier","stable configured identifier/actual native Win32 layout")
    final_portable="PASS: two separate actual Unity Development Player processes used one adjacent Save; SHA "+r["sourceCommit"]+". No shipping marker or GPU benchmark."
    if kind=="brand":
        wanted=["legacy actual Windows Player PASS","current actual Windows Player PASS",final_brand]
        old=dict(tag=OLD_TAG,sourceCommit=OLD_SOURCE,schemaVersion=5)
    else:
        wanted=["write native process: PASS","read native process: PASS",final_portable]
        old=None
    need(summary==wanted,"Both distinct native processes and the final source-bound summary were not confirmed")
    r.update(validationJob=kind,historicalFixture=old,passed=True,summaryFile=summary_name,
             summarySha256=sha(evidence/summary_name),phases=phases)
    write_json(evidence/"NativeStorageReceipt.json",r)
    print("PASS: both actual native Player phases verified; exact source/archive-bound "+kind+" receipt written.")


def main():
    p=argparse.ArgumentParser(description=__doc__)
    sub=p.add_subparsers(dest="mode",required=True)
    a=sub.add_parser("prepare");a.add_argument("run_id",type=int);a.add_argument("pair",type=Path);a.add_argument("receipt",type=Path);a.add_argument("--expected-source");a.add_argument("--expected-archive");a.add_argument("--expected-version")
    a=sub.add_parser("extract");a.add_argument("pair",type=Path);a.add_argument("receipt",type=Path);a.add_argument("source_dir",type=Path);a.add_argument("out",type=Path)
    a=sub.add_parser("complete");a.add_argument("kind",choices=PHASES);a.add_argument("receipt",type=Path);a.add_argument("evidence",type=Path)
    a=p.parse_args()
    if a.mode=="prepare":prepare(a.run_id,a.pair,a.receipt,a.expected_source,a.expected_archive,a.expected_version)
    elif a.mode=="extract":extract(a.pair,a.receipt,a.source_dir,a.out)
    else:complete(a.kind,a.receipt,a.evidence)


if __name__=="__main__":
    main()
