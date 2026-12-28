using System;
using Wattson.Core.Native;

namespace Wattson.Core.PowerModes;

public sealed class EffectivePowerModeWatcher : IDisposable
{
	private IntPtr _handle;

	private readonly PowrProf.EffectivePowerModeCallback _callback;

	public int? Current { get; private set; }

	public bool IsActive => _handle != IntPtr.Zero;

	public event Action<int>? Changed;

	public EffectivePowerModeWatcher()
	{
		_callback = delegate(int mode, IntPtr _)
		{
			Current = mode;
			this.Changed?.Invoke(mode);
		};
		try
		{
			if (PowrProf.PowerRegisterForEffectivePowerModeNotifications(2u, _callback, IntPtr.Zero, out _handle) != 0)
			{
				_handle = IntPtr.Zero;
			}
		}
		catch (EntryPointNotFoundException)
		{
			_handle = IntPtr.Zero;
		}
	}

	public void Dispose()
	{
		if (_handle != IntPtr.Zero)
		{
			PowrProf.PowerUnregisterFromEffectivePowerModeNotifications(_handle);
		}
		_handle = IntPtr.Zero;
	}
}
