using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

internal static class One
{
	public const string V19 = "V19.bin";

	public const string Plus = "V19_DPPLUS.bin";

	public static readonly Dictionary<string, string> Hashes = new Dictionary<string, string>
	{
		{ "V19.bin", "dfe7ed94af32ba160c79ca43cbbfd66d9cb77dbb5741d1772b27299b0f838e84" },
		{ "V19_DPPLUS.bin", "8664544fdca8c0f7212a1a8a8cbef1bbb3e93b5a46b99ae410ea3ca595e6e4d9" },
	};

	public static string Hash(byte[] data)
	{
		using SHA256 sHA = SHA256.Create();
		return BitConverter.ToString(sHA.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
	}

	public static string Identify(byte[] data)
	{
		Need(data != null && data.Length == 327168, "Thiếu V19 hoặc sai kích thước VBIOS.");
		string hash = Hash(data);
		if (hash == Hashes[V19])
			return V19;
		if (hash == Hashes[Plus])
			return Plus;
		throw new InvalidOperationException("VBIOS hiện tại khác hai bản V19 đã xác minh.");
	}

	public static byte[] ConvertProfile(byte[] current, string target)
	{
		Need(target == V19 || target == Plus, "Cấu hình không hợp lệ.");
		string source = Identify(current);
		if (source == target)
			return current;

		var result = (byte[])current.Clone();
		using var stream = typeof(One).Assembly.GetManifestResourceStream("dpplus.patch");
		Need(stream != null, "Thiếu bảng chuyển đổi DP++.");
		using var reader = new StreamReader(stream);
		string line;
		while ((line = reader.ReadLine()) != null)
		{
			string[] fields = line.Split(' ');
			Need(fields.Length == 3 && fields[1].Length == fields[2].Length && fields[1].Length % 2 == 0, "Bảng chuyển đổi không hợp lệ.");
			int offset = Convert.ToInt32(fields[0], 16);
			string before = fields[source == V19 ? 1 : 2];
			string after = fields[target == Plus ? 2 : 1];
			for (int i = 0; i < before.Length; i += 2)
			{
				int index = offset + i / 2;
				Need(result[index] == Convert.ToByte(before.Substring(i, 2), 16), "Sai dữ liệu gốc của V19.");
				result[index] = Convert.ToByte(after.Substring(i, 2), 16);
			}
		}
		Need(Identify(result) == target && current.Zip(result, (a, b) => a != b).Count(changed => changed) == 24, "Sai cấu trúc V19 DP++.");
		int[] segments = { 0, 62464, 132096, 178688, 320000, 327168 };
		for (int i = 1; i < segments.Length; i++)
		{
			int sum = 0;
			for (int j = segments[i - 1]; j < segments[i]; j++)
				sum += result[j];
			Need(sum % 256 == 0, "Sai checksum V19.");
		}
		return result;
	}

	public static bool Eq(string a, string b)
	{
		return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
	}

	public static void Need(bool ok, string msg)
	{
		if (!ok)
		{
			throw new InvalidOperationException(msg);
		}
	}

	public static bool ValidLocation(int bus, int addr)
	{
		if (bus >= 0 && bus <= 255 && addr >= 0 && addr >> 16 <= 31)
		{
			return (addr & 0xFFFF) == 0;
		}
		return false;
	}

	public static string Bdf(int bus, int addr)
	{
		Need(ValidLocation(bus, addr), "Địa chỉ PCI không hợp lệ.");
		return string.Format(CultureInfo.InvariantCulture, "{0:X2}:{1:X2}.{2}", bus, addr >> 16, addr & 0xFFFF);
	}

	public static bool IsIdentity(string id, int bus, int addr, string[] hardware)
	{
		if (id != null && Regex.IsMatch(id, "^PCI\\\\VEN_10DE&DEV_(1F07|1F0B|1F06)&SUBSYS_88041043&REV_A1\\\\[^\\\\]+$", RegexOptions.IgnoreCase) && ValidLocation(bus, addr) && hardware != null)
		{
			return hardware.Any((string h) => Regex.IsMatch(h, "&CC_03(?:00|02)(?:00)?$", RegexOptions.IgnoreCase));
		}
		return false;
	}
}
