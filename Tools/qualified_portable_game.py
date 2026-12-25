#!/usr/bin/env python3
"""Authorize the adjacent-save capability only from two real, pinned Development jobs.
Read-only native proof; never writes a marker, saves, registry, a release or Unity credentials.
"""
from __future__ import annotations
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import stat
import subprocess
import tempfile
import zipfile

import verify_qualified_game_tree as native
from verify_player_exceptions import failure
import windows_game_identity as win_identity

REPO = native.REPO
MARKER = "streamer-portable-save-v1.txt"
MARKER_BYTES = b"streamer-portable-save-v1\n"

def private_portable_name(name):
    name=name.casefold()
    return name.endswith(".studioactor") or name in {"arthas.zip","settings.json","settings.json.bak"}
WORKFLOW = ".github/workflows/portable-game-evidence.yml"
RECORD = ".github/release-requests/qualified-portable-"
HEX40 = re.compile(r"[a-f0-9]{40}", re.ASCII)
HEX64 = re.compile(r"[a-f0-9]{64}", re.ASCII)
ROOT = Path(__file__).resolve().parents[1]
HISTORICAL = {"tag": "game-0.1.2", "sourceCommit": "8cf311a6fb1285890b7c2878e0400a05059bf88d", "schemaVersion": 5}
CANDIDATE = "Streamer-Life-True-Windows-x64-candidate"
PROBE_PATHS = (
    "Tools/Invoke-PortableCareerSmoke.ps1", "Tools/Invoke-BrandStorageSmoke.ps1",
    "Tools/prepare_native_brand_fixture.py", "Tools/LegacySaveProof/BrandV5Writer.cs",
    "Assets/StreamerLife/Integration/PortableCareerProbe.cs", "Assets/StreamerLife/Integration/BrandStorageProbe.cs",
    "Assets/StreamerLife/Persistence/PortableCareerPaths.cs", "Assets/StreamerLife/Persistence/StandaloneCareerPaths.cs",
)
WIN32_PROBE_PATHS = (*PROBE_PATHS,
    "Assets/StreamerLife/Integration/WindowsGameIdentityContract.cs",
    "Assets/StreamerLife/Integration/WindowsNativeIdentity.cs",
    "Assets/StreamerLife/Integration/Editor/PlayerBuild.cs")
def probe_paths(development_version):
    return WIN32_PROBE_PATHS if win_identity.required(development_version) else PROBE_PATHS

STORAGE_LOCK = (WORKFLOW, "Tools/windows_game_identity.py", "Tools/native_storage_evidence.py", "Tools/qualified_portable_game.py", "Tools/verify_qualified_game_tree.py",
                "Tools/verify_game_promotion_request.py", "Tools/verify_release_pair.py",
                "Tools/verify_player_exceptions.py", *WIN32_PROBE_PATHS)
JOBS = {
    "brand": ("Run actual branded ordinary legacy and current Unity processes", "brand", "STL_BRAND_STORAGE_PASS", ("legacy", "current")),
    "adjacent": ("Run actual adjacent portable write and read Unity processes", "portable", "STL_PORTABLE_CAREER_PASS", ("write", "read")),
}
RECORD_KEYS = {"schemaVersion", "gameVersion", "developmentVersion", "devSource", "sourceTreeSha",
               "buildRunId", "buildRunAttempt", "workflowRunId", "workflowRunAttempt", "archiveSha256",
               "archiveSizeBytes", "candidateArtifactId", "candidateArtifactSha256", "evidence"}
RECEIPT_KEYS = {"schemaVersion", "repo", "workflowPath", "workflowRunId", "workflowRunAttempt", "validationJob",
                "buildRunId", "buildRunAttempt", "sourceCommit", "sourceTreeSha", "archiveSha256", "archiveSizeBytes",
                "version", "buildKind", "candidateArtifactId", "candidateArtifactSha256", "probeBlobShas",
                "shippingMarkerPresent", "historicalFixture", "passed", "summaryFile", "summarySha256", "phases"}


