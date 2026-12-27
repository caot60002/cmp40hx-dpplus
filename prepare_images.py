"""Prepare the two verified software overrides from a local V19 image."""

import argparse
import hashlib
from pathlib import Path

DPPLUS_HASHES = {
    "dfe7ed94af32ba160c79ca43cbbfd66d9cb77dbb5741d1772b27299b0f838e84":
        "8664544fdca8c0f7212a1a8a8cbef1bbb3e93b5a46b99ae410ea3ca595e6e4d9",
    "b295b4acd7bfca82d3da5f86e55f896d4733e609009b1d0aa371d856c5355aec":
        "468425115652b02dbedd3ffeee053b74351da4e2fd4f9ec3e709f058946e2ad7",
}
SEGMENTS = (0, 62464, 132096, 178688, 320000, 327168)

# Offset, original bytes and replacement bytes. Recompute the first ROM checksum separately.
PATCHES = Path(__file__).with_name("dpplus.patch")


def make_dpplus(v19: bytes) -> bytes:
    expected = DPPLUS_HASHES.get(hashlib.sha256(v19).hexdigest())
    if len(v19) != SEGMENTS[-1] or expected is None:
        raise ValueError("Cần V19 gốc đã xác minh cho ASUS CG161P REV. 2.00.")
    image = bytearray(v19)
    for line in PATCHES.read_text(encoding="ascii").splitlines():
        address, before, after = line.split()
        offset = int(address, 16)
        source, data = bytes.fromhex(before), bytes.fromhex(after)
        if len(data) != len(source) or image[offset:offset + len(source)] != source:
            raise ValueError(f"Sai dữ liệu tại 0x{address}.")
        image[offset:offset + len(data)] = data
    first_checksum = SEGMENTS[1] - 1
    image[first_checksum] = -sum(image[:first_checksum]) % 256
    for start, end in zip(SEGMENTS, SEGMENTS[1:]):
        if sum(image[start:end]) % 256:
            raise ValueError("Sai checksum của một phân đoạn V19 DP++.")
    if hashlib.sha256(image).hexdigest() != expected:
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
