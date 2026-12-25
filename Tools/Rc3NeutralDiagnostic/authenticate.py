"""Diagnostic only. Exact RC3 and reviewed ordinary neutral fixture; only existing adjacent proof; no release receipts."""
from pathlib import Path
import sys, tempfile, subprocess, zipfile
source = Path("CandidateSource").resolve()
sys.path.insert(0, str(source / "Tools"))
import native_storage_evidence as n
SHA = "daa801f34518f861fa2b71002ca3b8555b8e0ccb"
TREE = "e486e3f75570be4260c27ce4c4a0654cdcdb17b5"
RUN = 51838802734
VERSION = "0.1.3-rc.3"
INNER = "6bdbe1714ed9ff08331a32b266032a99baf2651d3c13b5290ac208eb68eb3954"
n.require_exact_git(source, SHA, TREE, VERSION)
run = n.github(f"actions/runs/{RUN}")
n.need(n.build_source(run, RUN) == SHA and run["run_attempt"] == 1, "Wrong known RC3 build")
n.check_build_steps(n.github(f"actions/runs/{RUN}/attempts/1/jobs?per_page=100")["jobs"])
a = n.select_artifact(n.github(f"actions/runs/{RUN}/artifacts?per_page=100")["artifacts"], RUN)
n.need((a["id"], a["digest"], a["size_in_bytes"]) ==
       (17869961017, "sha256:be2241bcd5ff5a7a941d04782c2ffe56181dabb0862b2a5a3be13cedc84773f6", 135238134), "Wrong immutable service artifact")
pair = Path("VerifiedDiagnosticInput")
with tempfile.TemporaryDirectory(prefix="stl-registry-diagnostic-") as temp:
    outer = Path(temp) / "artifact.zip"
    with outer.open("xb") as f:
        subprocess.run(n.actions_zip_command(a["id"]), stdout=f, check=True, timeout=300)
    n.materialize_outer(outer,a,pair)
m = n.verify_development_pair(pair,SHA,VERSION)
n.need(m["sha256"] == INNER and m["sizeBytes"] == 135237397, "Wrong original inner ZIP")
out = Path("VerifiedPlayer")
out.mkdir()
with zipfile.ZipFile(pair / n.ZIP) as z: z.extractall(out)
import optional_local_actor_evidence as o
import qualified_portable_game as q
o.proof_pins(SHA, source)
client=q.GithubProof()
storage=51839765807
meta=client.api(f"actions/runs/{storage}")
n.need(meta["head_sha"]==SHA and meta["head_branch"]=="main" and meta["path"]==n.WORKFLOW and
       meta["run_attempt"]==1 and meta["conclusion"]=="failure" and meta["status"]=="completed","Expected original incomplete native storage run, never qualified")
jobs=q.successful_jobs(client,storage,1)
adj=q.actual_job(jobs,"adjacent",("Run actual adjacent portable write and read Unity processes","Create exact adjacent native storage receipt","Retain adjacent native storage receipt and actual phase evidence"))
n.need(adj==160267832504,"Wrong real adjacent job")
name="portable-game-adjacent-evidence"
digest="sha256:688890aec7859a2e4e59f34111d8d9f61a456b52a5d5c70dbba6f65f01a37e5d"
info=q.checked_artifact(client,storage,SHA,name,17869767386,digest)
with tempfile.TemporaryDirectory(prefix="stl-neutral-actual-adjacent-") as temp:
    root=Path(temp)/"adjacent"
    client.download(storage,name,root,info)
    rec=dict(developmentVersion=VERSION,devSource=SHA,sourceTreeSha=TREE,buildRunId=RUN,buildRunAttempt=1,
             workflowRunId=storage,workflowRunAttempt=1,archiveSha256=INNER,archiveSizeBytes=135237397,
             candidateArtifactId=17869961017,candidateArtifactSha256=a["digest"],
             evidence={"adjacent":{"receiptSha256":n.sha(root/"NativeStorageReceipt.json")}})
    q.validate_receipt(rec,"adjacent",root,n.probe_pins(VERSION))
print("Exact reviewed seven source pins and existing genuine adjacent native proof verified. Brand absent; ordinary neutral diagnosis only, never optional qualification or publication.")
