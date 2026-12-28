using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

namespace Wattson.Core.Power;

public sealed class NvidiaGpu : IDisposable
{
	private readonly IntPtr _library;

	private readonly List<IntPtr> _devices = new List<IntPtr>();

	private readonly Dictionary<IntPtr, string> _names = new Dictionary<IntPtr, string>();

	private readonly Dictionary<IntPtr, double?> _maxClocks = new Dictionary<IntPtr, double?>();

	private unsafe readonly delegate* unmanaged[Cdecl]<int> _shutdown;

	private unsafe readonly delegate* unmanaged[Cdecl]<IntPtr, uint*, int> _powerUsage;

	private unsafe readonly delegate* unmanaged[Cdecl]<IntPtr, uint*, int> _powerLimit;

	private unsafe readonly delegate* unmanaged[Cdecl]<IntPtr, int, uint*, int> _temperature;

	private unsafe readonly delegate* unmanaged[Cdecl]<IntPtr, int, uint*, int> _clock;

	private unsafe readonly delegate* unmanaged[Cdecl]<IntPtr, uint*, int> _utilization;

	private unsafe readonly delegate* unmanaged[Cdecl]<IntPtr, ulong*, int> _reasons;

	private unsafe readonly delegate* unmanaged[Cdecl]<IntPtr, int*, int> _pstate;

	private unsafe NvidiaGpu(IntPtr library)
	{
		_library = library;
		_shutdown = (delegate* unmanaged[Cdecl]<int>)Export("nvmlShutdown");
		_powerUsage = (delegate* unmanaged[Cdecl]<IntPtr, uint*, int>)Export("nvmlDeviceGetPowerUsage");
		_powerLimit = (delegate* unmanaged[Cdecl]<IntPtr, uint*, int>)Export("nvmlDeviceGetEnforcedPowerLimit");
		_temperature = (delegate* unmanaged[Cdecl]<IntPtr, int, uint*, int>)Export("nvmlDeviceGetTemperature");
		_clock = (delegate* unmanaged[Cdecl]<IntPtr, int, uint*, int>)Export("nvmlDeviceGetClockInfo");
		_utilization = (delegate* unmanaged[Cdecl]<IntPtr, uint*, int>)Export("nvmlDeviceGetUtilizationRates");
		IntPtr intPtr = Export("nvmlDeviceGetCurrentClocksEventReasons");
		_reasons = (delegate* unmanaged[Cdecl]<IntPtr, ulong*, int>)((intPtr != IntPtr.Zero) ? intPtr : Export("nvmlDeviceGetCurrentClocksThrottleReasons"));
		_pstate = (delegate* unmanaged[Cdecl]<IntPtr, int*, int>)Export("nvmlDeviceGetPerformanceState");
		delegate* unmanaged[Cdecl]<uint*, int> delegate_002A = (delegate* unmanaged[Cdecl]<uint*, int>)Export("nvmlDeviceGetCount_v2");
		delegate* unmanaged[Cdecl]<uint, IntPtr*, int> delegate_002A2 = (delegate* unmanaged[Cdecl]<uint, IntPtr*, int>)Export("nvmlDeviceGetHandleByIndex_v2");
		delegate* unmanaged[Cdecl]<IntPtr, byte*, uint, int> delegate_002A3 = (delegate* unmanaged[Cdecl]<IntPtr, byte*, uint, int>)Export("nvmlDeviceGetName");
		delegate* unmanaged[Cdecl]<IntPtr, int, uint*, int> delegate_002A4 = (delegate* unmanaged[Cdecl]<IntPtr, int, uint*, int>)Export("nvmlDeviceGetMaxClockInfo");
		if (delegate_002A == (delegate* unmanaged[Cdecl]<uint*, int>)null || delegate_002A2 == (delegate* unmanaged[Cdecl]<uint, IntPtr*, int>)null)
		{
			return;
		}
		uint num = 0u;
		if (delegate_002A(&num) != 0)
		{
			return;
		}
		byte* ptr = stackalloc byte[96];
		nint num2 = 0;
		uint num3 = 0u;
		for (uint num4 = 0u; num4 < num; num4++)
		{
			if (delegate_002A2(num4, &num2) == 0)
			{
				_devices.Add(num2);
				new Span<byte>(ptr, 96).Clear();
				_names[num2] = ((delegate_002A3 != (delegate* unmanaged[Cdecl]<IntPtr, byte*, uint, int>)null && delegate_002A3(num2, ptr, 96u) == 0) ? (Marshal.PtrToStringAnsi((nint)ptr) ?? "NVIDIA GPU") : "NVIDIA GPU");
				_maxClocks[num2] = ((delegate_002A4 != (delegate* unmanaged[Cdecl]<IntPtr, int, uint*, int>)null && delegate_002A4(num2, 0, &num3) == 0 && num3 != 0) ? new double?(num3) : ((double?)null));
			}
		}
	}

