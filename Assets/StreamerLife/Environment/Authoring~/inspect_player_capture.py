"""Read-only review of the two REAL runtime PNGs and capture.json. Never creates or alters an image.
Requires Python 3 + Pillow. The numbers are screening criteria, not proof of quality, hardware performance,
or provenance independent of the Unity probe that wrote the files."""
import argparse,json,sys
from pathlib import Path
from PIL import Image,ImageChops
FRAMES=("01-start-menu.png","02-career-entrance.png")
def stats(im):
    # Uniformly resample to approximately one sample per 8–16 pixels, not one fixed 32×18 lattice.
    # BOX preserves large fault regions even if the material happens to miss a sample location.
    sampled=im.convert("RGB").resize((192,108),Image.Resampling.BOX)
    pixels=list(sampled.getdata());n=len(pixels);l=sorted((54*r+183*g+19*b)/256 for r,g,b in pixels)
    pink=sum(r>208 and g<36 and b>208 and abs(r-b)<43 for r,g,b in pixels)/n
    palette=len({((r>>4)<<8)|((g>>4)<<4)|(b>>4) for r,g,b in pixels})
    return {"size":list(im.size),"dark_fraction":round(sum(v<3 for v in l)/n,5),"missing_shader_pink_fraction":round(pink,5),
            "luma_p05":round(l[round((n-1)*.05)],2),"luma_p50":round(l[(n-1)//2],2),
            "luma_p95":round(l[round((n-1)*.95)],2),"coarse_colors":palette},sampled
def check_metrics(s,name):
    problems=[]
    if min(s["size"])<180:problems.append("unusably small")
    if s["dark_fraction"]>.985:problems.append("mostly black")
    if s["missing_shader_pink_fraction"]>.006:problems.append("missing-shader magenta covers >0.6%")
    if s["coarse_colors"]<7:problems.append("unexpectedly few quantized colors")
    if s["luma_p95"]-s["luma_p05"]<5:problems.append("almost uniform central luma range")
    if problems:raise ValueError(name+": "+", ".join(problems))
def changed(a,b):
    # Menu and normal walking are separate live presentations in this MVP. Identical frames mean
    # a repeated/stale backbuffer even if both files contain individually plausible pixels.
    diff=ImageChops.difference(a,b)
    return sum(max(c)>12 for c in diff.getdata())/(diff.width*diff.height)
def audit(path,log=None):
    r=json.loads((path/"capture.json").read_text(encoding="utf-8-sig"))
    if r.get("status")=="skipped":
        print("SKIP (not a passing result):",r.get("reason"));return 2
    if r.get("status")!="captured" or r.get("frames")!=list(FRAMES):raise ValueError("Missing complete two-frame Unity receipt")
    if "HDRenderPipelineAsset" not in str(r.get("pipeline","")) or r.get("graphicsApi") in (None,"Null",""):raise ValueError("Missing actual HDRP graphics context")
    if log is not None and "STL_APARTMENT_PROBE_PASS" not in log.read_text(encoding="utf-8",errors="replace"):raise ValueError("Player.log lacks explicit PASS marker")
    print("Unity",r.get("unity"),"|",r.get("graphicsApi"),"|",r.get("device"),"| software:",bool(r.get("softwareRendererReported")))
    images=[]
    for name in FRAMES:
        with Image.open(path/name) as image:
            if image.format!="PNG" or image.size!=(r.get("width"),r.get("height")):raise ValueError(name+": receipt/dimensions/format mismatch")
            metrics,sample=stats(image)
        print(name,json.dumps(metrics,ensure_ascii=False));check_metrics(metrics,name);images.append(sample)
    delta=changed(*images)
    if delta<.009:raise ValueError("Stale or repeated backbuffer: <0.9% of review pixels changed by >12 levels")
    print("PASS screening; changed fraction %.3f. Inspect both original PNGs at full size; this is not visual sign-off."%delta)
    return 0
if __name__=="__main__":
    p=argparse.ArgumentParser(description=__doc__);p.add_argument("isolated_directory",type=Path);p.add_argument("--player-log",type=Path);args=p.parse_args()
    try:sys.exit(audit(args.isolated_directory,args.player_log))
    except (OSError,ValueError,TypeError) as e:print("FAIL:",e,file=sys.stderr);sys.exit(1)
