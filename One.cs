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

	public static byte[] Read(string name)
	{
		using Stream stream = typeof(One).Assembly.GetManifestResourceStream(name);
		Need(stream != null, "Thiếu thành phần " + name);
		using MemoryStream memoryStream = new MemoryStream();
		stream.CopyTo(memoryStream);
		byte[] array = memoryStream.ToArray();
		Need(Hash(array) == Hashes[name], "Sai SHA-256 của " + name);
		return array;
	}

	public static void Validate()
	{
		byte[] array = Read(V19);
		byte[] array2 = Read(Plus);
		Need(array2.Length == 327168 && array.Length == array2.Length && array.Zip(array2, (byte x, byte y) => x != y).Count((bool x) => x) == 24, "Sai cấu trúc V19 DP++.");
		int[] array3 = new int[6] { 0, 62464, 132096, 178688, 320000, 327168 };
		for (int num = 0; num < 5; num++)
		{
			int num2 = 0;
			for (int num3 = array3[num]; num3 < array3[num + 1]; num3++)
			{
				num2 += array2[num3];
			}
			Need(num2 % 256 == 0, "Sai checksum V19 DP++.");
		}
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
