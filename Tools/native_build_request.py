"""Interpret a deliberate trusted Windows build request. No network or credentials."""
import argparse
import json
import os
import re
from pathlib import Path
VERSION = re.compile(r"(?:0|[1-9]\d*)\.(?:0|[1-9]\d*)\.(?:0|[1-9]\d*)(?:-[0-9A-Za-z.-]+)?", re.ASCII)
def resolved(event, request, dispatch_version="", dispatch_development=""):
    if event == "push":
        data = json.loads(request)
        if not isinstance(data, dict) or set(data) != {"version", "kind"}:
            raise ValueError("Build request must contain exactly version and kind")
        version, kind = data["version"], data["kind"]
    elif event == "workflow_dispatch":
        if dispatch_development not in ("true", "false", ""):
            raise ValueError("Bad dispatch development flag")
        version, kind = dispatch_version, ("development" if dispatch_development == "true" else "shipping")
    else:
        raise ValueError("Unexpected event for licensed build")
    if not isinstance(version, str) or len(version) > 40 or not VERSION.fullmatch(version):
        raise ValueError("Invalid candidate version")
    if kind not in ("development", "shipping"):
        raise ValueError("Only development or shipping is supported")
    dev = kind == "development"
    return dict(version=version, development=("true" if dev else "false"),
                parameter=("-streamerDevelopment" if dev else ""), packaging=("--development" if dev else ""))
def selftest():
    for kind, switch in (("development", True), ("shipping", False)):
        d=resolved("push",json.dumps(dict(version="0.1.2",kind=kind)))
        assert (d["packaging"] == "--development") == switch
        assert d == resolved("workflow_dispatch","","0.1.2",str(switch).lower())
    for req in ('{}','null','{"version":"1.0.0","kind":"ship"}','{"version":"1.0.0","kind":"development","other":"x"}',
                '{"version":"1.2.3\\nnew=bad","kind":"shipping"}','{"version":1,"kind":"shipping"}','{"version":"00.1.2","kind":"shipping"}'):
        try: resolved("push",req)
        except ValueError: pass
        else: raise AssertionError(req)
    try: resolved("pull_request",'{"version":"1.2.3","kind":"shipping"}')
    except ValueError: pass
    else: raise AssertionError("Untrusted trigger accepted")
    print("PASS strict trusted build request, versions, profiles, dispatch parity and rejected values.")
if __name__ == "__main__":
    p=argparse.ArgumentParser();p.add_argument("--selftest",action="store_true");args=p.parse_args()
    if args.selftest: selftest()
    else:
        event=os.environ["GITHUB_EVENT_NAME"]
        request=Path(".github/release-requests/windows-player.json").read_text(encoding="utf-8") if event=="push" else ""
        output=resolved(event,request,os.getenv("DISPATCH_VERSION",""),os.getenv("DISPATCH_DEVELOPMENT",""))
        with open(os.environ["GITHUB_OUTPUT"],"a",encoding="utf-8") as f:
            for name,value in output.items(): print(f"{name}={value}",file=f)
