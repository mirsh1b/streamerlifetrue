"""Pure, fail-closed proof of one exact WARP input and separate native phase evidence."""
from __future__ import annotations
import hashlib
import json
from pathlib import Path, PurePosixPath
import re
import struct
import zlib

from verify_player_exceptions import failure

REPO="mirsh1b/streamerlifetrue"
WORKFLOW=".github/workflows/windows-smoke.yml"
NATIVE=".github/workflows/unity-windows.yml"
CANDIDATE="Streamer-Life-True-Windows-x64-candidate"
PHASES=("apartment","desktop","player")
PHASE_STEP="Run actual Development WARP probe"
PHASE_STAMP="Bind actual Development phase receipt"
PHASE_UPLOAD="Retain exact Development phase receipt and logs"
CONSOLIDATE_STEP="Consolidate actual independent Development WARP results"
CONSOLIDATE_UPLOAD="Retain consolidated actual Windows smoke evidence"
SHIPPING_STEP="Start actual Windows Player with Direct3D11 WARP"
SHIPPING_STAMP="Bind actual ordinary Windows boot receipt"
SHIPPING_UPLOAD="Record actual Windows smoke logs and game-window image if captured"
PREP_STEP="Authenticate exact successful Unity candidate for WARP"
PREP_STEPS=(PREP_STEP,"Transfer one immutable WARP Player input","Retain source and archive witness independently of worker success")
INPUT_NAME="WarpInput.json"; RUNTIME_NAME="RuntimeRun.json"
MATRIX_NAME="MatrixProof.json"; PHASE_NAME="PhaseProof.json"; BOOT_NAME="ReleaseBootProof.json"
ARTIFACT="windows-warp-smoke-evidence"; INPUT_ARTIFACT="windows-warp-pinned-input"
WITNESS="windows-warp-input-witness"; PHASE_ARTIFACT="windows-warp-phase-"
NEW_PATHS=("Tools/windows_warp_matrix.py","Tools/windows_warp_evidence.py")
HEX40=re.compile(r"[a-f0-9]{40}",re.ASCII)
HEX64=re.compile(r"[a-f0-9]{64}",re.ASCII)
VERSION=re.compile(r"(?:0|[1-9][0-9]{0,4})(?:\.(?:0|[1-9][0-9]{0,4})){2}(?:-[0-9A-Za-z.-]+)?",re.ASCII)
INPUT_KEYS={"schemaVersion","repo","workflowPath","workflowRunId","workflowRunAttempt","workflowSource","route","buildRunId",
    "buildRunAttempt","sourceCommit","sourceTreeSha","candidateArtifactId","candidateArtifactSha256","archiveSha256","archiveSizeBytes",
    "version","buildKind","requireBootstrap"}


def need(ok,why):
    if not ok:raise ValueError(why)
def positive(value):return type(value) is int and 0<value<10**20
def is_hex(value,pattern=HEX64):return isinstance(value,str) and pattern.fullmatch(value) is not None
def digest(value):return isinstance(value,str) and value.startswith("sha256:") and is_hex(value[7:])
def game_version(version):
    need(isinstance(version,str) and VERSION.fullmatch(version),"Invalid exact WARP version")
    return tuple(map(int,version.split("-")[0].split(".")))
def wants_new(version):return game_version(version) >= (0,1,3)
def wants_game_quality(version):return game_version(version) >= (0,1,4)
def phase_job(phase):return "development ("+phase+")"
def json_bytes(value):return (json.dumps(value,sort_keys=True,indent=2)+"\n").encode()
def write_json(path,value):
    with path.open("xb") as f:f.write(json_bytes(value))
def sha(path):
    with path.open("rb") as f:return hashlib.file_digest(f,"sha256").hexdigest()
def small(path,limit=65536):
    need(path.is_file() and not path.is_symlink() and 0<path.stat().st_size<=limit,"Missing/oversized evidence file: "+path.name)
    return path.read_bytes()
def read_json(path,limit=65536):
    data=json.loads(small(path,limit).decode("utf-8-sig"))
    need(type(data) is dict,"Expected JSON evidence object")
    return data
def text(path,limit=64*1024*1024):return small(path,limit).decode("utf-8-sig",errors="replace")

