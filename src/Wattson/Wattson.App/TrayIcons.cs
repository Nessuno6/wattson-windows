using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace Wattson.App;

internal static class TrayIcons
{
	public readonly record struct BatteryLook(int Percent, bool Charging, bool Saver, bool Low);

	private static Color Ink
	{
		get
		{
			if (!NativeUi.SystemUsesLightTheme)
			{
				return Color.White;
			}
			return Color.FromArgb(26, 26, 26);
		}
	}

	public static Icon Battery(BatteryLook look)
	{
		int width = NativeUi.SmallIconSize.Width;
		using Bitmap bitmap = new Bitmap(width, width);
		using (Graphics graphics = Graphics.FromImage(bitmap))
		{
			graphics.SmoothingMode = SmoothingMode.AntiAlias;
			graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
			graphics.Clear(Color.Transparent);
			DrawBattery(graphics, new RectangleF(0f, 0f, width, width), look, Ink);
		}
		return ToIcon(bitmap);
	}

	public static void DrawBattery(Graphics g, RectangleF area, BatteryLook look, Color ink)
	{
		float width = area.Width;
		float num = Math.Max(1f, width / 16f);
		float num2 = width * 0.8f;
		float num3 = width * 0.5f;
		float num4 = area.X + (width - num2 - width * 0.1f) / 2f;
		float num5 = area.Y + (area.Height - num3) / 2f;
		RectangleF rectangleF = new RectangleF(num4 + num / 2f, num5 + num / 2f, num2 - num, num3 - num);
		float num6 = Math.Max(1.5f, width / 9f);
		using (GraphicsPath path = Rounded(rectangleF, num6))
		{
			using Pen pen = new Pen(Color.FromArgb(ink.A * 7 / 10, ink), num);
			g.DrawPath(pen, path);
		}
		RectangleF r = new RectangleF(num4 + num2 + num * 0.3f, num5 + num3 * 0.32f, width * 0.08f, num3 * 0.36f);
		using (GraphicsPath path2 = Rounded(r, r.Width / 2f))
		{
			using SolidBrush brush = new SolidBrush(Color.FromArgb(ink.A * 7 / 10, ink));
			g.FillPath(brush, path2);
		}
		float num7 = num * 1.6f;
		RectangleF rectangleF2 = RectangleF.Inflate(rectangleF, 0f - num7, 0f - num7);
		Color color = (look.Saver ? Color.FromArgb(255, 204, 0) : ((look.Low && !look.Charging) ? Color.FromArgb(232, 17, 35) : (look.Charging ? Color.FromArgb(16, 160, 64) : ink)));
		float num8 = Math.Clamp((float)look.Percent / 100f, 0f, 1f);
		if (num8 > 0f)
		{
			using GraphicsPath path3 = Rounded(new RectangleF(rectangleF2.X, rectangleF2.Y, Math.Max(rectangleF2.Width * num8, num), rectangleF2.Height), Math.Max(0.5f, num6 - num7));
			using SolidBrush brush2 = new SolidBrush(color);
			g.FillPath(brush2, path3);
		}
		if (look.Charging)
		{
			float num9 = rectangleF.X + rectangleF.Width / 2f;
			float num10 = rectangleF.Y + rectangleF.Height / 2f;
			float num11 = width * 0.62f;
			float num12 = num11 * 0.55f;
			PointF[] points = new PointF[6]
			{
				new PointF(num9 + num12 * 0.1f, num10 - num11 / 2f),
				new PointF(num9 - num12 / 2f, num10 + num11 * 0.08f),
				new PointF(num9 - num12 * 0.02f, num10 + num11 * 0.08f),
				new PointF(num9 - num12 * 0.1f, num10 + num11 / 2f),
				new PointF(num9 + num12 / 2f, num10 - num11 * 0.08f),
				new PointF(num9 + num12 * 0.02f, num10 - num11 * 0.08f)
			};
			CompositingMode compositingMode = g.CompositingMode;
			g.CompositingMode = CompositingMode.SourceCopy;
			using (Pen pen2 = new Pen(Color.Transparent, num * 1.6f)
			{
				LineJoin = LineJoin.Round
			})
			{
				g.DrawPolygon(pen2, points);
			}
			g.CompositingMode = compositingMode;
			using SolidBrush brush3 = new SolidBrush(ink);
			g.FillPolygon(brush3, points);
		}
	}

