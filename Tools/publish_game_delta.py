"""Append optional file-delta assets to an already-published, verified game release. No Unity seat."""
import argparse, hashlib, json, re, subprocess, tempfile
from pathlib import Path
from verify_release_pair import verify

REPO="mirsh1b/streamerlifetrue"
ZIP="StreamerLifeTrue-Windows-x64.zip"
MAN="streamerlifetrue-win-x64.json"
INDEX="streamerlifetrue-files-win-x64.json"
PATCH="StreamerLifeTrue-Windows-x64-patch.zip"
META="streamerlifetrue-patch-win-x64.json"
OPTIONAL=(PATCH,INDEX,META) # descriptor last; a partial upload is never advertised as complete
BASE=(ZIP,MAN)
VERSION=re.compile(r"(?:0|[1-9]\d{0,4})\.(?:0|[1-9]\d{0,4})\.(?:0|[1-9]\d{0,4})",re.ASCII)
HASH=re.compile(r"sha256:[a-f0-9]{64}",re.ASCII)
SOURCE=Path(__file__).resolve().parents[1]

def need(ok,msg):
    if not ok: raise ValueError(msg)

def cmd(*args):return subprocess.check_output(args,text=True)
def api(path):return json.loads(cmd("gh","api","repos/"+REPO+"/"+path))
def digest(path):
    with path.open("rb") as f:return "sha256:"+hashlib.file_digest(f,"sha256").hexdigest()

def versions(base,target):
    need(all(isinstance(x,str) and VERSION.fullmatch(x) for x in (base,target)),"Invalid version")
    need(tuple(map(int,base.split(".")))<tuple(map(int,target.split("."))),"Need an older base")

def snapshot(tag):
    r=api("releases/tags/"+tag)
    o=api("git/ref/tags/"+tag)["object"]
    if o["type"]=="tag":o=api("git/tags/"+o["sha"])["object"]
    return signature(tag,r,o),r

def signature(tag,r,o):
    need(o["type"]=="commit" and re.fullmatch(r"[a-f0-9]{40}",o["sha"]),"Invalid game source")
    need(r.get("tag_name")==tag and r.get("draft") is False and r.get("prerelease") is False,"Expected ordinary published release")
    assets={}
    for a in r["assets"]:
        n=a["name"]
        need(n in BASE+OPTIONAL and n not in assets,"Unknown or duplicate release asset")
        need(a.get("state")=="uploaded" and type(a.get("size")) is int and a["size"]>0 and HASH.fullmatch(a.get("digest") or ""),"Unverified GitHub asset")
        assets[n]=(a["id"],a["size"],a["digest"])
    need(all(n in assets for n in BASE),"Official ZIP and manifest must already exist")
    return dict(tag=tag,id=r["id"],commit=o["sha"],assets={n:list(assets[n]) for n in BASE})

def obtain(tag,path):
    bound,r=snapshot(tag);path.mkdir()
    subprocess.run(["gh","release","download",tag,"-R",REPO,"-D",str(path),"-p",ZIP,"-p",MAN],check=True)
    info=verify("game",path,bound["commit"])
    need("game-"+info["version"]==tag,"Tag/version mismatch")
    for n in BASE:
        need([ (path/n).stat().st_size,digest(path/n)]==bound["assets"][n][1:],"Published asset changed during download")
    return bound

def diff_plan(r,files):
    want=set(OPTIONAL)
    need(set(files)==want and all((type(size) is int and size>0 and HASH.fullmatch(h)) for size,h in files.values()),"Malformed verified patch receipt")
    present={}
    for a in r["assets"]:
        n=a["name"]
        if n not in want:continue
        need(n not in present and a.get("state")=="uploaded" and [a["size"],a["digest"]]==files[n],"Conflict: existing delta asset is not identical; never replace it")
        present[n]=True
    missing=[n for n in OPTIONAL if n not in present]
    need(not missing or r.get("immutable") is not True,"Release is locked: no assets were replaced. Publish optional assets before locking future releases.")
    return missing

def main():
    a=argparse.ArgumentParser(description=__doc__);a.add_argument("mode",choices=["prepare","upload"]);a.add_argument("base");a.add_argument("target");a.add_argument("output",type=Path);a.add_argument("--packer-project",type=Path,default=SOURCE/"Launcher/Packaging/PackageGameDelta.csproj");v=a.parse_args()
    versions(v.base,v.target);a_tag,b_tag="game-"+v.base,"game-"+v.target;out=v.output.resolve()
    if v.mode=="prepare":
        need(not out.exists(),"Need new output directory")
        with tempfile.TemporaryDirectory() as td:
            w=Path(td);a=obtain(a_tag,w/"base");b=obtain(b_tag,w/"target")
            args=[str(w/"base"/ZIP),str(w/"base"/MAN),str(w/"target"/ZIP),str(w/"target"/MAN),str(out)]
            subprocess.run(["dotnet","run","--project",str(v.packer_project.resolve()),"-c","Release","--",*args],check=True)
            names={p.name for p in out.iterdir()}
            if names=={INDEX}:
                (out/INDEX).unlink();(out/"no-savings.txt").write_text("Full release is smaller; publish no optional assets.\n");return
            need(names==set(OPTIONAL),"Invalid output file set")
            files={n:[(out/n).stat().st_size,digest(out/n)] for n in OPTIONAL}
            need(snapshot(a_tag)[0]==a and snapshot(b_tag)[0]==b,"Release inputs changed during verification")
            (out/"receipt.json").write_text(json.dumps(dict(base=a,target=b,files=files),sort_keys=True))
        return
    need(out.is_dir() and not out.is_symlink(),"Verified directory missing")
    if {p.name for p in out.iterdir()}=={"no-savings.txt"}:print("No beneficial delta; no release mutation.");return
    need({p.name for p in out.iterdir()}==set(OPTIONAL)|{"receipt.json"} and all(p.is_file() and not p.is_symlink() for p in out.iterdir()),"Unexpected staged assets")
    proof=json.loads((out/"receipt.json").read_text())
    need(proof["base"]["tag"]==a_tag and proof["target"]["tag"]==b_tag,"Wrong prepared release")
    files={n:[(out/n).stat().st_size,digest(out/n)] for n in OPTIONAL}
    need(files==proof["files"],"Artifact changed after round-trip verification")
    for attempt in range(4):
        a,_=snapshot(a_tag);b,r=snapshot(b_tag)
        need(a==proof["base"] and b==proof["target"],"The published source/tag/mandatory assets changed")
        missing=diff_plan(r,files)
        if not missing:print("Verified all three additional assets; original full release untouched.");return
        subprocess.run(["gh","release","upload",b_tag,str(out/missing[0]),"-R",REPO],check=True) # no clobber
    raise ValueError("GitHub did not confirm all delta assets")

if __name__=="__main__":main()