def validate_input(i):
    need(type(i) is dict and set(i)==INPUT_KEYS and type(i["schemaVersion"]) is int and i["schemaVersion"]==1 and i["repo"]==REPO and
         i["workflowPath"]==WORKFLOW,"Unexpected WARP input schema/repo/workflow")
    need(all(positive(i[k]) for k in ("workflowRunId","workflowRunAttempt","buildRunId","buildRunAttempt","candidateArtifactId")) and
         i["workflowRunId"]!=i["buildRunId"],"Invalid WARP/build run identity")
    need(all(is_hex(i[k],HEX40) for k in ("workflowSource","sourceCommit","sourceTreeSha")) and
         is_hex(i["archiveSha256"]) and digest(i["candidateArtifactSha256"]) and type(i["archiveSizeBytes"]) is int and
         0<i["archiveSizeBytes"]<=2*1024**3-1 and isinstance(i["version"],str) and VERSION.fullmatch(i["version"]),
         "Invalid WARP source/archive binding")
    need(type(i["requireBootstrap"]) is bool and
         (i["route"],i["buildKind"]) in (("development-matrix","development"),("release-boot","release")),
         "WARP mode/build kind mismatch")
    if i["route"]=="development-matrix" or wants_new(i["version"]):
        need(i["requireBootstrap"] is True,"Modern native artifact lacks explicit bootstrap requirement")
    return i


def runtime_receipt(i):
    return dict(schemaVersion=1,buildRunId=str(i["buildRunId"]),sourceCommit=i["sourceCommit"],
                version=i["version"],archiveSha256=i["archiveSha256"],buildKind=i["buildKind"])


def read_binding(root):
    i=validate_input(read_json(root/INPUT_NAME))
    r=read_json(root/RUNTIME_NAME)
    need(r==runtime_receipt(i) and type(r.get("schemaVersion")) is int,"RuntimeRun differs from exact pinned input")
    return i,r,sha(root/INPUT_NAME)


def expect_binding(i,build,warp,source,version,archive=None,kind="development"):
    # Build and workflow metadata are actual API values already checked by caller.
    validate_input(i)
    need(i["buildRunId"]==build["id"] and i["buildRunAttempt"]==build.get("run_attempt") and i["sourceCommit"]==source==build["head_sha"] and
         i["workflowRunId"]==warp["id"] and i["workflowRunAttempt"]==warp.get("run_attempt") and i["workflowSource"]==warp["head_sha"] and
         i["buildKind"]==kind,"Native WARP runtime/build run attempt/source/mode mismatch")
    need(i["version"]==version and (archive is None or i["archiveSha256"]==archive),"Native WARP archive/version mismatch")


def actual_job(jobs,name,steps):
    found=[j for j in jobs if j.get("name")==name]
    need(len(found)==1,"Missing/duplicate exact native job: "+name)
    j=found[0]
    need(positive(j.get("id")) and j.get("status")=="completed" and j.get("conclusion")=="success","Native job not successful: "+name)
    for title in steps:
        rows=[s for s in j.get("steps",[]) if s.get("name")==title]
        need(len(rows)==1 and rows[0].get("status")=="completed" and rows[0].get("conclusion")=="success",
             "Actual required native step not successful: "+name+" / "+title)
    return j["id"]


def allowed_phase_file(relative,phase):
    prefix="RuntimeSmoke/"
    if relative in (prefix+"smoke.txt",prefix+phase+"-Player.log"):return True
    sub=prefix+phase+"-evidence/"
    if not relative.startswith(sub):return False
    name=relative[len(sub):]
    return re.fullmatch(r"[A-Za-z0-9_.-]+\.(?:png|txt)",name) is not None or name=="capture.json"


def allowed_boot_file(relative):
    return relative in ("RuntimeSmoke/smoke.txt","RuntimeSmoke/Player.log","RuntimeSmoke/game-window.png")


def file_table(root,select):
    # Strictly enumerate selected public evidence only; no Career/Save or
    # arbitrary fixture files can be added to the published proof.
    data={}
    for path in sorted(root.rglob("*")):
        rel=path.relative_to(root).as_posix()
        if not select(rel):continue
        need(path.is_file() and not path.is_symlink() and 0<path.stat().st_size<=64*1024*1024,"Invalid actual evidence file")
        need(all(not x.is_symlink() for x in path.parents if x!=root.parent),"Linked actual evidence path")
        data[rel]=[path.stat().st_size,sha(path)]
    need(len(data)<=256 and sum(x[0] for x in data.values())<=256*1024*1024,"Oversized evidence group")
    return data


