import tempfile
import unittest
from pathlib import Path
from verify_player_exceptions import failure, main

class PlayerLogChecks(unittest.TestCase):
    def test_late_exception_after_positive_marker_fails(self):
        self.assertEqual(failure("STL_APARTMENT_PROBE_PASS\nNullReferenceException: scene was destroyed\n"),"NullReferenceException")
    def test_namespaced_exception_and_invalid_marker_fail(self):
        self.assertEqual(failure("System.InvalidOperationException: bad\n"),"System.InvalidOperationException")
        self.assertEqual(failure("STL_PLAYER_PROBE_FAIL checks=21\n"),"STL_PLAYER_PROBE_FAIL")
        self.assertEqual(failure("STL_DESKTOP_PROBE_SKIP\n"),"STL_DESKTOP_PROBE_SKIP")
    def test_does_not_reject_incidental_words_or_stack_method(self):
        self.assertIsNone(failure("Marker STL_APARTMENT_PROBE_FAIL is a constant\n  at Unity.ThrowNullReferenceException ()\nSTL_APARTMENT_PROBE_PASS\n"))
    def test_absent_empty_good_and_bad_files(self):
        with tempfile.TemporaryDirectory() as td:
            p=Path(td)/"Player.log"
            self.assertEqual(main([str(p)]),2)
            p.write_text("",encoding="utf-8")
            self.assertEqual(main([str(p)]),2)
            p.write_text("STL_APARTMENT_PROBE_PASS\n",encoding="utf-8-sig")
            self.assertEqual(main([str(p)]),0)
            p.write_text("STL_APARTMENT_PROBE_PASS\nMissingReferenceException: destroyed object",encoding="utf-8-sig")
            self.assertEqual(main([str(p)]),1)

if __name__=="__main__":
    unittest.main()
