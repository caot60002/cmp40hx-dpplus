using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Text;
using System.Web.Script.Serialization;

internal static class One
{
	public const string V19 = "V19.bin";

	public const string Plus = "V19_DPPLUS.bin";
	public const string StockDevice = "1F0B";
	public const string SwappedDevice = "1F07";
	private const string PciPrefix = @"PCI\VEN_10DE&DEV_";
	private const string AsusBoard = "&SUBSYS_88041043";
	private const string ReferenceV19 = "dfe7ed94af32ba160c79ca43cbbfd66d9cb77dbb5741d1772b27299b0f838e84";
	private const string Issue51V19 = "b295b4acd7bfca82d3da5f86e55f896d4733e609009b1d0aa371d856c5355aec";
	private static readonly int[] Segments = { 0, 62464, 132096, 178688, 320000, 327168 };
	private static readonly Dictionary<string, string> DpPlusHashes = new Dictionary<string, string>
	{
		{ ReferenceV19, "8664544fdca8c0f7212a1a8a8cbef1bbb3e93b5a46b99ae410ea3ca595e6e4d9" },
		{ Issue51V19, "468425115652b02dbedd3ffeee053b74351da4e2fd4f9ec3e709f058946e2ad7" },
	};

	private static readonly Regex AsusInstance = new Regex(
		"^" + Regex.Escape(PciPrefix) + "(1F0B|1F07|1F06)" + AsusBoard + @"&REV_A1\\[^\\]+\z",
		RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

	public static string DeviceCode(string instance)
	{
		return AsusInstance.Match(instance ?? "").Groups[1].Value.ToUpperInvariant();
	}

	public static bool MatchesDriver(string match, string device)
	{
		if (device == StockDevice)
			return Eq(match, PciPrefix + StockDevice);
		if (device != SwappedDevice)
			return false;
		string pattern = "^" + Regex.Escape(PciPrefix + device) +
			"(?:" + AsusBoard + "(?:&REV_A1)?)?(?:&CC_0302(?:00)?)?\\z";
		return Regex.IsMatch(match ?? "", pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
	}

	public static bool BackupMatches(byte[] backup, string device, string baseHash)
	{
		if (backup == null || backup.Length == 0 || backup.Length > 16384)
			return false;
		var serializer = new JavaScriptSerializer { MaxJsonLength = 16384, RecursionLimit = 8 };
		var values = serializer.Deserialize<Dictionary<string, string>>(Encoding.UTF8.GetString(backup));
		if (values == null || values.Count == 0)
			return false;
		string expectedDevice = Convert.ToBase64String(Encoding.ASCII.GetBytes(SwappedDevice));
		bool deviceMatches = values.TryGetValue("$device", out string savedDevice)
			? device == SwappedDevice && savedDevice == expectedDevice
			: device == StockDevice;
		return deviceMatches && DpPlusHashes.ContainsKey(baseHash) &&
			(values.TryGetValue("$vbios", out string savedHash)
				? savedHash == Convert.ToBase64String(Encoding.ASCII.GetBytes(baseHash))
				: baseHash == ReferenceV19);
	}

	public static bool IsAsusDisplayGpu(uint device, uint subsystem, uint revision)
	{
		return (device == 0x1f0b10de || device == 0x1f0710de) &&
			subsystem == 0x88041043 && revision == 0xa1;
	}

	public static string Hash(byte[] data)
	{
		using SHA256 sHA = SHA256.Create();
		return BitConverter.ToString(sHA.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
	}

	private static (string Name, string BaseHash) ReadProfile(byte[] data)
	{
		Need(data != null && data.Length == Segments[Segments.Length - 1], "Thiếu V19 hoặc sai kích thước VBIOS.");
		string hash = Hash(data);
		foreach (var profile in DpPlusHashes)
		{
			if (hash == profile.Key)
				return (V19, profile.Key);
			if (hash == profile.Value)
				return (Plus, profile.Key);
		}
		throw new InvalidOperationException("VBIOS hiện tại khác các bản V19 đã xác minh.");
	}

	public static string Identify(byte[] data) => ReadProfile(data).Name;
	public static string BaseHash(byte[] data) => ReadProfile(data).BaseHash;

	public static byte[] ConvertProfile(byte[] current, string target)
	{
		Need(target == V19 || target == Plus, "Cấu hình không hợp lệ.");
		var (source, baseHash) = ReadProfile(current);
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
		// Only the first ROM segment contains edits. Its checksum differs by V19 variant.
		int firstChecksum = Segments[1] - 1;
		int firstSum = 0;
		for (int index = 0; index < firstChecksum; index++)
			firstSum += result[index];
		result[firstChecksum] = (byte)((-firstSum) & 0xff);
		for (int i = 1; i < Segments.Length; i++)
		{
			int sum = 0;
			for (int j = Segments[i - 1]; j < Segments[i]; j++)
				sum += result[j];
			Need(sum % 256 == 0, "Sai checksum V19.");
		}
		string targetHash = target == V19 ? baseHash : DpPlusHashes[baseHash];
		Need(Hash(result) == targetHash && current.Zip(result, (a, b) => a != b).Count(changed => changed) == 24, "Sai cấu trúc V19 DP++.");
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
		string device = DeviceCode(id);
		if (device.Length == 0 || !ValidLocation(bus, addr) || hardware == null)
			return false;
		if (device == StockDevice)
			return hardware.Any(h => Regex.IsMatch(h, "&CC_03(?:00|02)(?:00)?$", RegexOptions.IgnoreCase));
		string prefix = PciPrefix + device + "&";
		var deviceIds = hardware.Where(h => h.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
		return deviceIds.Any(h => Regex.IsMatch(h, "&CC_0302(?:00)?$", RegexOptions.IgnoreCase)) &&
			!deviceIds.Any(h => Regex.IsMatch(h, "&CC_0300(?:00)?$", RegexOptions.IgnoreCase));
	}
}