def need(condition, why):
    if not condition:
        raise ValueError(why)


def valid_id(value):
    return type(value) is int and 0 < value < 10**20


def hex_value(value, pattern=HEX64):
    return isinstance(value, str) and pattern.fullmatch(value) is not None


def artifact_digest(value):
    return isinstance(value, str) and value.startswith("sha256:") and hex_value(value[7:])


def target_version(version):
    return isinstance(version, str) and native.VERSION.fullmatch(version) is not None and tuple(map(int, version.split("."))) >= (0, 1, 3)


def validate_record(record, version):
    need(type(record) is dict and set(record) == RECORD_KEYS and type(record["schemaVersion"]) is int and
         record["schemaVersion"] == 1 and record["gameVersion"] == version and target_version(version), "Invalid portable qualification")
    need(isinstance(record["developmentVersion"], str) and re.fullmatch(re.escape(version)+r"-rc\.[1-9]\d*", record["developmentVersion"]),
         "Portable proof must bind a specific Development candidate version")
    need(win_identity.required(record["developmentVersion"]),
         "Canonical portable shipping proof requires the new actual Win32 identity Development candidate; older diagnostics do not qualify")
    need(hex_value(record["devSource"], HEX40) and hex_value(record["sourceTreeSha"], HEX40) and hex_value(record["archiveSha256"]),
         "Invalid portable source/archive hashes")
    need(all(valid_id(record[k]) for k in ("buildRunId", "buildRunAttempt", "workflowRunId", "workflowRunAttempt", "candidateArtifactId"))
         and record["buildRunId"] != record["workflowRunId"] and type(record["archiveSizeBytes"]) is int
         and 0 < record["archiveSizeBytes"] <= 2*1024**3-1 and artifact_digest(record["candidateArtifactSha256"]),
         "Invalid pinned Development or native workflow coordinates")
    evidence = record["evidence"]
    need(type(evidence) is dict and set(evidence) == set(JOBS), "Both separate Windows proof artifacts are required")
    for row in evidence.values():
        need(type(row) is dict and set(row) == {"artifactId", "artifactSha256", "receiptSha256"} and valid_id(row["artifactId"])
             and artifact_digest(row["artifactSha256"]) and hex_value(row["receiptSha256"]), "Invalid pinned evidence artifact")
    need(len({evidence["brand"]["artifactId"], evidence["adjacent"]["artifactId"], record["candidateArtifactId"]}) == 3,
         "Two separate proof artifacts, distinct from the Development artifact, are mandatory")


def record_at(source, path):
    """An absent regular committed record means opt-out, not failed Git/unknown source."""
    need(hex_value(source, HEX40), "Expected exact source commit")
    actual = subprocess.check_output(["git", "rev-parse", source+"^{commit}"], cwd=ROOT, text=True).strip()
    need(actual == source, "Unable to resolve exact committed source")
    lines = subprocess.check_output(["git", "ls-tree", source, "--", path], cwd=ROOT, text=True).splitlines()
    if not lines:
        return None
    need(len(lines) == 1 and re.fullmatch(r"100(?:644|755) blob [a-f0-9]{40}\t"+re.escape(path), lines[0]),
         "Expected a regular committed qualification record")
    data = subprocess.check_output(["git", "show", source+":"+path], cwd=ROOT)
    need(0 < len(data) <= 32768, "Qualification record is empty or oversized")
    result=json.loads(data)
    need(type(result) is dict, "Explicit portable qualification is not a JSON object")
    return result


