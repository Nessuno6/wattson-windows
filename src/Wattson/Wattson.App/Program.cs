using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using Wattson.Core;

namespace Wattson.App;

internal static class Program
{
	[STAThread]
	private static int Main(string[] args)
	{
		if (args.Length == 2 && args[0] == "--render-preview")
		{
			return Preview.Run(args[1]);
		}
		if (args.Any((string a) => a.StartsWith("--", StringComparison.Ordinal)))
		{
			MessageBox.Show("Command-line readings are in WattsonCli.exe, next to Wattson.exe:\n\n  WattsonCli --dump\n  WattsonCli --json\n  WattsonCli --health", "Wattson", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
			return 1;
		}
		bool createdNew;
		using Mutex obj = new Mutex(initiallyOwned: true, "Local\\Wattson.Tray", out createdNew);
		EventWaitHandle eventWaitHandle = new EventWaitHandle(initialState: false, EventResetMode.AutoReset, "Local\\Wattson.Open");
		if (!createdNew)
		{
			eventWaitHandle.Set();
			return 0;
		}
		Application.EnableVisualStyles();
		Application.SetCompatibleTextRenderingDefault(defaultValue: false);
		Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
		Application.SetColorMode(SystemColorMode.System);
		Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
		Application.ThreadException += delegate(object _, ThreadExceptionEventArgs e)
		{
			LogError(e.Exception);
		};
		AppDomain.CurrentDomain.UnhandledException += delegate(object _, UnhandledExceptionEventArgs e)
		{
			LogError(e.ExceptionObject as Exception);
		};
		using TrayApp context = new TrayApp(eventWaitHandle);
		Application.Run(context);
		GC.KeepAlive(obj);
		return 0;
	}

	private static void LogError(Exception? error)
	{
		if (error == null)
		{
			return;
		}
		try
		{
			File.AppendAllText(Path.Combine(AppPaths.Directory, "error.log"), $"{DateTime.Now:O}\n{error}\n\n");
		}
		catch
		{
		}
	}
}
