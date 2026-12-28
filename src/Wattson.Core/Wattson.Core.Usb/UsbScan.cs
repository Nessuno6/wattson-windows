using System;
using System.Collections.Generic;
using System.Linq;

namespace Wattson.Core.Usb;

public sealed class UsbScan
{
	public DateTime At { get; set; } = DateTime.Now;

	public List<UsbController> Controllers { get; set; } = new List<UsbController>();

	public List<UsbConnector> Connectors { get; set; } = new List<UsbConnector>();

	public List<string> Errors { get; set; } = new List<string>();

	public IEnumerable<UsbDevice> AllDevices => from r in Connectors.SelectMany((UsbConnector c) => c.Devices).SelectMany((UsbDevice d) => d.Flatten())
		select r.Device;

	public int DeviceCount => Connectors.Sum((UsbConnector c) => c.Devices.Sum((UsbDevice d) => d.FlattenedCount));

	public double? FastestMbps => AllDevices.Select((UsbDevice d) => d.SpeedMbps).Where(delegate(double? s)
	{
		double? num = s;
		return num.HasValue;
	}).DefaultIfEmpty(null)
		.Max();
}
