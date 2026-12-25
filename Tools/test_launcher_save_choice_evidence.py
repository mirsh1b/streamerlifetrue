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

if __name__=="__main__":
    print("Synthetic shipping seam input guards only; no actual native processes started.",flush=True)
    unittest.main()
