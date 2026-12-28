using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Wattson.Core.Native;

public sealed class PdhQuery : IDisposable
{
	private IntPtr _query;

	private readonly Dictionary<string, IntPtr> _counters = new Dictionary<string, IntPtr>();

	public bool IsOpen => _query != IntPtr.Zero;

	public PdhQuery()
	{
		if (Pdh.PdhOpenQueryW(null, IntPtr.Zero, out _query) != 0)
		{
			_query = IntPtr.Zero;
		}
	}

	public bool Add(string path)
	{
		if (!IsOpen || _counters.ContainsKey(path))
		{
			return _counters.ContainsKey(path);
		}
		if (Pdh.PdhAddEnglishCounterW(_query, path, IntPtr.Zero, out var counter) != 0)
		{
			return false;
		}
		_counters[path] = counter;
		return true;
	}

	public bool Has(string path)
	{
		return _counters.ContainsKey(path);
	}

	public void Collect()
	{
		if (IsOpen)
		{
			Pdh.PdhCollectQueryData(_query);
		}
	}

	public double? Value(string path)
	{
		if (!_counters.TryGetValue(path, out var value))
		{
			return null;
		}
		if (Pdh.PdhGetFormattedCounterValue(value, 33280u, out var type, out var value2) != 0)
		{
			return null;
		}
		type = value2.CStatus;
		if (type > 1)
		{
			return null;
		}
		return value2.doubleValue;
	}

	public Dictionary<string, double> Instances(string path)
	{
		Dictionary<string, double> dictionary = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
		if (!_counters.TryGetValue(path, out var value))
		{
			return dictionary;
		}
		int bufferSize = 0;
		if (Pdh.PdhGetFormattedCounterArrayW(value, 33280u, ref bufferSize, out var _, IntPtr.Zero) != 2147485650u || bufferSize <= 0)
		{
			return dictionary;
		}
		nint num = Marshal.AllocHGlobal(bufferSize);
		try
		{
			if (Pdh.PdhGetFormattedCounterArrayW(value, 33280u, ref bufferSize, out var count2, num) != 0)
			{
				return dictionary;
			}
			for (int i = 0; i < count2; i++)
			{
				nint num2 = num + i * 24;
				string key = Marshal.PtrToStringUni(Marshal.ReadIntPtr(num2)) ?? "";
				if ((uint)Marshal.ReadInt32(num2 + 8) <= 1u)
				{
					double value2 = BitConverter.Int64BitsToDouble(Marshal.ReadInt64(num2 + 16));
					dictionary[key] = value2;
				}
			}
			return dictionary;
		}
		finally
		{
			Marshal.FreeHGlobal(num);
		}
	}

	public void Dispose()
	{
		if (_query != IntPtr.Zero)
		{
			Pdh.PdhCloseQuery(_query);
		}
		_query = IntPtr.Zero;
		_counters.Clear();
	}
}
