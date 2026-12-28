using System;

namespace Wattson.Core;

public sealed class ConnectionEvent
{
	public string Device { get; set; } = "";

	public string Name { get; set; } = "";

	public bool Connected { get; set; }

	public DateTime At { get; set; }

	public string TimeLabel
	{
		get
		{
			if (!(At.Date == DateTime.Today))
			{
				return At.ToShortDateString() + " " + At.ToShortTimeString();
			}
			return At.ToShortTimeString();
		}
	}
}
