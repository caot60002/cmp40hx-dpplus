using System;
using System.IO;

internal static class CyriddReport
{
    public static string ReadLatest()
    {
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrEmpty(local))
            return "Windows chưa cung cấp đường dẫn LocalAppData.";

        return Read(Path.Combine(local, "40HXUnlock", "logs", "diagnose.txt"));
    }

    internal static string Read(string path)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            var buffer = new char[65536];
            int length = reader.ReadBlock(buffer, 0, buffer.Length);
            if (length == 0)
                return "Báo cáo diagnose.txt đang trống.";

            string savedAt = File.GetLastWriteTime(path).ToString("yyyy-MM-dd HH:mm:ss");
            string header = "Thời điểm lưu (giờ máy) " + savedAt + "\r\n\r\n";
            string footer = reader.Peek() == -1 ? "" : "\r\n\r\n[Đã rút gọn báo cáo dài.]";
            return header + new string(buffer, 0, length) + footer;
        }
        catch (FileNotFoundException)
        {
            return "Chưa có báo cáo diagnose.txt của Cyridd cho tài khoản Windows này.";
        }
        catch (DirectoryNotFoundException)
        {
            return "Chưa có báo cáo diagnose.txt của Cyridd cho tài khoản Windows này.";
        }
        catch (UnauthorizedAccessException)
        {
            return "Windows từ chối quyền đọc báo cáo diagnose.txt.";
        }
        catch (IOException ex)
        {
            return "Không đọc được báo cáo diagnose.txt. " + ex.Message;
        }
    }
}
