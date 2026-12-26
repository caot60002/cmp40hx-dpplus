using System;
using System.Runtime.InteropServices;
using System.Threading;

internal sealed class RgbRange : IDisposable
{
    // NVIDIA NVAPI, NV_COLOR_DATA_V5. The nested data starts at byte 8.
    [StructLayout(LayoutKind.Explicit, Size = 24)]
    private struct ColorData
    {
        [FieldOffset(0)] public uint Version;
        [FieldOffset(4)] public ushort Size;
        [FieldOffset(6)] public byte Command;
        [FieldOffset(8)] public byte Format;
        [FieldOffset(10)] public byte Range;
        [FieldOffset(12)] public uint Bpc;
        [FieldOffset(16)] public uint Policy;
    }

    private const byte Get = 1;
    private const byte Set = 2;
    private const byte CheckSupported = 3;
    public const byte Full = 0;
    public const byte Limited = 1;

    [DllImport("nvapi64.dll", EntryPoint = "nvapi_QueryInterface", CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr QueryInterface(uint id);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Simple();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int GetPrimary(out uint display);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int GetGpu(uint display, out IntPtr gpu, out uint output);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int GetPci(IntPtr gpu, out uint device, out uint subsystem, out uint revision, out uint external);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int ColorControl(uint display, ref ColorData data);

    private readonly Simple unload = Resolve<Simple>(0xd22bdd7e);
    private readonly GetPrimary primary = Resolve<GetPrimary>(0x1e9d8a31);
    private readonly GetGpu gpuForDisplay = Resolve<GetGpu>(0x112ba1a5);
    private readonly GetPci pci = Resolve<GetPci>(0x2ddfb66e);
    private readonly ColorControl control = Resolve<ColorControl>(0x92f9d80d);
    private readonly uint display;

    private static T Resolve<T>(uint id) where T : Delegate
    {
        IntPtr address = QueryInterface(id);
        One.Need(address != IntPtr.Zero, "Driver thiếu hàm NVAPI " + id.ToString("X8"));
        return Marshal.GetDelegateForFunctionPointer<T>(address);
    }

    private static void Check(int code, string operation)
    {
        One.Need(code == 0, operation + " • NVAPI " + code);
    }

    public RgbRange()
    {
        Check(Resolve<Simple>(0x0150e828)(), "Khởi tạo NVIDIA");
        try
        {
            display = Primary40Hx();
        }
        catch
        {
            unload();
            throw;
        }
    }

    private uint Primary40Hx()
    {
        Check(primary(out uint id), "Đọc màn hình chính");
        Check(gpuForDisplay(id, out IntPtr gpu, out _), "Đọc GPU");
        Check(pci(gpu, out uint device, out uint subsystem, out uint revision, out _), "Đọc PCI");
        One.Need(device == 0x1f0b10de && subsystem == 0x88041043 && revision == 0xa1,
            "Hãy đặt màn hình nối với ASUS CMP 40HX 1F0B làm màn hình chính.");
        return id;
    }

    private ColorData Query(byte command, byte range)
    {
        var data = new ColorData
        {
            Size = (ushort)Marshal.SizeOf<ColorData>(),
            Command = command,
            Range = range,
            Bpc = 2, // NV_BPC_8
            Policy = range == Limited ? 0u : 1u
        };
        data.Version = (5u << 16) | data.Size;
        Check(control(display, ref data), "Dải màu RGB");
        return data;
    }

    public byte Read()
    {
        ColorData data = Query(Get, Full);
        One.Need(data.Format == 0 && data.Bpc == 2, "Cần đầu ra RGB 8-bit.");
        One.Need(data.Range == Full || data.Range == Limited, "Dải RGB hiện tại chưa xác định.");
        return data.Range;
    }

    public void Apply(byte target)
    {
        if (Read() == target)
            return;
        Query(CheckSupported, target);
        One.Need(Primary40Hx() == display, "Màn hình chính đã thay đổi.");
        Query(Set, target);
        Thread.Sleep(1000);
        One.Need(Read() == target, "Driver chưa áp dụng dải RGB đã chọn.");
    }

    public void Dispose()
    {
        unload();
    }
}
