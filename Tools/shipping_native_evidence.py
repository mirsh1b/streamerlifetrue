"""Shared read-only exact shipping WARP and immutable full candidate pair gate.

Development (including a complete matrix) is not a shipping boot proof. The
ordinary runtime verifier owns route/job/attempt checks; this consumer rechecks
the licensed build and independently downloads & hashes the actual paired ZIP.
"""
from pathlib import Path
import subprocess
import tempfile

import native_storage_evidence as native
import verify_qualified_game_tree as gate
from verify_release_pair import verify


def need(ok, why):
    native.need(ok, why)


def _version_tuple(version):
    need(isinstance(version,str) and gate.VERSION.fullmatch(version),"Expected ordinary shipping version")
    return tuple(int(part) for part in version.split("."))


def _attempt(run):
    a=run.get("run_attempt")
    need(native.positive_int(a),"Missing exact actual run attempt")
    return a


def _candidate(build_id, source):
    page=native.github(f"actions/runs/{build_id}/artifacts?per_page=100")
    rows=page.get("artifacts")
    need(type(rows) is list and type(page.get("total_count")) is int and page["total_count"]==len(rows),
         "Incomplete exact candidate artifact list")
    info=native.select_artifact(rows,build_id)
    direct=native.github(f"actions/artifacts/{info['id']}")
    keys=("id","name","digest","size_in_bytes","expired")
    need(all(type(info.get(k)) is type(direct.get(k)) and info.get(k)==direct.get(k) for k in keys),
         "Candidate artifact metadata changed")
    for row in (info,direct):
        origin=row.get("workflow_run") or {}
        need(origin.get("id")==build_id and origin.get("head_sha")==source and origin.get("head_branch")=="main",
             "Candidate bytes are not bound to the exact trusted shipping build")
    return info


def prepare_shipping_pair(source,version,digest,build_id,warp_id,pair:Path,*,expect_portable=None):
    need(isinstance(source,str) and native.HEX40.fullmatch(source) and isinstance(digest,str) and native.HEX64.fullmatch(digest)
         and native.positive_int(build_id) and native.positive_int(warp_id) and build_id!=warp_id,
         "Invalid exact ordinary shipping coordinates")
    modern=_version_tuple(version)>=(0,1,3)
    need(not pair.exists() and not pair.is_symlink(),"New exact shipping pair only")
    # One shared route-aware verifier: it authenticates either the actual marked
    # shipping boot proof or the historical legacy release boot route. A successful
    # Development matrix is never sufficient for an ordinary shipping ZIP.
    runtime,binding=gate.verify_shipping_warp(source,version,digest,build_id,warp_id)
    need(type(runtime) is dict and type(runtime.get("schemaVersion")) is int and runtime["schemaVersion"]==1 and
         runtime.get("buildKind")=="release" and runtime.get("version")==version and runtime.get("sourceCommit")==source and
         runtime.get("archiveSha256")==digest and str(runtime.get("buildRunId"))==str(build_id),
         "Shared shipping WARP result is not the exact release archive")
    need(not modern or type(binding) is dict,"New ordinary shipping requires actual release-boot proof, not legacy or Development")
    build=native.github(f"actions/runs/{build_id}")
    warp=native.github(f"actions/runs/{warp_id}")
    need(native.build_source(build,build_id)==source,"Wrong actual ordinary shipping build")
    gate.check_run(warp,warp_id,gate.SMOKE,{"workflow_run","workflow_dispatch"})
    build_attempt,warp_attempt=_attempt(build),_attempt(warp)
    jobs=native.github(f"actions/runs/{build_id}/attempts/{build_attempt}/jobs?per_page=100")
    need(type(jobs.get("jobs")) is list and type(jobs.get("total_count")) is int and jobs["total_count"]==len(jobs["jobs"]),
         "Incomplete exact successful licensed build job list")
    native.check_build_steps(jobs["jobs"])
    a=_candidate(build_id,source)
    if binding is not None:
        expected=dict(route="release-boot",buildKind="release",version=version,sourceCommit=source,archiveSha256=digest,
                      buildRunId=build_id,buildRunAttempt=build_attempt,workflowRunId=warp_id,workflowRunAttempt=warp_attempt,
                      candidateArtifactId=a["id"],candidateArtifactSha256=a["digest"])
        need(type(binding) is dict and all(type(binding.get(k)) is type(v) and binding[k]==v for k,v in expected.items()) and
             native.positive_int(binding.get("archiveSizeBytes")),
             "Shipping WARP proof is not bound to this exact licensed build attempt and candidate artifact")
    with tempfile.TemporaryDirectory(prefix="stl-shipping-exact-pair-") as td:
        outer=Path(td)/"artifact.zip"
        with outer.open("xb") as out:
            subprocess.run(native.actions_zip_command(a["id"]),stdout=out,check=True,timeout=300)
        native.materialize_outer(outer,a,pair)
    m=verify("game",pair,source,expect_portable=expect_portable)
    need(m["version"]==version and m.get("buildKind","release" if not modern else None)=="release" and m["sha256"]==digest and
         native.positive_int(m.get("sizeBytes")) and (binding is None or m["sizeBytes"]==binding["archiveSizeBytes"]),
         "Actual full shipping ZIP is a different candidate, version, build kind or size")
    # Reject a rerun/artifact swap observed during preparation. No release write
    # or latest/name-based fallback is performed.
    after_build=native.github(f"actions/runs/{build_id}")
    after_warp=native.github(f"actions/runs/{warp_id}")
    need(native.build_source(after_build,build_id)==source and _attempt(after_build)==build_attempt,
         "Licensed build was replaced or rerun while authenticating pair")
    gate.check_run(after_warp,warp_id,gate.SMOKE,{"workflow_run","workflow_dispatch"})
    need(_attempt(after_warp)==warp_attempt and after_warp.get("head_sha")==warp.get("head_sha"),
         "Shipping WARP attempt changed while authenticating pair")
    again=_candidate(build_id,source)
    need(all(again[k]==a[k] for k in ("id","digest","size_in_bytes")),
         "Shipping build artifact changed while authenticating full pair")
    return m,a,binding