class GithubProof:
    def api(self, endpoint):
        return native.api(endpoint)
    def trees(self, source, paths):
        return native.get_tree(source, paths)
    def download(self, run, artifact, path, info):
        # Same supported read-only GitHub artifact endpoint used by the native
        # storage input authenticator. Bind actual outer ZIP bytes as well.
        need(info["workflow_run"]["id"]==run and info["name"]==artifact, "Wrong exact evidence download")
        outer=path.parent/"evidence.zip"
        with outer.open("xb") as f:
            subprocess.run(["gh","api","-H","Accept: application/vnd.github+json",
                    f"repos/{REPO}/actions/artifacts/{info['id']}/zip"], stdout=f,check=True,timeout=180)
        need(outer.stat().st_size==info["size_in_bytes"] and 0<outer.stat().st_size<=128*1024*1024,
             "Unexpected native outer evidence size")
        with outer.open("rb") as f:
            need("sha256:"+hashlib.file_digest(f,"sha256").hexdigest()==info["digest"], "Outer native evidence artifact hash changed")
        with zipfile.ZipFile(outer) as z:
            entries=z.infolist()
            need(len(entries)==6 and len({e.filename for e in entries})==6 and sum(e.file_size for e in entries)<=128*1024*1024,
                 "Unexpected evidence archive entries")
            path.mkdir()
            for entry in entries:
                name=entry.filename
                need(re.fullmatch(r"[A-Za-z0-9_-]+\.[A-Za-z]+",name) is not None and not entry.is_dir() and
                     not entry.flag_bits&1 and not stat.S_ISLNK(entry.external_attr>>16) and not entry.external_attr&0x400 and
                     0<entry.file_size<=64*1024*1024, "Unsafe native evidence archive member")
                with z.open(entry) as src,(path/name).open("xb") as dst:
                    shutil.copyfileobj(src,dst,1024*1024)


def run_metadata(client, run_id, attempt, path, event):
    run = client.api(f"actions/runs/{run_id}")
    native.check_run(run, run_id, path, event)
    need(run.get("run_attempt") == attempt and hex_value(run.get("head_sha"), HEX40), "Run attempt/source mismatch")
    return run


def successful_jobs(client, run_id, attempt):
    response = client.api(f"actions/runs/{run_id}/attempts/{attempt}/jobs?per_page=100")
    jobs = response.get("jobs")
    need(type(jobs) is list and response.get("total_count") == len(jobs), "Incomplete native job listing")
    return jobs


def actual_job(jobs, name, expected_steps):
    matches = [j for j in jobs if j.get("name") == name]
    need(len(matches)==1, "Expected one exact native job: "+name)
    job = matches[0]
    need(valid_id(job.get("id")) and job.get("status")=="completed" and job.get("conclusion")=="success",
         "Failed or absent native job: "+name)
    steps = job.get("steps")
    need(type(steps) is list, "Missing native step records")
    for title in expected_steps:
        matches=[s for s in steps if s.get("name")==title]
        need(len(matches)==1 and matches[0].get("status")=="completed" and matches[0].get("conclusion")=="success",
             "Actual required native step did not pass: "+name)
    return job["id"]


def checked_artifact(client, run_id, source, name, artifact_id, digest):
    info = client.api(f"actions/artifacts/{artifact_id}")
    run = info.get("workflow_run") or {}
    need(info.get("id")==artifact_id and info.get("name")==name and info.get("digest")==digest and info.get("expired") is False
         and type(info.get("size_in_bytes")) is int and 0<info["size_in_bytes"]<=2*1024**3
         and run.get("id")==run_id and run.get("head_sha")==source and run.get("head_branch")=="main",
         "Native artifact metadata does not bind pinned ID, digest, branch and source")
    page = client.api(f"actions/runs/{run_id}/artifacts?per_page=100")
    rows = page.get("artifacts")
    need(type(rows) is list and page.get("total_count")==len(rows), "Incomplete native artifact listing")
    matches = [r for r in rows if r.get("name")==name]
    need(len(matches)==1 and matches[0].get("id")==artifact_id and matches[0].get("digest")==digest,
         "Ambiguous named artifact or mismatched digest")
    return info


