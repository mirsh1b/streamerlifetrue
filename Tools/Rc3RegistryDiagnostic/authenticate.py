"""Diagnostic only. Authenticate a fixed original successful Development artifact; never create release receipts."""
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
print("Authenticated ORIGINAL RC3 for DIAGNOSIS ONLY; not qualification or publication.")