	private IntPtr Export(string name)
	{
		if (!NativeLibrary.TryGetExport(_library, name, out var address))
		{
			return IntPtr.Zero;
		}
		return address;
	}

	public unsafe static NvidiaGpu? TryOpen()
	{
		string[] array = new string[2]
		{
			Path.Combine(Environment.SystemDirectory, "nvml.dll"),
			Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "NVIDIA Corporation", "NVSMI", "nvml.dll")
		};
		foreach (string text in array)
		{
			if (File.Exists(text) && NativeLibrary.TryLoad(text, out var handle) && NativeLibrary.TryGetExport(handle, "nvmlInit_v2", out var address) && ((delegate* unmanaged[Cdecl]<int>)address)() == 0)
			{
				NvidiaGpu nvidiaGpu = new NvidiaGpu(handle);
				if (nvidiaGpu._devices.Count > 0)
				{
					return nvidiaGpu;
				}
				nvidiaGpu.Dispose();
			}
		}
		return null;
	}

	public unsafe List<GpuReading> Read()
	{
		List<GpuReading> list = new List<GpuReading>();
		uint* ptr = stackalloc uint[2];
		foreach (IntPtr device in _devices)
		{
			uint num = 0u;
			uint num2 = 0u;
			uint num3 = 0u;
			uint num4 = 0u;
			*ptr = (ptr[1] = 0u);
			ulong value = 0uL;
			int num5 = -1;
			bool flag = _powerUsage != (delegate* unmanaged[Cdecl]<IntPtr, uint*, int>)null && _powerUsage(device, &num) == 0;
			bool flag2 = _powerLimit != (delegate* unmanaged[Cdecl]<IntPtr, uint*, int>)null && _powerLimit(device, &num2) == 0;
			bool flag3 = _temperature != (delegate* unmanaged[Cdecl]<IntPtr, int, uint*, int>)null && _temperature(device, 0, &num3) == 0;
			bool flag4 = _clock != (delegate* unmanaged[Cdecl]<IntPtr, int, uint*, int>)null && _clock(device, 0, &num4) == 0;
			bool flag5 = _utilization != (delegate* unmanaged[Cdecl]<IntPtr, uint*, int>)null && _utilization(device, ptr) == 0;
			bool flag6 = _reasons != (delegate* unmanaged[Cdecl]<IntPtr, ulong*, int>)null && _reasons(device, &value) == 0;
			bool flag7 = _pstate != (delegate* unmanaged[Cdecl]<IntPtr, int*, int>)null && _pstate(device, &num5) == 0;
			list.Add(new GpuReading
			{
				Name = _names[device],
				PowerWatts = (flag ? new double?((double)num / 1000.0) : ((double?)null)),
				PowerLimitWatts = ((flag2 && num2 != 0) ? new double?((double)num2 / 1000.0) : ((double?)null)),
				TemperatureC = (flag3 ? new double?(num3) : ((double?)null)),
				GraphicsMHz = (flag4 ? new double?(num4) : ((double?)null)),
				MaxGraphicsMHz = _maxClocks[device],
				UtilizationPercent = (flag5 ? new double?(*ptr) : ((double?)null)),
				ThrottleReasons = (flag6 ? new ulong?(value) : ((ulong?)null)),
				PState = ((flag7 && num5 >= 0 && num5 < 32) ? new int?(num5) : ((int?)null))
			});
		}
		return list;
	}

	public unsafe void Dispose()
	{
		if (_shutdown != (delegate* unmanaged[Cdecl]<int>)null)
		{
			_shutdown();
		}
	}
}
