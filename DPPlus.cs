using System;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("CMP 40HX DP++")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.0.0.0")]
[assembly: System.Runtime.InteropServices.DefaultDllImportSearchPaths(System.Runtime.InteropServices.DllImportSearchPath.System32)]

internal static class Reg
{
    public static string PathOf(string slot)
    {
        One.Need(Regex.IsMatch(slot ?? "", "^[0-9]{4}$"), "Sai khóa driver.");
        return @"SYSTEM\CurrentControlSet\Control\Class\" + Card.Class + "\\" + slot;
    }
}

internal static class DPPlus
{
    private const string Title = "CMP 40HX • J1 DisplayPort";
    private const string Backup = "CMP40HXDisplayBackupV1";
    private const string StockId = @"PCI\VEN_10DE&DEV_1F0B";

    private static Card FindTarget()
    {
        var card = Card.Find();
        One.Need(card.Id.StartsWith(StockId + "&SUBSYS_88041043&REV_A1\\", StringComparison.OrdinalIgnoreCase) &&
            One.Eq(card.Match, StockId) && One.Eq(card.Service, "nvlddmkm") && !string.IsNullOrWhiteSpace(card.Version),
            "Cần đúng CMP 40HX ASUS 1F0B với driver NVIDIA.");
        string binding = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Enum\" + card.Id, "Driver", null) as string;
        One.Need(One.Eq(binding, Card.Class + "\\" + card.Key), "Khóa driver đã thay đổi.");
        return card;
    }

    private static byte[] ReadImage(RegistryKey key, Card card)
    {
        One.Need(One.Eq(key.GetValue("MatchingDeviceId") as string, StockId) &&
            One.Eq(key.GetValue("DriverVersion") as string, card.Version), "Driver không khớp với card.");
        One.Need(key.GetValue(Backup) is byte[] backup && backup.Length > 0,
            "Thiếu bản sao cài đặt xuất hình của Cyridd.");
        return key.GetValue("vbios") as byte[];
    }

    private static void SetImage(RegistryKey key, Card card, string target)
    {
        var current = ReadImage(key, card);
        if (One.Identify(current) == target)
            return;
        if (target == One.Plus)
        {
            One.Need(card.Problem == 0 && Equals(key.GetValue("EnableGpuFirmware"), 0) &&
                Equals(key.GetValue("RmDisableGspLoad"), 1), "Cần driver PnP OK và cấu hình V19 đã tắt GSP.");
        }
        var image = One.ConvertProfile(current, target);
        key.SetValue("vbios", image, RegistryValueKind.Binary);
        key.Flush();
        One.Need(One.Identify(ReadImage(key, card)) == target, "Đọc lại Registry không khớp.");
    }

    public static (string Location, string Profile) Inspect()
    {
        var card = FindTarget();
        using var key = Registry.LocalMachine.OpenSubKey(Reg.PathOf(card.Key));
        One.Need(key != null, "Không mở được khóa driver của 40HX.");
        return (card.Bdf, One.Identify(ReadImage(key, card)));
    }

    public static void Apply(bool enable)
    {
        using var guard = new Mutex(false, @"Global\40HXDisplayV1", out bool created);
        One.Need(created, "Đóng trình cài Cyridd đang thay đổi cấu hình rồi thử lại.");
        var card = FindTarget();
        using var key = Registry.LocalMachine.OpenSubKey(Reg.PathOf(card.Key), true);
        One.Need(key != null, "Không mở được khóa driver của 40HX.");
        SetImage(key, card, enable ? One.Plus : One.V19);
    }

    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            if (args.Length == 0)
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainWindow());
                return 0;
            }
            if (args.Length == 1 && args[0] == "--status")
            {
                var status = Inspect();
                MessageBox.Show(status.Location + "  •  " + status.Profile, Title, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return 0;
            }
            One.Need(args.Length == 1 && (args[0] == "--apply" || args[0] == "--restore"), "Tham số không hợp lệ.");
            bool enable = args[0] == "--apply";
            Apply(enable);
            string message = enable
                ? "Đã ghi V19 DP++ cho 40HX. Để hoàn tác, mở lại công cụ và chọn Khôi phục V19."
                : "Đã khôi phục V19 gốc cho 40HX.";
            MessageBox.Show(message + "\n\nTắt hẳn máy, bật lại qua 40HX Unlock và thử cổng J1. Giữ R5 340 để dự phòng.",
                Title, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return 0;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, Title, MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }
}