def valid_png(path):
    data=small(path,64*1024*1024)
    need(data.startswith(b"\x89PNG\r\n\x1a\n"),"Invalid actual PNG")
    i=8; first=True; idat=False;end=False
    while i<len(data):
        need(i+12<=len(data),"Truncated PNG chunk")
        size=struct.unpack_from(">I",data,i)[0];k=data[i+4:i+8];stop=i+8+size
        need(stop+4<=len(data),"Truncated PNG data")
        need(zlib.crc32(data[i+4:stop]) & 0xffffffff==struct.unpack_from(">I",data,stop)[0],"Captured PNG CRC mismatch")
        if first:
            need(k==b"IHDR" and size==13,"Missing PNG header")
            width,height=struct.unpack_from(">II",data,i+8)
            need(64<=width<=4096 and 64<=height<=4096,"Unexpected actual PNG dimensions")
            first=False
        if k==b"IDAT":idat=True
        if k==b"IEND":
            need(size==0 and stop+4==len(data),"Malformed PNG end")
            end=True
        i=stop+4
    need(idat and end,"Incomplete actual Unity PNG")
    return width,height


def phase_receipt_path(phase):return "PhaseProofs/"+phase+".json"
def phase_input_path(phase):return "PhaseProofs/"+phase+"-input.json"
def phase_runtime_path(phase):return "PhaseProofs/"+phase+"-runtime.json"
def summary_path(phase):return "RuntimeSmoke/"+phase+"-summary.txt"
def aggregate_path(relative,phase):
    return summary_path(phase) if relative=="RuntimeSmoke/smoke.txt" else relative


def installed_game_quality_phase(report):
    lines=report.splitlines();name="installed game graphics"
    starts=[i for i,line in enumerate(lines) if line.startswith("PHASE BEGIN "+name)]
    ends=[i for i,line in enumerate(lines) if line.startswith("PHASE PASS "+name)]
    need(len(starts)==len(ends)==1 and starts[0]<ends[0] and
         re.fullmatch(r"PHASE BEGIN installed game graphics at frame [0-9]+",lines[starts[0]]) and
         re.fullmatch(r"PHASE PASS installed game graphics; [1-9][0-9]* actual passed assertions\.",lines[ends[0]]),
         "Missing unique ordered actual installed-game-graphics phase boundaries")
    need(not any(line.startswith(("PHASE FAIL "+name,"PHASE FAILURE "+name)) for line in lines),
         "Actual installed-game-graphics phase recorded a failure")
    measured=[(i,line) for i,line in enumerate(lines) if line.startswith("GAME QUALITY ")]
    need(len(measured)==3 and all(starts[0]<i<ends[0] for i,_ in measured) and
         all(line.startswith("GAME QUALITY "+label+": ") for (_,line),label in zip(measured,("starter","performance","downgraded"))),
         "Actual game graphics measurements missing, unordered, or outside their successful phase")
    # The immutable completed phase report includes every real assertion and measurement.
    # A later independent phase may append to progress and the final PASS comes afterward.
    return lines[starts[0]:ends[0]+1]


