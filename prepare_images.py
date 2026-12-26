"""Prepare the two verified software overrides from a local V19 image."""

import argparse
import hashlib
from pathlib import Path

V19_SHA256 = "dfe7ed94af32ba160c79ca43cbbfd66d9cb77dbb5741d1772b27299b0f838e84"
DPPLUS_SHA256 = "8664544fdca8c0f7212a1a8a8cbef1bbb3e93b5a46b99ae410ea3ca595e6e4d9"
SEGMENTS = (0, 62464, 132096, 178688, 320000, 327168)

# Offset, original bytes and replacement bytes, including the first ROM checksum.
PATCHES = Path(__file__).with_name("dpplus.patch")


def make_dpplus(v19: bytes) -> bytes:
    if len(v19) != SEGMENTS[-1] or hashlib.sha256(v19).hexdigest() != V19_SHA256:
        raise ValueError("Cần V19.bin gốc của Cyridd 3.2.0 cho ASUS CG161P REV. 2.00.")
    image = bytearray(v19)
    for line in PATCHES.read_text(encoding="ascii").splitlines():
        address, before, after = line.split()
        offset = int(address, 16)
        source, data = bytes.fromhex(before), bytes.fromhex(after)
        if len(data) != len(source) or image[offset:offset + len(source)] != source:
            raise ValueError(f"Sai dữ liệu tại 0x{address}.")
        image[offset:offset + len(data)] = data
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
