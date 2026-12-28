using System;
using System.IO;

namespace Wattson.Core;

public static class AppPaths
{
	public static string Directory
	{
		get
		{
			string text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Wattson");
			System.IO.Directory.CreateDirectory(text);
			return text;
		}
	}
}
