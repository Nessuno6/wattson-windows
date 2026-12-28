namespace Wattson.Core.Native;

internal static class Ioctl
{
	private const uint FILE_DEVICE_USB = 34u;

	private const uint FILE_DEVICE_BATTERY = 41u;

	private const uint FILE_DEVICE_MASS_STORAGE = 45u;

	private const uint IOCTL_VOLUME_BASE = 86u;

	public static readonly uint UsbGetRootHubName = Code(34u, 258u, 0u, 0u);

	public static readonly uint UsbGetNodeInformation = Code(34u, 258u, 0u, 0u);

	public static readonly uint UsbGetDescriptorFromNodeConnection = Code(34u, 260u, 0u, 0u);

	public static readonly uint UsbGetNodeConnectionName = Code(34u, 261u, 0u, 0u);

	public static readonly uint UsbGetNodeConnectionDriverKeyName = Code(34u, 264u, 0u, 0u);

	public static readonly uint UsbGetNodeConnectionInformationEx = Code(34u, 274u, 0u, 0u);

	public static readonly uint UsbGetHubCapabilitiesEx = Code(34u, 276u, 0u, 0u);

	public static readonly uint UsbGetHubInformationEx = Code(34u, 277u, 0u, 0u);

	public static readonly uint UsbGetPortConnectorProperties = Code(34u, 278u, 0u, 0u);

	public static readonly uint UsbGetNodeConnectionInformationExV2 = Code(34u, 279u, 0u, 0u);

	public static readonly uint UsbGetNodeConnectionSuperSpeedPlusInformation = Code(34u, 280u, 0u, 0u);

	public static readonly uint BatteryQueryTag = Code(41u, 16u, 0u, 1u);

	public static readonly uint BatteryQueryInformation = Code(41u, 17u, 0u, 1u);

	public static readonly uint BatteryQueryStatus = Code(41u, 19u, 0u, 1u);

	public static readonly uint StorageGetDeviceNumber = Code(45u, 1056u, 0u, 0u);

	public static readonly uint VolumeGetVolumeDiskExtents = Code(86u, 0u, 0u, 0u);

	private static uint Code(uint deviceType, uint function, uint method, uint access)
	{
		return (deviceType << 16) | (access << 14) | (function << 2) | method;
	}
}
