import copy, tempfile, unittest
from pathlib import Path
from publish_game_delta import signature, diff_plan, versions, BASE, OPTIONAL
from release_asset_plan import plan

H="sha256:"+"7"*64
def asset(n,i=1):return dict(name=n,id=i,size=30,digest=H,state="uploaded")
def release():return dict(tag_name="game-0.1.1",id=123,draft=False,prerelease=False,assets=[asset(n,i) for i,n in enumerate(BASE,1)])
class DeltaTests(unittest.TestCase):
    def test_versions(self):
        versions("0.1.0","0.1.1")
        for b,t in [("0.1.0","0.1.0"),("0.2.0","0.1.0"),("v0.1.0","0.1.0"),("00.1.0","0.1.0"),("0.1.0","1.0.0\n--help")]:
            with self.subTest(b=b,t=t),self.assertRaises(ValueError):versions(b,t)
    def test_pinning(self):
        r=release();g=dict(type="commit",sha="a"*40);sig=signature(r["tag_name"],r,g)
        self.assertEqual(sig["assets"][BASE[0]],[1,30,H])
        r["assets"][0]["id"]=55
        self.assertNotEqual(signature(r["tag_name"],r,g),sig)
        for change in [dict(draft=True),dict(prerelease=True),dict(tag_name="launcher-1.2.0"),dict(assets=[asset(BASE[0])]),dict(assets=[*r["assets"],asset("other.exe")]),dict(assets=[*r["assets"],r["assets"][0]])]:
            with self.subTest(change=change),self.assertRaises(ValueError):signature("game-0.1.1",dict(r,**change),g)
    def test_upload(self):
        files={n:[30,H] for n in OPTIONAL};r=release()
        self.assertEqual(diff_plan(r,files),list(OPTIONAL))
        for i,n in enumerate(OPTIONAL):
            r["assets"].append(asset(n))
            self.assertEqual(diff_plan(r,files),list(OPTIONAL[i+1:]))
        self.assertEqual(diff_plan(dict(r,immutable=True),files),[])
        with self.assertRaises(ValueError):diff_plan(dict(release(),immutable=True),files)
        for change in [dict(size=31),dict(digest="sha256:"+"9"*64),dict(state="starter")]:
            broken=copy.deepcopy(r);broken["assets"][-1].update(change)
            with self.assertRaises(ValueError):diff_plan(broken,files)
    def test_full_pair_retry_ignores_only_known_optional(self):
        import hashlib
        with tempfile.TemporaryDirectory() as d:
            p=Path(d);r=release()
            for a in r["assets"]:
                (p/a["name"]).write_bytes(b"abc");a["size"]=3;a["digest"]="sha256:"+hashlib.sha256(b"abc").hexdigest()
            r["assets"]+=[asset(n) for n in OPTIONAL]
            self.assertEqual(plan(p,r,r["tag_name"]),[])
            with self.assertRaises(ValueError):plan(p,dict(r,assets=r["assets"][1:]),r["tag_name"])
            with self.assertRaises(ValueError):plan(p,dict(r,assets=r["assets"]+[asset("other.txt")]),r["tag_name"])
if __name__=="__main__":unittest.main()
