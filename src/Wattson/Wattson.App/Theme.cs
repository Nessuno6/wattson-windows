using System;
using System.Drawing;
using System.Drawing.Text;
using System.Linq;

namespace Wattson.App;

internal sealed class Theme
{
	public bool Dark { get; }

	public Color Background { get; }

	public Color Card { get; }

	public Color CardBorder { get; }

	public Color Divider { get; }

	public Color Text { get; }

	public Color Secondary { get; }

	public Color Tertiary { get; }

	public Color Hover { get; }

	public Color Pressed { get; }

	public Color Accent { get; }

	public Color OnAccent { get; }

	public Color Track { get; }

	public Color Orange { get; }

	public Color Red { get; }

	public Color Green { get; }

	public Color Teal { get; }

	public Color Purple { get; }

	public Color Yellow { get; }

	public static string TextFamily { get; } = "Segoe UI";

	public static string DisplayFamily { get; } = "Segoe UI";

	public static string IconFamily { get; } = Installed("Segoe Fluent Icons") ? "Segoe Fluent Icons" : "Segoe MDL2 Assets";

	private static bool Installed(string family)
	{
		using InstalledFontCollection installedFontCollection = new InstalledFontCollection();
		return installedFontCollection.Families.Any((FontFamily f) => f.Name.Equals(family, StringComparison.OrdinalIgnoreCase));
	}

	public Theme(bool dark)
	{
		Dark = dark;
		Accent = NativeUi.AccentColor;
		if (dark)
		{
			Background = Color.FromArgb(32, 32, 32);
			Card = Color.FromArgb(43, 43, 43);
			CardBorder = Color.FromArgb(58, 58, 58);
			Divider = Color.FromArgb(56, 56, 56);
			Text = Color.FromArgb(255, 255, 255);
			Secondary = Color.FromArgb(200, 200, 200);
			Tertiary = Color.FromArgb(145, 145, 145);
			Hover = Color.FromArgb(52, 52, 52);
			Pressed = Color.FromArgb(46, 46, 46);
			Track = Color.FromArgb(70, 70, 70);
			Orange = Color.FromArgb(252, 160, 72);
			Red = Color.FromArgb(255, 120, 120);
			Green = Color.FromArgb(108, 203, 95);
			Teal = Color.FromArgb(76, 194, 196);
			Purple = Color.FromArgb(180, 160, 255);
			Yellow = Color.FromArgb(255, 214, 10);
			Accent = Lighten(Accent, 0.5);
		}
		else
		{
			Background = Color.FromArgb(243, 243, 243);
			Card = Color.FromArgb(251, 251, 251);
			CardBorder = Color.FromArgb(229, 229, 229);
			Divider = Color.FromArgb(225, 225, 225);
			Text = Color.FromArgb(26, 26, 26);
			Secondary = Color.FromArgb(96, 96, 96);
			Tertiary = Color.FromArgb(138, 138, 138);
			Hover = Color.FromArgb(234, 234, 234);
			Pressed = Color.FromArgb(226, 226, 226);
			Track = Color.FromArgb(218, 218, 218);
			Orange = Color.FromArgb(202, 92, 0);
			Red = Color.FromArgb(196, 43, 28);
			Green = Color.FromArgb(15, 123, 15);
			Teal = Color.FromArgb(3, 131, 135);
			Purple = Color.FromArgb(135, 100, 184);
			Yellow = Color.FromArgb(200, 150, 0);
		}
		OnAccent = ((Luminance(Accent) > 0.55) ? Color.Black : Color.White);
	}

	public static Theme Current()
	{
		return new Theme(!NativeUi.AppsUseLightTheme);
	}

	private static double Luminance(Color c)
	{
		return (0.2126 * (double)(int)c.R + 0.7152 * (double)(int)c.G + 0.0722 * (double)(int)c.B) / 255.0;
	}

	private static Color Lighten(Color c, double amount)
	{
		return Color.FromArgb(c.A, (int)((double)(int)c.R + (double)(255 - c.R) * amount), (int)((double)(int)c.G + (double)(255 - c.G) * amount), (int)((double)(int)c.B + (double)(255 - c.B) * amount));
	}

	public static Color Blend(Color a, Color b, double t)
	{
		return Color.FromArgb((int)((double)(int)a.A + (double)(b.A - a.A) * t), (int)((double)(int)a.R + (double)(b.R - a.R) * t), (int)((double)(int)a.G + (double)(b.G - a.G) * t), (int)((double)(int)a.B + (double)(b.B - a.B) * t));
	}
}