def read_bound(root, name, digest, max_bytes):
    # Callers only pass exact fixed artifact basenames. No arbitrary paths from a receipt.
    need(hex_value(digest), "Missing artifact contents digest")
    path = root/name
    need(path.is_file() and not path.is_symlink() and 0 < path.stat().st_size <= max_bytes, "Missing or invalid native artifact: "+name)
    data = path.read_bytes()
    need(hashlib.sha256(data).hexdigest()==digest, "Native artifact file hash changed: "+name)
    return data.decode("utf-8-sig")


def validate_phase_log(log_text, job, version, expected_marker):
    """Pure route-specific actual log check; both producer and release can use it."""
    need(job in JOBS and expected_marker in (JOBS[job][2]+" "+phase for phase in JOBS[job][3]),
         "Unexpected actual Player phase marker")
    lines=log_text.splitlines()
    passes=[i for i,line in enumerate(lines) if line==expected_marker]
    need(len(passes)==1 and
         sum(line.startswith(("STL_BRAND_STORAGE_PASS", "STL_PORTABLE_CAREER_PASS")) for line in lines)==1 and
         failure(log_text) is None,
         "Missing or failed actual Player phase: "+expected_marker)
    if win_identity.required(version):
        expected_suffix="; configuredIdentifier=com.streamerlifetrue.game; company=Streamer Life; product=Streamer Life; executable=StreamerLifeTrue.exe; data=StreamerLifeTrue_Data; version="+version
        expected=re.compile(r"STL_WIN32_IDENTITY_READY: effectiveApplicationIdentifier=<(?:empty|null)>"+re.escape(expected_suffix))
        ready=[(i,line) for i,line in enumerate(lines) if "STL_WIN32_IDENTITY_READY:" in line]
        boot=[i for i,line in enumerate(lines) if line=="STL_BOOTSTRAP_READY: real apartment, workstation, camera and game flow initialized."]
        # BrandStorageProbe calls CheckIdentity in BeforeWorld AND its Run
        # coroutine after ApartmentBootstrap successfully initializes. The
        # portable probe checks identity once in BeforeWorld. Preserve the
        # exact source-proven route/count, identical actual observations,
        # and phase ordering; not a permissive multiple-marker exception.
        need(len(ready)==(2 if job=="brand" else 1) and all(expected.fullmatch(line) for _,line in ready) and
             len(boot)==1 and sum("STL_BOOTSTRAP_READY:" in line for line in lines)==1 and
             ready[0][0]<boot[0]<passes[0] and
             (job!="brand" or (ready[0][1]==ready[1][1] and boot[0]<ready[1][0]<passes[0])) and
             not any("STL_WIN32_IDENTITY_OBSERVED:" in line for line in lines),
             "Missing or contradictory exact actual Win32 identity evidence before phase pass")


