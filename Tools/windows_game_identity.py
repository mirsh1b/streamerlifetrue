"""Verify new native Win32 build identity attestation; never manufacture one in packaging."""
from pathlib import PurePosixPath
import re

RECORD="StreamerLifeTrue_Data/streamer-windows-identity-v1.txt"
APP_INFO="StreamerLifeTrue_Data/app.info"
APP_BYTES=b"Streamer Life\nStreamer Life"
VERSION=re.compile(r"(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)(?:-([0-9A-Za-z.-]+))?", re.ASCII)


def required(version):
    match=VERSION.fullmatch(version) if isinstance(version,str) else None
    if match is None:
        raise ValueError("Expected exact game version for native identity")
    core=tuple(int(match.group(i)) for i in (1,2,3))
    # Released 0.1.0--0.1.2 and actual 0.1.3-rc.1/rc.2 diagnostic artifacts
    # predate the generated Windows record. Read them, but never synthesize
    # the new claim into them; ordinary 0.1.3 and subsequent candidates need it.
    return core>(0,1,3) or core==(0,1,3) and match.group(4) not in ("rc.1","rc.2")


def expected_bytes(version, build_kind):
    # This is a verifier's exact expected literal, not a build attestation writer.
    if VERSION.fullmatch(version) is None or build_kind not in ("development","release"):
        raise ValueError("Invalid identity version/build kind")
    return ("STL_WINDOWS_IDENTITY_V1\n"
            "company=Streamer Life\nproduct=Streamer Life\n"
            "configuredIdentifier=com.streamerlifetrue.game\n"
            f"version={version}\nexecutable=StreamerLifeTrue.exe\n"
            "data=StreamerLifeTrue_Data\nplatform=StandaloneWindows64\n"
            f"buildKind={'Development' if build_kind=='development' else 'Release'}\n").encode("ascii")


def validate(names, read_file, version, build_kind, *, require_identity=False):
    names=list(names)
    matches=[name for name in names if PurePosixPath(name.rstrip("/")).name.casefold()==PurePosixPath(RECORD).name.casefold()]
    if not matches:
        if require_identity or required(version):
            raise ValueError("Missing actual Unity-generated Windows identity record")
        return False
    if matches != [RECORD]:
        raise ValueError("Windows identity record must be the unique exact data-relative file")
    want=expected_bytes(version,build_kind)
    if read_file(RECORD,len(want))!=want:
        raise ValueError("Actual generated Windows identity does not bind company/product, configured ID, version, executable, target and build kind")
    if APP_INFO not in names or read_file(APP_INFO,len(APP_BYTES)+1).replace(b"\r\n",b"\n")!=APP_BYTES:
        raise ValueError("Actual Unity-generated app.info differs from renamed Windows identity")
    return True