def check_installed_game_quality(report,progress,dimensions):
    # 0.1.4 introduces a new independent live Player route. Keep historical
    # 0.1.3 qualification reproducible; require each exact new proof for future versions.
    completed=installed_game_quality_phase(report)
    need(completed==installed_game_quality_phase(progress),"Durable actual installed-game-graphics phase differs from final report")
    rows={}
    pattern=(r"GAME QUALITY (starter|performance|downgraded): (pc_starter|pc_performance), actual primary direct=true, actual desktop=([1-9][0-9]*)x([1-9][0-9]*), "
             r"host reported VRAM=(-?[0-9]+), chosen=([0-9]+), texture=([1-9][0-9]*)x([1-9][0-9]*), cadence cap=([1-9][0-9]*), "
             r"successful allocations=([1-9][0-9]*); not measured GPU performance\.")
    for line in completed:
        if not line.startswith("GAME QUALITY "):continue
        match=re.fullmatch(pattern,line)
        need(match is not None,"Invalid actual installed game graphics measurement")
        label,sku,*numeric=match.groups()
        need(label not in rows,"Duplicate actual installed game graphics measurement")
        width,height,vram,chosen,tex_width,tex_height,cap,allocations=map(int,numeric)
        # Both captures are from actual focused/primary rendering. The starter
        # PC always limits to 432p; Performance may be lower than 720p on WARP.
        expected_pc,expected_choice,expected_cap=("pc_performance",720,60) if label=="performance" else ("pc_starter",432 if label=="starter" else 0,30)
        need((sku,chosen,cap)==(expected_pc,expected_choice,expected_cap),"Virtual PC/selected preset/cadence evidence mismatch")
        # Same independently calculable quantized display demand as the direct view:
        # cap 540p below 1024MB actual reported VRAM, not simulated virtual hardware.
        expected_height=432 if label!="performance" else (540 if min(height*16,width*9)<=555*16 or 0<vram<1024 else 720)
        need((tex_width,tex_height)==(expected_height*16//9,expected_height),"Actual arena texture exceeds host or installed PC limit")
        rows[label]=(tex_width,tex_height,allocations)
    need(set(rows)=={"starter","performance","downgraded"},"Missing one actual virtual PC measurement")
    start,performance,down=(rows[label] for label in ("starter","performance","downgraded"))
    need(performance[2]>start[2] and down[2]>performance[2],"Changed physical target did not allocate as required")
    for label,row in (("starter",start),("upgraded",performance)):
        need(dimensions.get("game-quality-"+label+".png")==row[:2],"Missing actual game graphics PNG or size mismatch")


def check_premium_encoder_journey(report,log,dimensions):
    # Only the reviewed >=0.1.4 Development Player has this additional actual
    # geometry/encoder scenario. Headers and the source-bound ordered native
    # assertions must agree; a well-named PNG or configured rate is not a GPU
    # benchmark and cannot independently qualify an absent real phase.
    pictures={"presenter-webcam-premium-ultra-448x252.png":(448,252),
              "presenter-webcam-premium-flagship-512x288.png":(512,288)}
    need({k:v for k,v in dimensions.items() if k.startswith("presenter-webcam-premium-")}==pictures,
         "Missing, mislabeled, or unexpected actual premium portrait PNG")
    lines=report.splitlines(); log_lines=log.splitlines()
    result=re.fullmatch(r"STL_PLAYER_PROBE_PASS checks=([1-9][0-9]*)",lines[-1] if lines else "")
    logged=[re.fullmatch(r"STL_PLAYER_PROBE_PASS checks=([1-9][0-9]*) output=.+",line) for line in log_lines
            if line.startswith("STL_PLAYER_PROBE_PASS")]
    need(result is not None and len(logged)==1 and logged[0] is not None and logged[0].group(1)==result.group(1) and
         sum(line.startswith("OK ") for line in lines)==int(result.group(1)) and
         sum(line.startswith("STL_PLAYER_PROBE_PASS") for line in lines)==1 and
         not any(line.startswith(("POSE FAIL ","FAIL ","PHASE FAIL")) for line in lines),
         "Actual premium Player report/assertion count or final marker differs from native log")
    def one(line):
        hits=[i for i,item in enumerate(lines) if item==line]
        need(len(hits)==1,"Missing or repeated actual premium assertion: "+line)
        return hits[0]
    def ordered(items):
        need(all(a<b for a,b in zip(items,items[1:])),"Actual premium sequence is out of order")
    shared=[one("OK both physical screens share the on-air room image: "+label) for label in ("primary","side","free")]
    # Existing genuine neutral same-session live dual-screen program checks
    # are retained. Premium itself tests the actual Director texture, not an
    # invented second public channel or an owner's private model.
    begin=one("OK premium encoder uses only the disposable career")
    setup=[begin,one("OK premium encoder isolated balanced seed, not gameplay income"),
           *[one("OK premium encoder actual paid and installed: "+sku) for sku in ("camera_cinema","pc_studio_ultra","pc_flagship")],
           one("OK select owned Ultra hardware before opening studio"),
           one("OK installed Cinema has an actual fixed scene lens and seated public presenter")]
    ordered([*shared,*setup])
    aim="OK fixed premium lens remains aimed at the same real seated framing after physical support registration"
    mesh="OK actual imported monitor geometry available for Cinema ray checks"
    center="OK Cinema centre ray does not cross any actual monitor triangle"
    landmarks="OK Cinema evaluates actual seated anatomical landmarks"
    ray_prefix="OK Cinema physical sight reaches real ";ray_suffix=" without the monitor shell"
    known={"Анатомическая ось взгляда","StudioCrown","Neck","LeftArm","RightArm","LeftForeArm","RightForeArm","LeftHand","RightHand"}
    bare=one("OK Cinema standing device follows real desk support: bare ash")
    mat=one("OK wide desk mat is bought, carried and actually installed before premium lens inspection")
    retained=one("OK changing physical support retains the installed Cinema device")
    cloth=one("OK Cinema standing device follows real desk support: wide cloth")
    chosen27=one("OK actual Director selects the new 27 preset")
    ordered([setup[-1],bare,mat,retained,cloth,chosen27])
    def mount(start,end):
        block=lines[start+1:end]
        indexes=[]
        for marker in (aim,mesh,center,landmarks):
            hits=[i for i,item in enumerate(block) if item==marker]
            need(len(hits)==1,"Missing exact actual Cinema mount assertion: "+marker)
            indexes.append(hits[0])
        ordered(indexes)
        rays=[(i,item[len(ray_prefix):-len(ray_suffix)]) for i,item in enumerate(block)
              if item.startswith(ray_prefix) and item.endswith(ray_suffix)]
        names={name for _,name in rays}
        need(8<=len(rays)==len(names)<=len(known) and names<=known and
             all(indexes[2]<i<indexes[3] for i,_ in rays),
             "Incomplete actual anatomical Cinema monitor-clearance rays")
        return names,len(rays)
    bare_names,bare_count=mount(bare,mat);cloth_names,cloth_count=mount(cloth,chosen27)
    need(bare_names==cloth_names and sum(item.startswith(ray_prefix) for item in lines)==bare_count+cloth_count and
         all(lines.count(marker)==2 for marker in (aim,mesh,center,landmarks)),
         "Cinema mount/ray proof does not cover the same real seated landmarks before and after desk mat")
    def frame(name,width,height,cap):
        return [one(f"OK premium real fresh program texture and requested rate: {name} {width}x{height} / {cap}"),
                one("OK visible Director reports the actual constrained output, not a claimed hardware FPS: "+name),
                one(f"PREMIUM FRAME {name} actual={width}x{height} requestedCap={cap}")]
    ultra=frame("ultra",448,252,27);ultra30=frame("ultra with requested 30",448,252,27)
    flagship=frame("flagship live",512,288,30);reduced=frame("flagship live reduced bitrate",362,204,30)
    need([i for i,line in enumerate(lines) if line.startswith("PREMIUM FRAME ")]==[ultra[-1],ultra30[-1],flagship[-1],reduced[-1]],
         "Extra, malformed or unordered actual premium measurement")
    end=one("PREMIUM ENCODER actual Texture and requested cap proved; WARP is not an achieved 27/30 FPS benchmark.")
    need(end==len(lines)-2,"Premium completion must precede the actual final Player PASS")
    ordered([chosen27,*ultra,one("OK true program frame has a nonblank central subject area: premium-ultra"),
             one("OK actual Director selects 30 and persisted selection is independent of device cap"),*ultra30,
             one("OK requested 30 does not rebuild unchanged Ultra camera output"),
             one("OK owned Flagship reselect is free"),one("OK upgraded PC does not move the physical Cinema lens"),
             one("OK premium on-air host remains a real free broadcast"),*flagship,
             one("OK true program frame has a nonblank central subject area: premium-flagship"),
             one("OK real live bitrate control computes a smaller bounded texture"),*reduced,
             one("OK both premium presets and bitrate changes preserve one live session and one settlement"),end,len(lines)-1])


def phase_pass(root,phase,files,version,*,aggregated=False):
    def path(name):return root/(aggregate_path(name,phase) if aggregated else name)
    log=text(path("RuntimeSmoke/"+phase+"-Player.log"))
    marker="STL_"+phase.upper()+"_PROBE_PASS"
    need(len(re.findall(r"(?m)^"+marker+r"(?:[ \t]|$)",log))==1 and failure(log) is None,
         phase+" complete actual Player log missing clean PASS")
    need(re.search(r"(?im)Initialize engine version:\s*6000\.7\.1f1",log) is not None and
         re.search(r"(?im)^\s*Renderer:\s*Microsoft Basic Render Driver",log) is not None and
         re.search(r"(?im)^\s*Version:\s*Direct3D\s+11",log) is not None,
         phase+" did not record actual Unity D3D11 WARP device")
    pngs=sorted(n for n in files if n.endswith(".png"))
    dimensions={PurePosixPath(n).name:valid_png(path(n)) for n in pngs}
    pictures=set(dimensions)
    def has(prefix):return any(n.startswith(prefix) for n in pictures)
    if phase=="apartment":
        need({"01-start-menu.png","02-career-entrance.png"}<=pictures,"Missing both actual apartment captures")
        c=read_json(path("RuntimeSmoke/apartment-evidence/capture.json"),1024*1024)
        need(c.get("status")=="captured" and c.get("playerVersion")==version and type(c.get("frames")) is list and len(c["frames"])==len(pictures) and set(c["frames"])==pictures and
             c.get("unity")=="6000.7.1f1" and c.get("softwareRendererReported") is True,"Actual apartment capture receipt mismatch")
    elif phase=="desktop":
        need({"arena-probe.png","public-program-test-chart.png","team-practice.png"}<=pictures and
             all(has(n) for n in ("studio-glass-","journal-glass-","match-hud-glass-","layout-")),
             "Incomplete actual desktop/arena/glass capture set")
        for resolution in ("1280x720","1920x1080"):
            for app in ("messenger","store"):
                for scale in (100,115,130):
                    matches=[(n,re.fullmatch(r"layout-request-"+resolution+r"-actual-([1-9][0-9]*)x([1-9][0-9]*)-"+str(scale)+"-"+app+r"\.png",n)) for n in pictures]
                    hits=[(name,m) for name,m in matches if m is not None]
                    need(len(hits)==1 and dimensions[hits[0][0]]==tuple(map(int,hits[0][1].groups())),
                         "Missing exact actual requested-resolution desktop layout capture")
                    if scale in (100,130):
                        glass=f"layout-{app}-{scale}pct-glass-{resolution}.png"
                        need(dimensions.get(glass)==tuple(map(int,resolution.split("x"))),"Missing actual requested physical glass capture")
        report=text(path("RuntimeSmoke/desktop-evidence/desktop-probe.txt"))
        need(re.search(r"(?m)^PASS [1-9][0-9]* checks\.\s*$",report) and not re.search(r"(?m)^FAIL\b",report),"Actual desktop report incomplete")
        if wants_game_quality(version):
            progress="RuntimeSmoke/desktop-evidence/desktop-progress.txt"
            need(progress in files,"Missing bound durable desktop progress evidence")
            check_installed_game_quality(report,text(path(progress)),dimensions)
    else:
        need(all(has(n) for n in ("dorm-entry-","comfort-entry-","physical-","focus-","presenter-webcam-primary-",
                                  "presenter-webcam-side-","presenter-webcam-free-")),"Incomplete actual housing/monitor/webcam capture set")
        for name,size in dimensions.items():
            match=re.search(r"-actual-([1-9][0-9]*)x([1-9][0-9]*)\.png$",name)
            if match:need(size==tuple(map(int,match.groups())),"Actual Player window PNG size mislabeled")
        report=text(path("RuntimeSmoke/player-evidence/player-probe.txt"))
        need(re.search(r"(?m)^STL_PLAYER_PROBE_PASS checks=[1-9][0-9]*\s*$",report) and failure(report) is None,
             "Actual player report incomplete")
        if wants_game_quality(version):check_premium_encoder_journey(report,log,dimensions)
    summary=text(path("RuntimeSmoke/smoke.txt"))
    line=f"{phase} PASS, {len(pngs)} actual Unity WARP PNG(s)."
    need(summary.splitlines().count(line)==1 and "FAIL:" not in summary and "SKIP:" not in summary,
         "Actual phase summary does not bind exact PNG count")
    return len(pngs)


def phase_record(i,input_hash,phase,outcome,root):
    files=file_table(root,lambda n:allowed_phase_file(n,phase))
    status="FAIL";png_count=0
    if outcome=="success":
        try:
            png_count=phase_pass(root,phase,files,i["version"])
            status="PASS"
        except (ValueError,OSError,KeyError,TypeError,AttributeError):
            pass
    elif outcome in ("skipped","cancelled"):status="NOT_RUN"
    return dict(schemaVersion=1,phase=phase,jobName=phase_job(phase),workflowRunId=i["workflowRunId"],workflowRunAttempt=i["workflowRunAttempt"],
                inputSha256=input_hash,status=status,probeOutcome=outcome,pngCount=png_count,files=files)


def checked_phase(root,phase,i,input_hash,record,*,aggregated=False,allow_failure=False):
    expected_keys={"schemaVersion","phase","jobName","workflowRunId","workflowRunAttempt","inputSha256","status","probeOutcome","pngCount","files"}
    need(type(record) is dict and set(record)==expected_keys and type(record["schemaVersion"]) is int and record["schemaVersion"]==1 and
         record["phase"]==phase and record["jobName"]==phase_job(phase) and positive(record["workflowRunId"]) and positive(record["workflowRunAttempt"]) and
         type(record["pngCount"]) is int and record["pngCount"]>=0 and record["workflowRunId"]==i["workflowRunId"] and
         record["workflowRunAttempt"]==i["workflowRunAttempt"] and record["inputSha256"]==input_hash,
         "Phase receipt does not bind exact source/archive/attempt")
    files=record["files"]
    if aggregated:
        actual=file_table(root,lambda n:allowed_phase_file(n,phase) and n!="RuntimeSmoke/smoke.txt" or n==summary_path(phase))
        if summary_path(phase) in actual:actual["RuntimeSmoke/smoke.txt"]=actual.pop(summary_path(phase))
    else:
        actual=file_table(root,lambda n:allowed_phase_file(n,phase))
    need(type(files) is dict and files==actual,"Actual phase log/PNG/report bytes differ")
    if record["status"]=="PASS":
        need(record["probeOutcome"]=="success" and phase_pass(root,phase,files,i["version"],aggregated=aggregated)==record["pngCount"],
             "Phase pass receipt invalid")
    else:
        need(allow_failure and record["status"] in ("FAIL","NOT_RUN") and record["pngCount"]==0,"Phase failed, absent or skipped")
    return record


def boot_pass(root,i,files):
    log=text(root/"RuntimeSmoke/Player.log");summary=text(root/"RuntimeSmoke/smoke.txt")
    need(not re.search(r"(?i)(Failed to initialize graphics|Failed to initialize D3D11|Failed to create a graphics device|HDRP is not supported|Could not create device|FATAL ERROR)",log),"Ordinary boot has a real fatal graphics/shutdown error")
    need(f"Source: {i['sourceCommit']}" in summary.splitlines() and
         "Runtime stayed alive after Unity 6000.7.1 actual D3D11 renderer and scene-load initialization on Windows WARP." in summary.splitlines()
         and "FAIL:" not in summary and failure(log) is None,"Ordinary shipping boot log incomplete or failed")
    need(re.search(r"(?im)Initialize engine version:\s*6000\.7\.1f1",log) is not None and
         re.search(r"(?im)^\s*Renderer:\s*Microsoft Basic Render Driver",log) is not None and
         re.search(r"(?im)^\s*Version:\s*Direct3D\s+11",log) is not None,"Ordinary boot lacks actual software D3D11 device")
    if i["requireBootstrap"]:need("STL_BOOTSTRAP_READY" in log,"Ordinary Player bootstrap absent")
    if "RuntimeSmoke/game-window.png" in files:valid_png(root/"RuntimeSmoke/game-window.png")


def boot_record(i,input_hash,outcome,root):
    files=file_table(root,allowed_boot_file);passed=False
    if outcome=="success":
        try:boot_pass(root,i,files);passed=True
        except (ValueError,OSError,KeyError):pass
    return dict(schemaVersion=1,route="release-boot",inputSha256=input_hash,
        workflowRunId=i["workflowRunId"],workflowRunAttempt=i["workflowRunAttempt"],probeOutcome=outcome,passed=passed,files=files)


def checked_boot(root,i,input_hash,record):
    keyset={"schemaVersion","route","inputSha256","workflowRunId","workflowRunAttempt","probeOutcome","passed","files"}
    need(i["route"]=="release-boot" and type(record) is dict and set(record)==keyset and type(record["schemaVersion"]) is int and
         record["schemaVersion"]==1 and record["route"]=="release-boot" and record["inputSha256"]==input_hash and
         record["workflowRunId"]==i["workflowRunId"] and record["workflowRunAttempt"]==i["workflowRunAttempt"] and
         record["probeOutcome"]=="success" and record["passed"] is True,"Not exact successful ordinary shipping boot record")
    files=file_table(root,allowed_boot_file);need(files==record["files"],"Shipping WARP log/PNG bytes changed")
    boot_pass(root,i,files)


def allowed_aggregate_file(name):
    return name in (INPUT_NAME,RUNTIME_NAME,MATRIX_NAME,"RuntimeSmoke/smoke.txt") or any(
        name in (phase_receipt_path(p),phase_input_path(p),phase_runtime_path(p),summary_path(p)) or allowed_phase_file(name,p) for p in PHASES)


def allowed_shipping_artifact(name):
    return name in (INPUT_NAME,RUNTIME_NAME,BOOT_NAME) or allowed_boot_file(name)


def checked_matrix(root,i,input_hash,proof,jobs,phase_artifacts):
    keys={"schemaVersion","route","inputSha256","workflowRunId","workflowRunAttempt","sourceCommit","archiveSha256","matrixResult","passed","phases","files"}
    need(i["route"]=="development-matrix" and type(proof) is dict and set(proof)==keys and type(proof["schemaVersion"]) is int and
         proof["schemaVersion"]==1 and proof["route"]=="development-matrix" and proof["inputSha256"]==input_hash and
         proof["workflowRunId"]==i["workflowRunId"] and proof["workflowRunAttempt"]==i["workflowRunAttempt"] and
         proof["sourceCommit"]==i["sourceCommit"] and proof["archiveSha256"]==i["archiveSha256"] and
         proof["matrixResult"]=="success" and proof["passed"] is True,"Not a passing exact complete Development matrix")
    need(type(proof["phases"]) is list and len(proof["phases"])==3 and set(phase_artifacts)==set(PHASES),"Missing/extra Development phases")
    need(not any(j.get("name")=="smoke" and j.get("conclusion")=="success" for j in jobs),"Ordinary boot cannot substitute Development proof")
    prepare_id=actual_job(jobs,"prepare",PREP_STEPS)
    aggregate_id=actual_job(jobs,"consolidate-development",(CONSOLIDATE_STEP,CONSOLIDATE_UPLOAD))
    need(prepare_id!=aggregate_id,"Native workflow jobs must be distinct")
    actual=file_table(root,lambda n:allowed_aggregate_file(n) and n not in (INPUT_NAME,RUNTIME_NAME,MATRIX_NAME))
    need(actual==proof["files"],"Consolidated actual evidence files changed")
    seen_jobs={prepare_id,aggregate_id};seen_artifacts=set()
    for phase,row in zip(PHASES,proof["phases"]):
        keys={"phase","status","jobId","artifactId","artifactSha256","phaseReceiptSha256","pngCount"}
        need(type(row) is dict and set(row)==keys and row["phase"]==phase and row["status"]=="PASS" and
             positive(row["jobId"]) and positive(row["artifactId"]) and digest(row["artifactSha256"]) and is_hex(row["phaseReceiptSha256"]) and
             type(row["pngCount"]) is int and row["pngCount"]>0,"Invalid/missing actual phase binding")
        job_id=actual_job(jobs,phase_job(phase),(PHASE_STEP,PHASE_STAMP,PHASE_UPLOAD))
        artifact=phase_artifacts[phase]
        need(row["jobId"]==job_id and row["artifactId"]==artifact.get("id") and row["artifactSha256"]==artifact.get("digest") and
             row["jobId"] not in seen_jobs and row["artifactId"] not in seen_artifacts,"Mixed or duplicate native phase/job/artifact")
        seen_jobs.add(row["jobId"]);seen_artifacts.add(row["artifactId"])
        # Keep the original phase's source stamp alongside even failed logs.
        need(sha(root/phase_input_path(phase))==input_hash and read_json(root/phase_input_path(phase))==i and
             read_json(root/phase_runtime_path(phase))==runtime_receipt(i),"Original phase stamp differs from pinned input")
        receipt=root/phase_receipt_path(phase)
        need(sha(receipt)==row["phaseReceiptSha256"],"Independent actual phase receipt digest differs")
        phase_proof=checked_phase(root,phase,i,input_hash,read_json(receipt,1024*1024),aggregated=True)
        need(phase_proof["pngCount"]==row["pngCount"],"Consolidated PNG total is not the real native phase total")


def checked_shipping_jobs(jobs):
    prepare_id=actual_job(jobs,"prepare",PREP_STEPS)
    boot_id=actual_job(jobs,"smoke",(SHIPPING_STEP,SHIPPING_STAMP,SHIPPING_UPLOAD))
    need(prepare_id!=boot_id,"Ordinary preparation and real Player boot jobs must be distinct")
    need(not any(j.get("name")==phase_job(phase) and j.get("conclusion")=="success" for phase in PHASES for j in jobs),
         "Development phase cannot masquerade as ordinary shipping boot")
    need(not any(j.get("name")=="consolidate-development" and j.get("conclusion")=="success" for j in jobs),
         "Development aggregate cannot masquerade as ordinary shipping boot")
