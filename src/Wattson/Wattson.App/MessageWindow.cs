using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Wattson.App;

internal sealed class MessageWindow : NativeWindow, IDisposable
{
	private readonly List<IntPtr> _powerRegistrations = new List<IntPtr>();

	private IntPtr _deviceRegistration;

	public event Action? DevicesChanged;

	public event Action? PowerChanged;

	public event Action? ThemeChanged;

	public event Action? DisplaysChanged;

	public MessageWindow()
	{
		CreateHandle(new CreateParams
		{
			Caption = "Wattson messages",
			Style = 0
		});
		_deviceRegistration = NativeUi.RegisterAllDeviceInterfaces(base.Handle);
		Guid[] array = new Guid[5]
		{
			NativeUi.AcDcPowerSource,
			NativeUi.BatteryPercentage,
			NativeUi.PowerSavingStatus,
			NativeUi.EnergySaverStatus,
			NativeUi.PowerSchemePersonality
		};
		for (int i = 0; i < array.Length; i++)
		{
			Guid setting = array[i];
			IntPtr intPtr = NativeUi.RegisterPowerSettingNotification(base.Handle, ref setting, 0);
			if (intPtr != IntPtr.Zero)
			{
				_powerRegistrations.Add(intPtr);
			}
		}
	}

	protected override void WndProc(ref Message m)
	{
		switch (m.Msg)
		{
		case 537:
		{
			int num2 = m.WParam.ToInt32();
			if (num2 == 7 || num2 == 32768 || num2 == 32772)
			{
				this.DevicesChanged?.Invoke();
			}
			break;
		}
		case 536:
		{
			int num = m.WParam.ToInt32();
			if (num == 10 || num == 32787)
			{
				this.PowerChanged?.Invoke();
			}
			m.Result = (IntPtr)1;
			return;
		}
		case 26:
			if (Marshal.PtrToStringUni(m.LParam) == "ImmersiveColorSet")
			{
				this.ThemeChanged?.Invoke();
			}
			break;
		case 126:
		case 736:
			this.DisplaysChanged?.Invoke();
			this.ThemeChanged?.Invoke();
			break;
		}
		base.WndProc(ref m);
	}

	public void Dispose()
	{
		if (_deviceRegistration != IntPtr.Zero)
		{
			NativeUi.UnregisterDeviceNotification(_deviceRegistration);
		}
		foreach (IntPtr powerRegistration in _powerRegistrations)
		{
			NativeUi.UnregisterPowerSettingNotification(powerRegistration);
		}
		_powerRegistrations.Clear();
		DestroyHandle();
	}
}
