"""Synthetic request/pair guard tests: no launcher, game, native input or release execution."""
from pathlib import Path
import unittest
from unittest.mock import patch
import launcher_save_choice_evidence as seam

class SeamGuards(unittest.TestCase):
    def req(self):
        return dict(schemaVersion=1,action="verify-only",version="0.1.3",shippingBuildRun=100,shippingWarpRun=200,
                    sourceCommit="a"*40,archiveSha256="b"*64)
    def test_exact_deliberate_shipping_request(self):
        r=self.req();self.assertEqual(seam.request(r),r)
        for changed in (dict(action="publish"),dict(version="0.1.3-rc.3"),dict(shippingBuildRun=True),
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
        snap=dict(schemaVersion=1,repo=seam.native.REPO,workflowRunId=321,workflowRunAttempt=1,version=seam.VERSION,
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
        if rc4 in seam.native.SUPPORTED_VERSIONS:
            fresh=seam.fixture_pins(rc4)
            self.assertNotEqual(pins,fresh)
            with self.assertRaises(ValueError):seam.validate_snapshot({**snap,"fixtureDevelopmentVersion":rc4},321,1)
            self.assertEqual(seam.validate_snapshot({**snap,"fixtureDevelopmentVersion":rc4,"fixtureBlobShas":fresh},321,1)["fixtureBlobShas"],fresh)

if __name__=="__main__":
    print("Synthetic shipping seam input guards only; no actual native processes started.",flush=True)
    unittest.main()
