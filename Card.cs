using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

internal sealed class Card
{
	private struct DevInfo
	{
		public uint Size;

		public Guid Guid;

		public uint Node;

		public IntPtr Reserved;
	}

	public string Id;

	public string Key;

	public string Name;

	public string Version;

	public string Match;

	public string Service;

	public uint Problem;

	public int Bus;

	public int Address;

	internal const string Class = "{4d36e968-e325-11ce-bfc1-08002be10318}";

	public string Bdf => One.Bdf(Bus, Address);
	public string DeviceCode => One.DeviceCode(Id);

	[DllImport("setupapi.dll", CharSet = CharSet.Unicode, EntryPoint = "SetupDiGetClassDevsW", ExactSpelling = true, SetLastError = true)]
	private static extern IntPtr GetDevices(IntPtr cls, string enumerator, IntPtr hwnd, uint flags);

	[DllImport("setupapi.dll", EntryPoint = "SetupDiEnumDeviceInfo", ExactSpelling = true, SetLastError = true)]
	private static extern bool Next(IntPtr set, uint i, ref DevInfo dev);

	[DllImport("setupapi.dll", CharSet = CharSet.Unicode, EntryPoint = "SetupDiGetDeviceInstanceIdW", ExactSpelling = true, SetLastError = true)]
	private static extern bool Instance(IntPtr set, ref DevInfo dev, StringBuilder id, int size, out int need);

	[DllImport("setupapi.dll", EntryPoint = "SetupDiGetDeviceRegistryPropertyW", ExactSpelling = true, SetLastError = true)]
	private static extern bool Prop(IntPtr set, ref DevInfo dev, uint prop, out uint type, [Out] byte[] b, uint n, out uint size);

	[DllImport("setupapi.dll", EntryPoint = "SetupDiDestroyDeviceInfoList", ExactSpelling = true)]
	private static extern bool Close(IntPtr set);

	[DllImport("cfgmgr32.dll")]
	private static extern int CM_Get_DevNode_Status(out uint status, out uint problem, uint dev, uint flags);

	private static byte[] Data(IntPtr set, DevInfo dev, uint prop)
	{
		byte[] array = new byte[65536];
		if (!Prop(set, ref dev, prop, out var _, array, (uint)array.Length, out var size))
		{
			return new byte[0];
		}
		Array.Resize(ref array, (int)size);
		return array;
	}

	private static int Number(IntPtr set, DevInfo dev, uint prop)
	{
		byte[] array = Data(set, dev, prop);
		if (array.Length != 4)
		{
			return -1;
		}
		return BitConverter.ToInt32(array, 0);
	}

	private static string Field(IntPtr set, DevInfo dev, uint prop)
	{
		return Encoding.Unicode.GetString(Data(set, dev, prop)).TrimEnd(default(char));
	}

	public static Card Find()
	{
		IntPtr devices = GetDevices(IntPtr.Zero, "PCI", IntPtr.Zero, 6u);
		if (devices == new IntPtr(-1))
		{
			throw new Win32Exception(Marshal.GetLastWin32Error());
		}
		List<Card> list = new List<Card>();
		List<string> list2 = new List<string>();
		try
		{
			uint num = 0u;
			while (true)
			{
				DevInfo dev = new DevInfo
				{
					Size = (uint)Marshal.SizeOf(typeof(DevInfo))
				};
				if (!Next(devices, num, ref dev))
				{
					break;
				}
				StringBuilder stringBuilder = new StringBuilder(1024);
				if (Instance(devices, ref dev, stringBuilder, stringBuilder.Capacity, out var _))
				{
					string text = stringBuilder.ToString();
					if (text.StartsWith("PCI\\VEN_10DE&", StringComparison.OrdinalIgnoreCase))
					{
						string[] array = Field(devices, dev, 1u).Split(default(char));
						if (!Array.Exists(array, (string x) => x.IndexOf("&CC_", StringComparison.OrdinalIgnoreCase) >= 0))
						{
							array = Field(devices, dev, 2u).Split(default(char));
						}
						int bus = Number(devices, dev, 21u);
						int num2 = Number(devices, dev, 28u);
						if (Regex.IsMatch(text, "^PCI\\\\VEN_10DE&DEV_1F0B&", RegexOptions.IgnoreCase) && !One.IsIdentity(text, bus, num2, array))
						{
							list2.Add(text);
						}
						if (One.IsIdentity(text, bus, num2, array))
						{
							if (CM_Get_DevNode_Status(out var _, out var problem, dev.Node, 0u) != 0)
							{
								problem = uint.MaxValue;
							}
							Card card = new Card
							{
								Id = text,
								Bus = bus,
								Address = num2,
								Name = Field(devices, dev, 0u),
								Service = Field(devices, dev, 4u),
								Problem = problem
							};
							Match match = Regex.Match(Field(devices, dev, 9u), "^" + Regex.Escape("{4d36e968-e325-11ce-bfc1-08002be10318}") + "\\\\([0-9]{4})$", RegexOptions.IgnoreCase);
							if (match.Success)
							{
								card.Key = match.Groups[1].Value;
								try
								{
									using RegistryKey registryKey = Registry.LocalMachine.OpenSubKey(Reg.PathOf(card.Key));
									if (registryKey != null)
									{
										card.Version = (string)registryKey.GetValue("DriverVersion", "");
										card.Match = (string)registryKey.GetValue("MatchingDeviceId", "");
									}
								}
								catch (Exception)
								{
									card.Match = null;
									card.Version = null;
								}
							}
							list.Add(card);
						}
					}
				}
				num++;
			}
			int lastWin32Error = Marshal.GetLastWin32Error();
			if (lastWin32Error != 259)
			{
				throw new Win32Exception(lastWin32Error);
			}
		}
		finally
		{
			Close(devices);
		}
		One.Need(list2.Count == 0, "Phát hiện CMP 40HX ngoài cấu hình PCB đã xác minh. Dừng để tránh nạp nhầm V19/EFI: " + string.Join("; ", list2));
		One.Need(list.Count == 1, (list.Count == 0) ? "Không thấy CMP 40HX ASUS SUBSYS 88041043 REV A1 tương thích; hỗ trợ mọi vị trí PCI hợp lệ, lớp 0300/0302." : "Có nhiều GPU phù hợp. Dừng để tránh nhầm card.");
		return list[0];
	}

}
