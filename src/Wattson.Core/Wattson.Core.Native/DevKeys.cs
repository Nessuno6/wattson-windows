using System;
using System.Reflection;

namespace Wattson.Core.Native;

public static class DevKeys
{
	private static readonly Guid Base = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0");

	internal static readonly CfgMgr.DEVPROPKEY DeviceDesc = new CfgMgr.DEVPROPKEY(Base, 2u);

	internal static readonly CfgMgr.DEVPROPKEY HardwareIds = new CfgMgr.DEVPROPKEY(Base, 3u);

	internal static readonly CfgMgr.DEVPROPKEY CompatibleIds = new CfgMgr.DEVPROPKEY(Base, 4u);

	internal static readonly CfgMgr.DEVPROPKEY Service = new CfgMgr.DEVPROPKEY(Base, 6u);

	internal static readonly CfgMgr.DEVPROPKEY Class = new CfgMgr.DEVPROPKEY(Base, 9u);

	internal static readonly CfgMgr.DEVPROPKEY ClassGuid = new CfgMgr.DEVPROPKEY(Base, 10u);

	internal static readonly CfgMgr.DEVPROPKEY Driver = new CfgMgr.DEVPROPKEY(Base, 11u);

	internal static readonly CfgMgr.DEVPROPKEY Manufacturer = new CfgMgr.DEVPROPKEY(Base, 13u);

	internal static readonly CfgMgr.DEVPROPKEY FriendlyName = new CfgMgr.DEVPROPKEY(Base, 14u);

	internal static readonly CfgMgr.DEVPROPKEY LocationInfo = new CfgMgr.DEVPROPKEY(Base, 15u);

	internal static readonly CfgMgr.DEVPROPKEY Capabilities = new CfgMgr.DEVPROPKEY(Base, 17u);

	internal static readonly CfgMgr.DEVPROPKEY BusNumber = new CfgMgr.DEVPROPKEY(Base, 23u);

	internal static readonly CfgMgr.DEVPROPKEY EnumeratorName = new CfgMgr.DEVPROPKEY(Base, 24u);

	internal static readonly CfgMgr.DEVPROPKEY Address = new CfgMgr.DEVPROPKEY(Base, 30u);

	internal static readonly CfgMgr.DEVPROPKEY LocationPaths = new CfgMgr.DEVPROPKEY(Base, 37u);

	internal static readonly CfgMgr.DEVPROPKEY BusReportedDeviceDesc = new CfgMgr.DEVPROPKEY(new Guid("540b947e-8b40-45bc-a8a2-6a0b894cbda2"), 4u);

	internal static readonly CfgMgr.DEVPROPKEY ContainerId = new CfgMgr.DEVPROPKEY(new Guid("8c7ed206-3f8a-4827-b3ab-ae9e1faefc6c"), 2u);

	internal static readonly CfgMgr.DEVPROPKEY InstanceId = new CfgMgr.DEVPROPKEY(new Guid("78c34fc8-104a-4aca-9ea4-524d52996e57"), 256u);

	internal static readonly CfgMgr.DEVPROPKEY Parent = new CfgMgr.DEVPROPKEY(new Guid("4340a6c5-93fa-4706-972c-7b648008a5a7"), 8u);

	internal static readonly CfgMgr.DEVPROPKEY Children = new CfgMgr.DEVPROPKEY(new Guid("4340a6c5-93fa-4706-972c-7b648008a5a7"), 9u);

	internal static readonly CfgMgr.DEVPROPKEY DriverVersion = new CfgMgr.DEVPROPKEY(new Guid("a8b865dd-2e3d-4094-ad97-e593a70c75d6"), 3u);

	public static readonly Guid MachineContainer = new Guid("00000000-0000-0000-ffff-ffffffffffff");

	internal static string? NameOf(CfgMgr.DEVPROPKEY key)
	{
		FieldInfo[] fields = typeof(DevKeys).GetFields(BindingFlags.Static | BindingFlags.NonPublic);
		foreach (FieldInfo fieldInfo in fields)
		{
			if (!(fieldInfo.FieldType != typeof(CfgMgr.DEVPROPKEY)))
			{
				CfgMgr.DEVPROPKEY dEVPROPKEY = (CfgMgr.DEVPROPKEY)fieldInfo.GetValue(null);
				if (dEVPROPKEY.fmtid == key.fmtid && dEVPROPKEY.pid == key.pid)
				{
					return fieldInfo.Name;
				}
			}
		}
		return null;
	}
}
