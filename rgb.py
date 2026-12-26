"""Read or select the RGB output range of the primary ASUS CMP 40HX display."""

import argparse
import ctypes as ct
import os
import time
from pathlib import Path
from typing import Optional

U32 = ct.c_uint32
U32_PTR = ct.POINTER(U32)
HANDLE = ct.c_void_p
GET, SET, IS_SUPPORTED = 1, 2, 3
FULL, LIMITED = 0, 1
RANGE_LABEL = {FULL: "Full 0–255", LIMITED: "Limited 16–235", 255: "Auto"}


class ColorData(ct.Structure):
    # NV_COLOR_DATA_V5 from NVIDIA's nvapi.h, with natural alignment.
    _fields_ = [
        ("version", U32), ("size", ct.c_uint16), ("cmd", ct.c_uint8),
        ("padding", ct.c_uint8), ("colorFormat", ct.c_uint8),
        ("colorimetry", ct.c_uint8), ("dynamicRange", ct.c_uint8),
        ("reserved", ct.c_uint8), ("bpc", U32), ("policy", U32), ("depth", U32),
    ]


def color_data(command: int, levels: int = FULL, policy: int = 0) -> ColorData:
    data = ColorData()
    data.size = ct.sizeof(data)
    data.version = (5 << 16) | data.size
    data.cmd = command
    data.colorFormat = 0  # RGB
    data.colorimetry = 0  # RGB
    data.dynamicRange = levels
    data.bpc = 2  # NV_BPC_8
    data.policy = policy
    return data


def require_success(operation: str, status: int) -> None:
    if status != 0:
        raise RuntimeError(f"{operation} trả về NVAPI {status}")


def primary_40hx(api) -> int:
    display = U32()
    get_primary = api(0x1E9D8A31, U32_PTR)
    require_success("GetGDIPrimaryDisplayId", get_primary(ct.byref(display)))
    gpu, output = HANDLE(), U32()
    get_gpu = api(0x112BA1A5, U32, ct.POINTER(HANDLE), U32_PTR)
    require_success("GetGpuAndOutputIdFromDisplayId", get_gpu(display, ct.byref(gpu), ct.byref(output)))
    device, subsystem, revision, external = U32(), U32(), U32(), U32()
    get_pci = api(0x2DDFB66E, HANDLE, U32_PTR, U32_PTR, U32_PTR, U32_PTR)
    require_success("GetPCIIdentifiers", get_pci(
        gpu, ct.byref(device), ct.byref(subsystem), ct.byref(revision), ct.byref(external)
    ))
    if device.value not in (0x1F0B10DE, 0x1F0710DE) or (subsystem.value, revision.value) != (0x88041043, 0xA1):
        raise RuntimeError("Màn hình chính phải kết nối với ASUS CMP 40HX 1F0B hoặc 1F07 REV A1.")
    return display.value


def run(target: Optional[int]) -> None:
    nv = ct.WinDLL(str(Path(os.environ["SystemRoot"]) / "System32" / "nvapi64.dll"))
    query = nv.nvapi_QueryInterface
    query.argtypes = [U32]
    query.restype = HANDLE

    def api(number, *args):
        address = query(number)
        if not address:
            raise RuntimeError(f"Thiếu hàm NVAPI {number:#x}")
        return ct.CFUNCTYPE(ct.c_int, *args)(address)

    require_success("Initialize", api(0x0150E828)())
    try:
        display = primary_40hx(api)
        control = api(0x92F9D80D, U32, ct.POINTER(ColorData))

        def read_range() -> int:
            data = color_data(GET)
            require_success("ColorControl GET", control(display, ct.byref(data)))
            if data.colorFormat != 0 or data.bpc != 2:
                raise RuntimeError("Cần đầu ra RGB 8-bit.")
            print("ASUS CMP 40HX, RGB 8-bit, " + RANGE_LABEL.get(data.dynamicRange, "không xác định"))
            return data.dynamicRange

        current = read_range()
        if target is None or target == current:
            return
        if current not in (FULL, LIMITED):
            raise RuntimeError("Dải RGB hiện tại không xác định.")
        policy = 0 if target == LIMITED else 1
        candidate = color_data(IS_SUPPORTED, target, policy)
        require_success("ColorControl IS_SUPPORTED", control(display, ct.byref(candidate)))
        if primary_40hx(api) != display:
            raise RuntimeError("Màn hình chính đã thay đổi.")
        request = color_data(SET, target, policy)
        require_success("ColorControl SET", control(display, ct.byref(request)))
        time.sleep(1)
        if read_range() != target:
            raise RuntimeError("Driver chưa áp dụng dải RGB đã chọn.")
    finally:
        api(0xD22BDD7E)()


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    modes = parser.add_mutually_exclusive_group()
    modes.add_argument("--limited", action="store_const", const=LIMITED, dest="range")
    modes.add_argument("--full", "--restore", action="store_const", const=FULL, dest="range")
    args = parser.parse_args()
    try:
        run(args.range)
    except (OSError, RuntimeError) as exc:
        parser.exit(1, f"{exc}\n")