def validate_receipt(record, job, root, probe_hashes):
    native_step, prefix, marker, phases = JOBS[job]
    current_windows_identity = win_identity.required(record["developmentVersion"])
    need(type(probe_hashes) is dict and set(probe_hashes)==set(probe_paths(record["developmentVersion"])) and
         all(hex_value(v,HEX40) for v in probe_hashes.values()), "Native storage probe map is not the exact reviewed version's path set")
    names = {"NativeStorageReceipt.json", prefix+"-native-result.txt"}
    names.update(prefix+"-"+part+suffix for part in phases for suffix in (".txt", "-Player.log"))
    need(root.is_dir() and not root.is_symlink() and {p.name for p in root.iterdir()}==names,
         "Unexpected storage evidence files (private saves and extra paths prohibited)")
    text = read_bound(root, "NativeStorageReceipt.json", record["evidence"][job]["receiptSha256"], 65536)
    receipt = json.loads(text)
    need(type(receipt) is dict and set(receipt)==RECEIPT_KEYS, "Invalid native receipt shape")
    fixed = {"schemaVersion":1, "repo":REPO, "workflowPath":WORKFLOW, "validationJob":job,
             "sourceCommit":record["devSource"], "version":record["developmentVersion"], "buildKind":"development",
             "probeBlobShas":probe_hashes, "historicalFixture":HISTORICAL if job=="brand" else None,
             "shippingMarkerPresent":False, "passed":True}
    for key in ("workflowRunId", "workflowRunAttempt", "buildRunId", "buildRunAttempt", "sourceTreeSha",
                "archiveSha256", "archiveSizeBytes", "candidateArtifactId", "candidateArtifactSha256"):
        fixed[key] = record[key]
    # Exact Python type checks prevent True being interpreted as numeric 1.
    need(all(type(receipt[k]) is type(v) and receipt[k]==v for k,v in fixed.items()),
         "Native receipt does not bind exact source, build, job and unmarked proof")
    summary_name = prefix+"-native-result.txt"
    need(receipt["summaryFile"]==summary_name, "Unexpected storage summary")
    summary = read_bound(root, summary_name, receipt["summarySha256"], 65536)
    brand_identity = ("stable configured identifier/actual native Win32 layout" if current_windows_identity else "stable Application.identifier")
    final_brand="PASS: exact actual renamed Company/Product, candidate version and "+brand_identity+"; legacy and current career slots never mixed; verified 0.1.2 source-written v5 career upgraded in place with retained wallet and backup; recognized old settings retained. SHA "+record["devSource"]+". No GPU benchmark or automatic NVIDIA recognition."
    final_portable="PASS: two separate actual Unity Development Player processes used one adjacent Save; SHA "+record["devSource"]+". No shipping marker or GPU benchmark."
    wanted=(["legacy actual Windows Player PASS","current actual Windows Player PASS",final_brand] if job=="brand"
            else ["write native process: PASS","read native process: PASS",final_portable])
    need(summary.splitlines()==wanted, "Incomplete native storage summary")
    rows=receipt["phases"]
    need(type(rows) is list and len(rows)==2, "Expected two separate successful Player phases")
    for row, phase in zip(rows, phases):
        report=prefix+"-"+phase+".txt"; log=prefix+"-"+phase+"-Player.log"; expected_marker=marker+" "+phase
        need(type(row) is dict and set(row)=={"name","marker","reportFile","reportSha256","logFile","logSha256"}
             and row["name"]==phase and row["marker"]==expected_marker and row["reportFile"]==report and row["logFile"]==log,
             "Native Player phase names/order mismatch")
        report_text=read_bound(root, report, row["reportSha256"], 65536)
        log_text=read_bound(root, log, row["logSha256"], 64*1024*1024)
        need(report_text.startswith(expected_marker) and failure(report_text) is None,
             "Missing or failed actual Player phase: "+phase)
        validate_phase_log(log_text,job,record["developmentVersion"],expected_marker)
        if job=="brand":
            need("actual company/product Streamer Life; version "+record["developmentVersion"] in report_text, "Missing actual native identity in report")
        else:
            need("exact adjacent career, encoder, home, backup and mixer values" in report_text and
                 "Ordinary career absent; legacy settings unchanged." in report_text, "Missing exact native storage path and isolation report")
    return receipt


