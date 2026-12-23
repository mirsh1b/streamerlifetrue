"""Compatibility entry point; all comparisons share the same direct pixel-paste composition."""
import sys
from compare_room_finishes import compare
compare('wall',*sys.argv[1:4])
