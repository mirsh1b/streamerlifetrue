"""Inspect frozen, independent Unity Player PNGs; never synthesize a comparison frame.
Usage: python compare_native_arena.py prior/arena-probe.png [candidate/arena-probe.png]
Pair only the same station, camera pose and first-person capture (avoid monitor glass).
"""
from pathlib import Path
from PIL import Image
import numpy as np
import argparse, hashlib
BOXES = {
    "sky": (80, 60, 880, 115),
    "plaster": (90, 270, 165, 305),
    "floor": (270, 414, 480, 504),
    "cover": (240, 285, 300, 320),
    "sports_prop_neutral": (601, 336, 634, 371),
    "sports_prop_warm": (780, 462, 827, 493),
    "far_wall": (505, 242, 535, 251),
}
def inspect(path):
    data = path.read_bytes()
    with Image.open(path) as im:
        a = np.asarray(im.convert("RGB")).astype(float)
    if a.shape[:2] != (540, 960):
        raise ValueError(f"{path}: expected exact 960x540 camera output, not composite glass")
    y = a @ np.array([.2126, .7152, .0722])
    pink = (a[...,0] > 220) & (a[...,1] < 40) & (a[...,2] > 220)
    print(f"{path} SHA256 {hashlib.sha256(data).hexdigest()}")
    print("Luma p05/p25/p50/p75/p95:", np.round(np.percentile(y,[5,25,50,75,95]),2),
          "near-magenta percent:", round(100*pink.mean(),4))
    out = {"median": float(np.median(y)), "pink_pct":float(100*pink.mean())}
    for name,(x0,y0,x1,y1) in BOXES.items():
        p=a[y0:y1,x0:x1]; l=y[y0:y1,x0:x1]
        med=float(np.median(l)); high=float(100*np.any(p>=245,axis=-1).mean())
        print(name, "RGB", np.round(np.median(p.reshape(-1,3),axis=0),1),
              "luma p05/50/95", np.round(np.percentile(l,[5,50,95]),1),
              "one or more channels >=245:", round(high,2), "%")
        out[name]=med;out[name+"_highlight_pct"]=high
    return out
if __name__ == "__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("baseline",type=Path);parser.add_argument("candidate",type=Path,nargs="?")
    args=parser.parse_args()
    before=inspect(args.baseline)
    if args.candidate:
        after=inspect(args.candidate)
        print("Candidate-minus-baseline applied to exact same declared view:")
        for name in ("median","sky","floor","plaster","cover","far_wall","sports_prop_neutral_highlight_pct","sports_prop_warm_highlight_pct","pink_pct"):
            print(name,round(after[name]-before[name],2))
        goals={"global median within 107..172":107<=after["median"]<=172,
               "floor visible 85..164":85<=after["floor"]<=164,
               "far wall no longer near-white":95<=after["far_wall"]<205,
               "sports prop fewer high channels":after["sports_prop_neutral_highlight_pct"]<before["sports_prop_neutral_highlight_pct"],
               "no missing material":after["pink_pct"]<.1}
        print("Suggested visual QA targets (not autonomous release certification):")
        for k,v in goals.items():print("ok" if v else "review",k)