	public static Icon Number(string text, Color? tint = null)
	{
		int num = Math.Max(16, NativeUi.SmallIconSize.Width);
		using Bitmap bitmap = new Bitmap(num, num);
		using (Graphics graphics = Graphics.FromImage(bitmap))
		{
			graphics.Clear(Color.Transparent);
			graphics.SmoothingMode = SmoothingMode.HighQuality;
			graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
			graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
			Color color = tint ?? Ink;
			float num2 = (float)num * ((text.Length <= 2) ? 0.84f : 0.76f);
			float num3 = Math.Max(8f, (float)num * 0.46f);
			using StringFormat format = new StringFormat(StringFormat.GenericTypographic)
			{
				Alignment = StringAlignment.Center,
				LineAlignment = StringAlignment.Center,
				FormatFlags = (StringFormatFlags.NoWrap | StringFormatFlags.NoClip)
			};
			Font font = null;
			try
			{
				while (true)
				{
					font?.Dispose();
					font = new Font("Segoe UI", num2, FontStyle.Bold, GraphicsUnit.Pixel);
					if (graphics.MeasureString(text, font, int.MaxValue, format).Width <= (float)num - 0.5f || num2 <= num3)
					{
						break;
					}
					num2 -= 0.5f;
				}
				RectangleF layoutRectangle = new RectangleF(-1f, 0f, num + 2, (float)num + (float)num * 0.04f);
				using SolidBrush brush = new SolidBrush(color);
				graphics.DrawString(text, font, brush, layoutRectangle, format);
			}
			finally
			{
				font?.Dispose();
			}
		}
		return ToIcon(bitmap);
	}

	public static Icon Glyph(string glyph)
	{
		int width = NativeUi.SmallIconSize.Width;
		using Bitmap bitmap = new Bitmap(width, width);
		using (Graphics graphics = Graphics.FromImage(bitmap))
		{
			graphics.Clear(Color.Transparent);
			graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
			using Font font = new Font(Theme.IconFamily, (float)width * 0.78f, GraphicsUnit.Pixel);
			using SolidBrush brush = new SolidBrush(Ink);
			using StringFormat format = new StringFormat
			{
				Alignment = StringAlignment.Center,
				LineAlignment = StringAlignment.Center
			};
			graphics.DrawString(glyph, font, brush, new RectangleF(0f, 0f, width, width), format);
		}
		return ToIcon(bitmap);
	}

	public static string Compact(double value, bool signed = false)
	{
		double num = Math.Abs(value);
		string text = ((num < 9.95) ? num.ToString("0.0") : ((num < 999.5) ? num.ToString("0") : ((num / 1000.0).ToString("0.0") + "k")));
		if (text.EndsWith(".0") && num >= 1.0)
		{
			string text2 = text;
			text = text2.Substring(0, text2.Length - 2);
		}
		if (signed && num >= 0.05)
		{
			text = ((value > 0.0) ? "+" : "-") + text;
		}
		else if (!signed && value < 0.0 && num >= 0.05)
		{
			text = "-" + text;
		}
		return text;
	}

	public static string CompactRate(double mbps)
	{
		if (!(mbps >= 1000.0))
		{
			if (mbps >= 100.0)
			{
				return mbps.ToString("0");
			}
			return mbps.ToString("0.#");
		}
		return (mbps / 1000.0).ToString("0") + "G";
	}

	private static GraphicsPath Rounded(RectangleF r, float radius)
	{
		GraphicsPath graphicsPath = new GraphicsPath();
		float num = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));
		if (num <= 0.5f)
		{
			graphicsPath.AddRectangle(r);
			return graphicsPath;
		}
		graphicsPath.AddArc(r.X, r.Y, num, num, 180f, 90f);
		graphicsPath.AddArc(r.Right - num, r.Y, num, num, 270f, 90f);
		graphicsPath.AddArc(r.Right - num, r.Bottom - num, num, num, 0f, 90f);
		graphicsPath.AddArc(r.X, r.Bottom - num, num, num, 90f, 90f);
		graphicsPath.CloseFigure();
		return graphicsPath;
	}

	private static Icon ToIcon(Bitmap bitmap)
	{
		IntPtr hicon = bitmap.GetHicon();
		try
		{
			using Icon icon = Icon.FromHandle(hicon);
			return (Icon)icon.Clone();
		}
		finally
		{
			NativeUi.DestroyIcon(hicon);
		}
	}
}
