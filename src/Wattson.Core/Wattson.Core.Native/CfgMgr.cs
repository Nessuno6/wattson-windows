using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace Wattson.Core.Native;

internal static class CfgMgr
{
	public struct DEVPROPKEY
	{
		public Guid fmtid;

		public uint pid;

		public DEVPROPKEY(Guid g, uint p)
		{
			fmtid = g;
			pid = p;
		}

		public override string ToString()
		{
			return $"{{{fmtid}}},{pid}";
		}
	}

	public const int CR_SUCCESS = 0;

	public const int CR_BUFFER_SMALL = 26;

	public const uint CM_GETIDLIST_FILTER_ENUMERATOR = 1u;

	public const uint CM_GETIDLIST_FILTER_PRESENT = 256u;

	public const uint CM_GET_DEVICE_INTERFACE_LIST_PRESENT = 0u;

	public const uint DN_HAS_PROBLEM = 1024u;

	public const uint DN_STARTED = 8u;

	[DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
	public static extern int CM_Get_Device_ID_List_SizeW(out int length, string? filter, uint flags);

	[DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
	public static extern int CM_Get_Device_ID_ListW(string? filter, char[] buffer, int length, uint flags);

	[DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
	public static extern int CM_Locate_DevNodeW(out uint devInst, string deviceId, uint flags);

	[DllImport("cfgmgr32.dll")]
	public static extern int CM_Get_Parent(out uint parent, uint devInst, uint flags);

	[DllImport("cfgmgr32.dll")]
	public static extern int CM_Get_Child(out uint child, uint devInst, uint flags);

	[DllImport("cfgmgr32.dll")]
	public static extern int CM_Get_Sibling(out uint sibling, uint devInst, uint flags);

	[DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
	public static extern int CM_Get_Device_IDW(uint devInst, char[] buffer, int length, uint flags);

	[DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
	public static extern int CM_Get_DevNode_PropertyW(uint devInst, ref DEVPROPKEY key, out uint type, byte[]? buffer, ref int size, uint flags);

	[DllImport("cfgmgr32.dll")]
	public static extern int CM_Get_DevNode_Property_Keys(uint devInst, [Out] DEVPROPKEY[]? keys, ref int count, uint flags);

	[DllImport("cfgmgr32.dll")]
	public static extern int CM_Get_DevNode_Status(out uint status, out uint problem, uint devInst, uint flags);

	[DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
	public static extern int CM_Get_Device_Interface_List_SizeW(out int length, ref Guid cls, string? deviceId, uint flags);

	[DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
	public static extern int CM_Get_Device_Interface_ListW(ref Guid cls, string? deviceId, char[] buffer, int length, uint flags);

	[DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
	public static extern int CM_Get_Device_Interface_PropertyW(string iface, ref DEVPROPKEY key, out uint type, byte[]? buffer, ref int size, uint flags);

	[DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
	public static extern int CM_Request_Device_EjectW(uint devInst, out int vetoType, StringBuilder? vetoName, int nameLength, uint flags);

	public static List<string> MultiString(char[] buffer)
	{
		List<string> list = new List<string>();
		int num = 0;
		for (int i = 0; i < buffer.Length; i++)
		{
			if (buffer[i] == '\0')
			{
				if (i == num)
				{
					break;
				}
				list.Add(new string(buffer, num, i - num));
				num = i + 1;
			}
		}
		return list;
	}
}
