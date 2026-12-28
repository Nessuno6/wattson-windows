using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Wattson.Core;

public sealed class ConnectionLog
{
	private const int TotalLimit = 200;

	private const int PerDeviceLimit = 10;

	private static string FilePath => Path.Combine(AppPaths.Directory, "history.json");

	public List<ConnectionEvent> Events { get; private set; } = new List<ConnectionEvent>();

	public DateTime WatchingSince { get; } = DateTime.Now;

	public static ConnectionLog Load()
	{
		ConnectionLog connectionLog = new ConnectionLog();
		try
		{
			if (File.Exists(FilePath))
			{
				connectionLog.Events = JsonSerializer.Deserialize<List<ConnectionEvent>>(File.ReadAllText(FilePath)) ?? new List<ConnectionEvent>();
			}
		}
		catch
		{
		}
		return connectionLog;
	}

	public void Append(IEnumerable<ConnectionEvent> events)
	{
		List<ConnectionEvent> list = events.OrderBy((ConnectionEvent e) => e.At).ToList();
		if (list.Count != 0)
		{
			Events.AddRange(list);
			Trim();
			Save();
		}
	}

	public List<ConnectionEvent> History(string key)
	{
		return Events.Where((ConnectionEvent e) => e.Device == key).Reverse().ToList();
	}

	public void Clear()
	{
		Events = new List<ConnectionEvent>();
		try
		{
			File.Delete(FilePath);
		}
		catch
		{
		}
	}

	private void Trim()
	{
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		List<ConnectionEvent> list = new List<ConnectionEvent>();
		int num = Events.Count - 1;
		while (num >= 0 && list.Count < 200)
		{
			ConnectionEvent connectionEvent = Events[num];
			dictionary.TryGetValue(connectionEvent.Device, out var value);
			if (value < 10)
			{
				dictionary[connectionEvent.Device] = value + 1;
				list.Add(connectionEvent);
			}
			num--;
		}
		list.Reverse();
		Events = list;
	}

	private void Save()
	{
		try
		{
			File.WriteAllText(FilePath, JsonSerializer.Serialize(Events));
		}
		catch
		{
		}
	}
}