def prove(record, ordinary_qual, shipping_source, version, client):
    validate_record(record, version)
    native.validate_record(ordinary_qual, version)
    need(ordinary_qual["devSource"]==record["devSource"] and ordinary_qual["buildRun"]==record["buildRunId"],
         "Portable proof must refer to the exact ordinary gameplay-qualified Development Player")
    build=run_metadata(client, record["buildRunId"], record["buildRunAttempt"], native.NATIVE, {"push","workflow_dispatch"})
    storage=run_metadata(client, record["workflowRunId"], record["workflowRunAttempt"], WORKFLOW, {"workflow_dispatch","workflow_run"})
    need(build["head_sha"]==record["devSource"], "Development artifact uses another source commit")
    commit=client.api("git/commits/"+record["devSource"])
    need(commit.get("sha")==record["devSource"] and commit.get("tree",{}).get("sha")==record["sourceTreeSha"],
         "Native receipt did not bind the exact Development source tree")
    paths=tuple(dict.fromkeys((*native.source_lock(version),*STORAGE_LOCK)))
    expected=client.trees(record["devSource"], paths)
    need(expected==client.trees(shipping_source, paths), "Shipping game, packaging or storage proof procedure changed since Development")
    verifier=client.trees(storage["head_sha"], paths)
    need(all(expected[k]==verifier[k] for k in STORAGE_LOCK), "Portable evidence workflow/probes differ from qualified Development source")
    probe_hashes={p:expected[p] for p in probe_paths(record["developmentVersion"])}
    actual_job(successful_jobs(client,record["buildRunId"],record["buildRunAttempt"]), "build", (
        "Build Windows Mono x64 with official Unity 6000.7.1f1 image",
        "Validate and package candidate build (not a release)", "Verify the exact candidate ZIP against the shipping contract",
        "Store candidate for manual Windows playtest"))
    checked_artifact(client,record["buildRunId"],record["devSource"],CANDIDATE,record["candidateArtifactId"],record["candidateArtifactSha256"])
    jobs=successful_jobs(client,record["workflowRunId"],record["workflowRunAttempt"])
    seen_jobs=set()
    for job,(step,*_) in JOBS.items():
        label="branded" if job=="brand" else "adjacent"
        job_id=actual_job(jobs,job,(step,f"Create exact {label} native storage receipt",
            f"Retain {label} native storage receipt and actual phase evidence"))
        need(job_id not in seen_jobs, "Storage evidence jobs must be distinct Windows runs")
        seen_jobs.add(job_id)
        bound=record["evidence"][job]; name=f"portable-game-{job}-evidence"
        args=(record["workflowRunId"],storage["head_sha"],name,bound["artifactId"],bound["artifactSha256"])
        info=checked_artifact(client,*args)
        with tempfile.TemporaryDirectory(prefix="stl-portable-evidence-") as td:
            root=Path(td)/"artifact"
            client.download(record["workflowRunId"],name,root,info)
            validate_receipt(record,job,root,probe_hashes)
        checked_artifact(client,*args)


def authorized(version, source, development=False, *, required=False):
    # Nothing in a normal/old/Development package can accidentally claim the capability.
    if development or not target_version(version):
        need(not required, "Only ordinary, qualified 0.1.3 or later may carry the portable-save marker")
        return False
    record=record_at(source, RECORD+version+".json")
    if record is None:
        need(not required, "No reviewed portable proof on that source")
        return False
    need(os.environ.get("GITHUB_ACTIONS")=="true" and os.environ.get("GITHUB_REPOSITORY")==REPO and
         os.environ.get("GITHUB_REF")=="refs/heads/main", "Native portable proof requires trusted main Actions")
    qual=record_at(source,native.QUAL+version+".json")
    prove(record,qual,source,version,GithubProof())
    # Retain the existing full native ordinary gameplay qualification too. This
    # is read-only and is run before Unity, at the marked package and at promotion.
    ordinary=native.verify_source(source,version)
    need(ordinary.get("archiveSha256")==record["archiveSha256"] and ordinary.get("version")==record["developmentVersion"] and
         ordinary.get("sourceCommit")==record["devSource"] and str(ordinary.get("buildRunId"))==str(record["buildRunId"]),
         "Ordinary WARP and both storage jobs must qualify the exact same Development ZIP")
    print("Verified both native storage proof jobs and exact ordinary Development game tree.")
    return True


def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("source");p.add_argument("version");p.add_argument("--development",action="store_true")
    p.add_argument("--github-output",type=Path,required=True)
    args=p.parse_args()
    enabled=authorized(args.version,args.source,args.development)
    with args.github_output.open("a",encoding="utf-8") as f:
        f.write("packaging="+("--portable-save" if enabled else "")+"\n")
    print("Portable marker packaging option "+("qualified" if enabled else "disabled"))


if __name__=="__main__":
    main()
