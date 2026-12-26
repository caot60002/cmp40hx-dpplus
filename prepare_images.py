"""Prepare the two verified software overrides from a local V19 image."""

import argparse
import hashlib
from pathlib import Path

V19_SHA256 = "dfe7ed94af32ba160c79ca43cbbfd66d9cb77dbb5741d1772b27299b0f838e84"
DPPLUS_SHA256 = "8664544fdca8c0f7212a1a8a8cbef1bbb3e93b5a46b99ae410ea3ca595e6e4d9"
SEGMENTS = (0, 62464, 132096, 178688, 320000, 327168)

# The J1 TMDS entry and drive settings from the CMP40HX One DP++ profile.
# The last segment byte is recalculated below.
PATCHES = (
    (0x53EF, "620f000220006204"),
    (0x5929, "33"),
    (0x594A, "33"),
    (0x5968, "3f3f3f33"),
    (0x5975, "0a0a0a00"),
    (0x5989, "3f3f3f33"),
    (0x5996, "0a0a0a00"),
    (0x59B7, "20"),
)


def make_dpplus(v19: bytes) -> bytes:
    if len(v19) != SEGMENTS[-1] or hashlib.sha256(v19).hexdigest() != V19_SHA256:
        raise ValueError("Cần V19.bin gốc của Cyridd 3.2.0 cho ASUS CG161P REV. 2.00.")
    image = bytearray(v19)
    for offset, hex_data in PATCHES:
        data = bytes.fromhex(hex_data)
        image[offset:offset + len(data)] = data
    start, end = SEGMENTS[:2]
    image[end - 1] = (-sum(image[start:end - 1])) % 256
    for start, end in zip(SEGMENTS, SEGMENTS[1:]):
        if sum(image[start:end]) % 256:
            raise ValueError("Sai checksum của một phân đoạn V19 DP++.")
    if hashlib.sha256(image).hexdigest() != DPPLUS_SHA256:
        raise ValueError("V19 DP++ khác bản tham chiếu.")
    return bytes(image)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("v19", type=Path)
    args = parser.parse_args()
    try:
        original = args.v19.read_bytes()
        modified = make_dpplus(original)
    except (ValueError, OSError) as exc:
        parser.error(str(exc))
    folder = Path(__file__).resolve().parent / "obj" / "profiles"
    folder.mkdir(parents=True, exist_ok=True)
    (folder / "V19.bin").write_bytes(original)
    (folder / "V19_DPPLUS.bin").write_bytes(modified)
