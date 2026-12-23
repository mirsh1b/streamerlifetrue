"""Compatibility entry point for the floor/ceiling comparison."""
import sys
from compare_room_finishes import compare
compare('surfaces',*sys.argv[1:4])
