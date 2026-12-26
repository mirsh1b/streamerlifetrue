"""Synthetic request/pair guard tests: no launcher, game, native input or release execution."""
from pathlib import Path
import os,tempfile
import unittest
from unittest.mock import patch
import launcher_save_choice_evidence as seam

class SeamGuards(unittest.TestCase):
    def req(self,version="0.1.3"):
        return dict(schemaVersion=1,action="verify-only",version=version,shippingBuildRun=100,shippingWarpRun=200,
                    sourceCommit="a"*40,archiveSha256="b"*64)
    def test_exact_deliberate_shipping_request(self):
        r=self.req();self.assertEqual(seam.request(r),r);self.assertEqual(seam.request(self.req("0.1.4")),self.req("0.1.4"))
        for changed in (dict(action="publish"),dict(version="0.1.3-rc.3"),dict(version="0.1.4-rc.1"),dict(version="0.1.5"),dict(shippingBuildRun=True),
                        dict(shippingWarpRun=100),dict(sourceCommit="latest"),dict(archiveSha256="invalid"),dict(extra=True)):
            with self.assertRaises(ValueError):seam.request({**r,**changed})
    def test_not_an_unmarked_development_or_other_archive(self):
        r=self.req()
        m=dict(version="0.1.3",buildKind="release",portableSave=True,sha256=r["archiveSha256"])
        with patch.object(seam,"verify",return_value=m):
            self.assertEqual(seam.verify_shipping(Path("synthetic"),r),m)
        for changed in (dict(version="0.1.2"),dict(buildKind="development"),dict(portableSave=False),dict(sha256="c"*64)):
            with patch.object(seam,"verify",return_value={**m,**changed}):
                with self.assertRaises(ValueError):seam.verify_shipping(Path("synthetic"),r)
    def test_exact_already_published_launcher(self):
        m=dict(version=seam.LVER,sha256=seam.LHASH,sizeBytes=211012)
        with patch.object(seam,"verify",return_value=m):
            seam.verify_launcher(Path("synthetic"))
        for changed in (dict(version="1.2.0"),dict(sha256="c"*64),dict(sizeBytes=211011)):
            with patch.object(seam,"verify",return_value={**m,**changed}):
                with self.assertRaises(ValueError):seam.verify_launcher(Path("synthetic"))

    def test_exact_reviewed_fixture_snapshot_rejects_old_or_empty_pin_map(self):
        dev="0.1.3-rc.3"
        pins=seam.fixture_pins(dev)
        snap=dict(schemaVersion=1,repo=seam.native.REPO,workflowRunId=321,workflowRunAttempt=1,version="0.1.3",
                  shippingSource="a"*40,shippingTree="b"*40,shippingBuildRun=100,shippingBuildRunAttempt=2,
                  shippingWarpRun=200,shippingWarpRunAttempt=1,shippingArchiveSha256="c"*64,shippingArchiveSize=42,
                  shippingArtifactId=300,shippingArtifactSha256="sha256:"+"d"*64,launcherVersion=seam.LVER,
                  launcherSource=seam.LSOURCE,launcherArchiveSha256=seam.LHASH,launcherExeSha256=seam.LEXEHASH,
                  fixtureDevelopmentVersion=dev,fixtureBlobShas=pins,historicalFixture=seam.OLD,portableMarkerVerified=True)
        self.assertEqual(seam.validate_snapshot(snap,321,1),snap)
        for changes in (dict(fixtureBlobShas={}),dict(fixtureBlobShas={**pins,"other":"a"*40}),
                        dict(fixtureDevelopmentVersion=seam.native.VERSION),dict(shippingBuildRunAttempt=True),
                        dict(shippingWarpRunAttempt=0),dict(shippingWarpRun=100),dict(shippingArchiveSize=False),
                        dict(shippingArtifactSha256="bad"),dict(portableMarkerVerified=False),dict(extra=True)):
            with self.assertRaises(ValueError):seam.validate_snapshot({**snap,**changes},321,1)
        # RC4 has the reviewed corrected helper; an RC3 wrapper cannot be silently relabelled.
        rc4="0.1.3-rc.4"
        self.assertIn(rc4,seam.native.SUPPORTED_VERSIONS)
        fresh=seam.fixture_pins(rc4)
        self.assertNotEqual(pins,fresh)
        self.assertEqual(fresh["Tools/prepare_native_brand_fixture.py"],"9397cfb13240f6bb5571b5e94006ab53ffc4ed9a")
        self.assertEqual(seam.fixture_pins("0.1.3-rc.5"),fresh)
        self.assertEqual(seam.fixture_pins("0.1.4-rc.1"),{**fresh,**seam.EXISTING_V6_FIXTURE_PINS})
        with self.assertRaises(ValueError):seam.validate_snapshot({**snap,"fixtureDevelopmentVersion":rc4},321,1)
        self.assertEqual(seam.validate_snapshot({**snap,"fixtureDevelopmentVersion":rc4,"fixtureBlobShas":fresh},321,1)["fixtureBlobShas"],fresh)

    def invoke_prepare(self,*,failed=False,version="0.1.3"):
        req=self.req(version);dev="0.1.3-rc.5" if version=="0.1.3" else "0.1.4-rc.1";pins=seam.fixture_pins(dev)
        tree="e"*40
        def command(*args,**kwargs):
            self.assertEqual(args[0],"git");self.assertEqual(args[1],"rev-parse")
            if args[2]==req["sourceCommit"]+"^{tree}":return tree
            prefix=req["sourceCommit"]+":"
            self.assertTrue(args[2].startswith(prefix));return pins[args[2][len(prefix):]]
        with tempfile.TemporaryDirectory() as tmp:
            root=Path(tmp);output=root/"output";target=root/"input"
            with patch.dict(os.environ,{"GITHUB_EVENT_NAME":"push","GITHUB_OUTPUT":str(output)},clear=True), \
                 patch.object(seam.native,"current_run",return_value=(321,1)),patch.object(seam.native,"read_json",return_value=req), \
                 patch.object(seam.native,"command",side_effect=command),patch.object(seam.subprocess,"run"), \
                 patch.object(seam.qualified,"authorized",return_value=True), \
                 patch.object(seam.qualified,"record_at",return_value={"developmentVersion":dev}), \
                 patch.object(seam.qualified,"validate_record"),patch.object(seam,"download_launcher") as download, \
                 patch.object(seam.shipping,"prepare_shipping_pair",
                              return_value=({"sha256":req["archiveSha256"],"sizeBytes":42,"portableSave":True},
                                            {"id":300,"digest":"sha256:"+"d"*64},
                                            {"buildRunAttempt":2,"workflowRunAttempt":1}),
                              side_effect=ValueError("missing release-boot route") if failed else None) as shared:
                if failed:
                    with self.assertRaises(ValueError):seam.prepare(target)
                    download.assert_not_called()
                    self.assertFalse((target/seam.INPUT).exists());self.assertFalse(output.exists())
                else:
                    seam.prepare(target)
                    download.assert_called_once_with(target/"LauncherPair")
                    self.assertIn(req["sourceCommit"],output.read_text())
                    self.assertIn('scenarios=["yes","cancel","no","existing"]' if version=="0.1.4" else 'scenarios=["yes","cancel","no"]',output.read_text())
                    # read_json is mocked only during prepare; inspect actual JSON after.
                shared.assert_called_once_with(req["sourceCommit"],version,req["archiveSha256"],100,200,target/"GamePair",expect_portable=True)
            if not failed:
                snap=seam.native.read_json(target/seam.INPUT)
                self.assertEqual(snap["version"],version);self.assertEqual(snap["fixtureDevelopmentVersion"],dev);self.assertEqual(snap["fixtureBlobShas"],pins)
                self.assertEqual(snap["shippingBuildRunAttempt"],2);self.assertEqual(snap["shippingWarpRunAttempt"],1)

    def test_actual_seam_prepare_depends_on_shared_ordinary_pair_and_rc5_source_pins(self):
        self.invoke_prepare()
    def test_actual_seam_prepare_never_emits_snapshot_when_shared_route_rejected(self):
        self.invoke_prepare(failed=True)

    def test_v14_request_and_exact_marked_pair_do_not_relabel_v13(self):
        r=self.req("0.1.4")
        m=dict(version="0.1.4",buildKind="release",portableSave=True,sha256=r["archiveSha256"])
        with patch.object(seam,"verify",return_value=m):
            self.assertEqual(seam.verify_shipping(Path("synthetic"),r),m)
            with self.assertRaises(ValueError):seam.verify_shipping(Path("synthetic"),self.req("0.1.3"))
        self.invoke_prepare(version="0.1.4")
        self.invoke_prepare(version="0.1.4",failed=True)

    def test_v14_snapshot_rejects_v13_even_equal_fixture_hashes(self):
        old="0.1.3-rc.5";new="0.1.4-rc.1";pins=seam.fixture_pins(new)
        self.assertEqual({p:pins[p] for p in seam.FIXTURE_PATHS},seam.fixture_pins(old))
        self.assertEqual({p:pins[p] for p in seam.EXISTING_V6_FIXTURE_PINS},seam.EXISTING_V6_FIXTURE_PINS)
        snap=dict(schemaVersion=1,repo=seam.native.REPO,workflowRunId=321,workflowRunAttempt=1,version="0.1.4",
                  shippingSource="a"*40,shippingTree="b"*40,shippingBuildRun=100,shippingBuildRunAttempt=2,
                  shippingWarpRun=200,shippingWarpRunAttempt=1,shippingArchiveSha256="c"*64,shippingArchiveSize=42,
                  shippingArtifactId=300,shippingArtifactSha256="sha256:"+"d"*64,launcherVersion=seam.LVER,
                  launcherSource=seam.LSOURCE,launcherArchiveSha256=seam.LHASH,launcherExeSha256=seam.LEXEHASH,
                  fixtureDevelopmentVersion=new,fixtureBlobShas=pins,historicalFixture=seam.OLD,portableMarkerVerified=True)
        self.assertEqual(seam.validate_snapshot(snap,321,1),snap)
        for changed in (dict(fixtureDevelopmentVersion=old),dict(version="0.1.3"),dict(version="0.1.5")):
            with self.assertRaises(ValueError):seam.validate_snapshot({**snap,**changed},321,1)

if __name__=="__main__":
    print("Synthetic shipping seam input guards only; no actual native processes started.",flush=True)
    unittest.main()
