using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;
using Wattson.Core;
using Wattson.Core.Cpu;
using Wattson.Core.Power;
using Wattson.Core.PowerModes;
using Wattson.Core.Storage;
using Wattson.Core.Usb;
using Wattson.Core.Usb4;

namespace Wattson.App;

internal sealed class PanelCanvas : Control
{
	private enum Zone
	{
		Header,
		Body,
		Footer
	}

	private sealed record Op(Zone Zone, Action<Graphics> Draw);

	private sealed record Hit(Zone Zone, Rectangle Rect, string Id, Action Click);

	private sealed class Builder(PanelCanvas canvas, Zone zone, int width)
	{
		public int Y;

		public readonly int Width = width;

		public readonly int Pad = canvas.S(14f);

		public int Inner => width - 2 * Pad;

		private Theme T => canvas._theme;

		public void Add(Action<Graphics> draw)
		{
			canvas._ops.Add(new Op(zone, draw));
		}

		public void Click(Rectangle rect, string id, Action action)
		{
			canvas._hits.Add(new Hit(zone, rect, id, action));
		}

		public bool Hovered(string id)
		{
			return canvas._hover == id;
		}

		public int Measure(string text, Font font, int width, bool wrap)
		{
			string text2 = ((text.Length == 0) ? " " : text);
			lock (s_measureGraphics)
			{
				using StringFormat format = MakeStringFormat(wrap);
				return (int)Math.Ceiling(s_measureGraphics.MeasureString(text2, font, wrap ? Math.Max(width, 1) : int.MaxValue, format).Height) + 1;
			}
		}

		public int MeasureWidth(string text, Font font)
		{
			if (text.Length == 0)
			{
				return 0;
			}
			lock (s_measureGraphics)
			{
				using StringFormat format = MakeStringFormat(wrap: false);
				return (int)Math.Ceiling(s_measureGraphics.MeasureString(text, font, int.MaxValue, format).Width) + 2;
			}
		}

		public int Text(string text, Font font, Color color, int x, int y, int width, bool wrap = false, bool right = false, bool center = false)
		{
			int num = Measure(text, font, width, wrap);
			RectangleF rect = new RectangleF(x, y, Math.Max(width, 1) + ((!(right || center)) ? 4 : 0), num + 2);
			Add(delegate(Graphics g)
			{
				g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
				using SolidBrush brush = new SolidBrush(color);
				using StringFormat format = MakeStringFormat(wrap, right, center);
				g.DrawString(text, font, brush, rect, format);
			});
			return num;
		}

		public void Glyph(string glyph, Font font, Color color, Rectangle rect)
		{
			Add(delegate(Graphics g)
			{
				g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
				using SolidBrush brush = new SolidBrush(color);
				using StringFormat format = new StringFormat(StringFormat.GenericTypographic)
				{
					Alignment = StringAlignment.Center,
					LineAlignment = StringAlignment.Center,
					FormatFlags = (StringFormatFlags.NoWrap | StringFormatFlags.NoClip)
				};
				g.DrawString(glyph, font, brush, rect, format);
			});
		}

		public void Fill(Rectangle rect, Color color, int radius = 0)
		{
			Add(delegate(Graphics g)
			{
				using SolidBrush brush = new SolidBrush(color);
				if (radius <= 0)
				{
					g.FillRectangle(brush, rect);
					return;
				}
				g.SmoothingMode = SmoothingMode.AntiAlias;
				using GraphicsPath path = RoundedPath(rect, radius);
				g.FillPath(brush, path);
				g.SmoothingMode = SmoothingMode.None;
			});
		}

		public void Stroke(Rectangle rect, Color color, int radius)
		{
			Add(delegate(Graphics g)
			{
				g.SmoothingMode = SmoothingMode.AntiAlias;
				using Pen pen = new Pen(color, 1f);
				using GraphicsPath path = RoundedPath(rect, radius);
				g.DrawPath(pen, path);
				g.SmoothingMode = SmoothingMode.None;
			});
		}

		public void Divider(int y)
		{
			Fill(new Rectangle(0, y, width, 1), T.Divider);
		}
	}

	private sealed class Fonts : IDisposable
	{
		public float Scale { get; }

		public Font Caption { get; }

		public Font Body { get; }

		public Font BodyBold { get; }

		public Font Title { get; }

		public Font Small { get; }

		public Font SmallBold { get; }

		public Font Tiny { get; }

		public Font Headline { get; }

		public Font Unit { get; }

		public Font Percent { get; }

		public Font Icon { get; }

		public Font IconSmall { get; }

		public Font IconTiny { get; }

		public Fonts(float scale)
		{
			Scale = scale;
			string family = ((Theme.TextFamily == "Segoe UI") ? "Segoe UI Semibold" : Theme.TextFamily);
			Caption = Make(Theme.TextFamily, 10f, FontStyle.Bold);
			Body = Make(Theme.TextFamily, 12.5f);
			BodyBold = Make(family, 12.5f, (!(Theme.TextFamily == "Segoe UI")) ? FontStyle.Bold : FontStyle.Regular);
			Title = Make(family, 13f, (!(Theme.TextFamily == "Segoe UI")) ? FontStyle.Bold : FontStyle.Regular);
			Small = Make(Theme.TextFamily, 11.5f);
			SmallBold = Make(family, 11.5f, (!(Theme.TextFamily == "Segoe UI")) ? FontStyle.Bold : FontStyle.Regular);
			Tiny = Make(Theme.TextFamily, 10.5f);
			Headline = Make(Theme.DisplayFamily, 36f, FontStyle.Bold);
			Unit = Make(Theme.DisplayFamily, 18f, FontStyle.Bold);
			Percent = Make(Theme.DisplayFamily, 24f, FontStyle.Bold);
			Icon = Make(Theme.IconFamily, 15f);
			IconSmall = Make(Theme.IconFamily, 12.5f);
			IconTiny = Make(Theme.IconFamily, 11f);
			Font Make(string familyName, float px, FontStyle style = FontStyle.Regular)
			{
				return new Font(familyName, px * scale, style, GraphicsUnit.Pixel);
			}
		}

		public void Dispose()
		{
			Font[] array = new Font[13]
			{
				Caption, Body, BodyBold, Title, Small, SmallBold, Tiny, Headline, Unit, Percent,
				Icon, IconSmall, IconTiny
			};
			for (int i = 0; i < array.Length; i++)
			{
				array[i].Dispose();
			}
		}
	}

	private static readonly Bitmap s_measureBitmap = new Bitmap(1, 1);

	private static readonly Graphics s_measureGraphics = InitMeasureGraphics();

	public const int LogicalWidth = 380;

	private readonly AppModel _model;

	private Theme _theme = Theme.Current();

	private Fonts _fonts;

	private readonly List<Op> _ops = new List<Op>();

	private readonly List<Hit> _hits = new List<Hit>();

	private int _headerHeight;

	private int _bodyHeight;

	private int _footerHeight;

	private int _scroll;

	private string? _hover;

	private readonly HashSet<string> _expanded = new HashSet<string>();

	private readonly HashSet<string> _expandedDevices = new HashSet<string>();

	private readonly TextBox _search;

	private Rectangle _searchBox = Rectangle.Empty;

	private bool? _forcedDark;

	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public int MaxHeight { get; set; } = 800;

	public int DesiredHeight => Math.Min(MaxHeight, _headerHeight + _bodyHeight + _footerHeight);

	private float UiScale => (float)base.DeviceDpi / 96f;

	internal int ContentHeight => _headerHeight + _bodyHeight + _footerHeight;

	private int BodyTop => _headerHeight;

	private int BodyVisible => Math.Max(0, base.ClientSize.Height - _headerHeight - _footerHeight);

	private int FooterTop => base.ClientSize.Height - _footerHeight;

	public event Action? SettingsRequested;

	public event Action? CaptureRequested;

	public event Action? QuitRequested;

	public event Action? CloseRequested;

	public event Action? LayoutChanged;

	private static Graphics InitMeasureGraphics()
	{
		Graphics graphics = Graphics.FromImage(s_measureBitmap);
		graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
		return graphics;
	}

	private static StringFormat MakeStringFormat(bool wrap, bool right = false, bool center = false)
	{
		StringFormat stringFormat = new StringFormat(StringFormat.GenericTypographic);
		stringFormat.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoClip;
		if (!wrap)
		{
			stringFormat.FormatFlags |= StringFormatFlags.NoWrap;
			stringFormat.Trimming = StringTrimming.EllipsisCharacter;
		}
		stringFormat.Alignment = (right ? StringAlignment.Far : (center ? StringAlignment.Center : StringAlignment.Near));
		return stringFormat;
	}

	public PanelCanvas(AppModel model)
	{
		_model = model;
		_fonts = new Fonts(1f);
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		_search = new TextBox
		{
			BorderStyle = BorderStyle.None,
			Visible = false,
			PlaceholderText = "Search devices"
		};
		_search.TextChanged += delegate
		{
			Rebuild();
		};
		_search.KeyDown += delegate(object? _, KeyEventArgs e)
		{
			if (e.KeyCode == Keys.Escape)
			{
				e.SuppressKeyPress = true;
				if (_search.Text.Length > 0)
				{
					_search.Text = "";
				}
				else
				{
					this.CloseRequested?.Invoke();
				}
			}
		};
		base.Controls.Add(_search);
	}

	private int S(float value)
	{
		return (int)Math.Round(value * UiScale);
	}

	public void ApplyTheme()
	{
		bool? forcedDark = _forcedDark;
		Theme theme = ((!forcedDark.HasValue) ? Theme.Current() : new Theme(forcedDark == true));
		_theme = theme;
		Rebuild();
	}

	internal void PreparePreview(bool dark, bool expand)
	{
		_forcedDark = dark;
		_expanded.Clear();
		_expandedDevices.Clear();
		if (expand)
		{
			foreach (Card item2 in CardBuilder.Build(_model.Reading, _model.Settings))
			{
				_expanded.Add(item2.Id);
				foreach (var item3 in item2.Devices.Take(2))
				{
					UsbDevice item = item3.Device;
					_expandedDevices.Add("dev:" + item2.Id + ":" + item.Id);
				}
			}
		}
		ApplyTheme();
	}

	public void ResetState()
	{
		_scroll = 0;
		_search.Text = "";
	}

	protected override void OnDpiChangedAfterParent(EventArgs e)
	{
		base.OnDpiChangedAfterParent(e);
		Rebuild();
	}

	protected override void OnResize(EventArgs e)
	{
		base.OnResize(e);
		ClampScroll();
		PositionSearch();
	}

	public void Rebuild()
	{
		if (Math.Abs(_fonts.Scale - UiScale) > 0.01f)
		{
			_fonts.Dispose();
			_fonts = new Fonts(UiScale);
		}
		_ops.Clear();
		_hits.Clear();
		int width = Math.Max(base.ClientSize.Width, S(380f));
		Builder builder = new Builder(this, Zone.Header, width);
		BuildHeader(builder);
		_headerHeight = builder.Y;
		builder = new Builder(this, Zone.Body, width);
		BuildBody(builder);
		_bodyHeight = builder.Y;
		builder = new Builder(this, Zone.Footer, width);
		BuildFooter(builder);
		_footerHeight = builder.Y;
		ClampScroll();
		PositionSearch();
		_search.BackColor = _theme.Card;
		_search.ForeColor = _theme.Text;
		_search.Font = _fonts.Body;
		this.LayoutChanged?.Invoke();
		Invalidate();
	}

	private static GraphicsPath RoundedPath(Rectangle r, int radius)
	{
		GraphicsPath graphicsPath = new GraphicsPath();
		int num = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
		if (num <= 1)
		{
			graphicsPath.AddRectangle(r);
			return graphicsPath;
		}
		graphicsPath.AddArc(r.X, r.Y, num, num, 180f, 90f);
		graphicsPath.AddArc(r.Right - num - 1, r.Y, num, num, 270f, 90f);
		graphicsPath.AddArc(r.Right - num - 1, r.Bottom - num - 1, num, num, 0f, 90f);
		graphicsPath.AddArc(r.X, r.Bottom - num - 1, num, num, 90f, 90f);
		graphicsPath.CloseFigure();
		return graphicsPath;
	}

	private void BuildHeader(Builder b)
	{
		Theme theme = _theme;
		Fonts fonts = _fonts;
		PowerSnapshot power = _model.Reading.Power;
		b.Y = S(12f);
		string text = ((!power.HasBattery) ? "DESKTOP · NO BATTERY" : ((power.AcOnline == true) ? "PLUGGED IN" : "ON BATTERY"));
		if (power.EnergySaverOn)
		{
			text += " · ENERGY SAVER";
		}
		int num = S(28f);
		Rectangle rect = new Rectangle(b.Width - b.Pad - num + S(6f), b.Y - S(6f), num, num);
		Rectangle rect2 = new Rectangle(rect.X - num, rect.Y, num, num);
		b.Text(text, fonts.Caption, theme.Secondary, b.Pad, b.Y, rect2.X - b.Pad);
		IconButton(b, rect2, "\ue72c", "refresh", "Rescan", delegate
		{
			_model.Rescan();
		}, _model.IsScanning);
		IconButton(b, rect, "\ue713", "settings", "Settings", delegate
		{
			this.SettingsRequested?.Invoke();
		});
		b.Y += S(22f);
		BuildHeadline(b, power);
		if (_model.Settings.ShowBreakdown)
		{
			BuildBreakdown(b, power);
		}
		if (power.DrainingOnCharger)
		{
			Warning(b, "Battery draining on the charger: " + Format.SignedWatts(power.BatteryWatts.GetValueOrDefault()), "The charger is not keeping up with what the machine is drawing.");
		}
		if (power.BatteryCritical)
		{
			Warning(b, "Battery critical", "The battery reports a critical state.");
		}
		if (_model.Settings.ShowSparkline && _model.History.Count > 1)
		{
			BuildSparkline(b);
		}
		if (_model.Settings.ShowThrottle)
		{
			ThrottleSnapshot cpu = _model.Reading.Cpu;
			if (cpu != null)
			{
				BuildThrottle(b, cpu, power);
			}
		}
		if (_model.Settings.ShowPowerMode)
		{
			PowerModeState mode = _model.Reading.Mode;
			if (mode != null)
			{
				BuildPowerMode(b, mode, power);
			}
		}
		if (_model.Settings.ShowDevices && (_model.Reading.Usb.DeviceCount > 8 || _search.Text.Length > 0))
		{
			b.Y += S(4f);
			Rectangle rect3 = new Rectangle(b.Pad, b.Y, b.Inner, S(28f));
			b.Fill(rect3, theme.Card, S(6f));
			b.Stroke(rect3, theme.CardBorder, S(6f));
			b.Glyph("\ue721", fonts.IconSmall, theme.Tertiary, new Rectangle(rect3.X + S(6f), rect3.Y, S(16f), rect3.Height));
			_searchBox = new Rectangle(rect3.X + S(28f), rect3.Y + (rect3.Height - _fonts.Body.Height) / 2, rect3.Width - S(36f), _fonts.Body.Height);
			b.Y = rect3.Bottom + S(6f);
		}
		else
		{
			_searchBox = Rectangle.Empty;
		}
		b.Y += S(8f);
		b.Divider(b.Y);
		b.Y += S(8f);
	}

	private void BuildHeadline(Builder b, PowerSnapshot p)
	{
		Theme theme = _theme;
		Fonts fonts = _fonts;
		double? headlineWatts = p.HeadlineWatts;
		string text = ((!headlineWatts.HasValue) ? "—" : headlineWatts.GetValueOrDefault().ToString("0.00"));
		int num = b.MeasureWidth(text, fonts.Headline);
		int y = b.Y;
		int num2 = b.Text(text, fonts.Headline, theme.Text, b.Pad - S(2f), y, num + S(4f));
		int y2 = y + num2 - fonts.Unit.Height - S(5f);
		b.Text("W", fonts.Unit, theme.Secondary, b.Pad + num + S(4f), y2, S(30f));
		if (p.HasBattery)
		{
			int? batteryPercent = p.BatteryPercent;
			if (batteryPercent.HasValue)
			{
				int valueOrDefault = batteryPercent.GetValueOrDefault();
				int num3 = b.Pad + Math.Max(num + S(40f), S(170f));
				int width = b.Width - b.Pad - num3;
				RectangleF gaugeRect = new RectangleF(num3, y + S(8f), S(30f), S(30f));
				TrayIcons.BatteryLook look = new TrayIcons.BatteryLook(valueOrDefault, p.IsCharging, p.EnergySaverOn, valueOrDefault <= 10);
				Color ink = theme.Text;
				b.Add(delegate(Graphics g)
				{
					g.SmoothingMode = SmoothingMode.AntiAlias;
					TrayIcons.DrawBattery(g, gaugeRect, look, ink);
					g.SmoothingMode = SmoothingMode.None;
				});
				int num4 = num3 + S(36f);
				string text2 = valueOrDefault.ToString();
				int num5 = b.MeasureWidth(text2, fonts.Percent);
				b.Text(text2, fonts.Percent, theme.Text, num4, y + S(6f), num5 + S(2f));
				b.Text("%", fonts.Body, theme.Secondary, num4 + num5 + S(2f), y + S(16f), S(14f));
				string batteryState = p.BatteryState;
				if (batteryState != null)
				{
					b.Text(batteryState, fonts.Small, theme.Tertiary, num4 + num5 + S(18f), y + S(17f), Math.Max(S(10f), b.Width - b.Pad - (num4 + num5 + S(18f))));
				}
				List<string> list = new List<string>();
				double? batteryWatts;
				if (p.AcOnline == true)
				{
					batteryWatts = p.BatteryWatts;
					if (batteryWatts.HasValue)
					{
						double valueOrDefault2 = batteryWatts.GetValueOrDefault();
						if (Math.Abs(valueOrDefault2) > 0.05)
						{
							list.Add(Format.SignedWatts(valueOrDefault2));
						}
					}
				}
				string runtimeSummary = p.RuntimeSummary;
				if (runtimeSummary != null)
				{
					list.Add(runtimeSummary);
				}
				batteryWatts = p.TemperatureC;
				if (batteryWatts.HasValue)
				{
					double valueOrDefault3 = batteryWatts.GetValueOrDefault();
					list.Add($"{valueOrDefault3:0} °C");
				}
				int val = y + S(38f);
				if (list.Count > 0)
				{
					int num6 = b.Text(string.Join(" · ", list), fonts.Small, theme.Secondary, num3, y + S(38f), width);
					val = y + S(38f) + num6 + S(2f);
				}
				b.Y = Math.Max(y + num2, val);
				b.Y += b.Text((!headlineWatts.HasValue) ? "Nothing on this machine measures power" : p.HeadlineLabel, fonts.Tiny, theme.Tertiary, b.Pad, b.Y, b.Inner) + S(8f);
				return;
			}
		}
		b.Y = y + num2;
		b.Y += b.Text((!headlineWatts.HasValue) ? "Nothing on this machine measures power" : p.HeadlineLabel, fonts.Tiny, theme.Tertiary, b.Pad, b.Y, b.Inner) + S(8f);
	}

	private void BuildBreakdown(Builder b, PowerSnapshot p)
	{
		Theme theme = _theme;
		Fonts fonts = _fonts;
		List<(string, double, Color)> list = new List<(string, double, Color)>();
		double? packageWatts = p.Meters.PackageWatts;
		if (packageWatts.HasValue)
		{
			double valueOrDefault = packageWatts.GetValueOrDefault();
			list.Add(("CPU", valueOrDefault, theme.Accent));
		}
		packageWatts = p.Meters.MemoryWatts;
		if (packageWatts.HasValue)
		{
			double valueOrDefault2 = packageWatts.GetValueOrDefault();
			list.Add(("Memory", valueOrDefault2, theme.Purple));
		}
		foreach (GpuReading gpu in p.Gpus)
		{
			packageWatts = gpu.PowerWatts;
			if (packageWatts.HasValue)
			{
				double valueOrDefault3 = packageWatts.GetValueOrDefault();
				list.Add(((p.Gpus.Count > 1) ? gpu.Name : "GPU", valueOrDefault3, theme.Teal));
			}
		}
		double effectiveRestOfSystemWatts = p.EffectiveRestOfSystemWatts;
		if (effectiveRestOfSystemWatts > 0.05)
		{
			list.Add(("Rest of system", effectiveRestOfSystemWatts, theme.Tertiary));
		}
		packageWatts = p.BatteryWatts;
		if (packageWatts.HasValue)
		{
			double valueOrDefault4 = packageWatts.GetValueOrDefault();
			if (valueOrDefault4 > 0.05)
			{
				list.Add(("Into battery", valueOrDefault4, theme.Green));
			}
		}
		if (list.Count < 2 && !p.SystemWatts.HasValue)
		{
			return;
		}
		Rectangle bar = new Rectangle(b.Pad, b.Y, b.Inner, S(8f));
		double num = list.Sum<(string, double, Color)>(((string Label, double Watts, Color Color) s) => s.Watts);
		b.Fill(bar, theme.Track, S(4f));
		if (num > 0.0)
		{
			float num2 = bar.X;
			List<(RectangleF Rect, Color Color)> parts = new List<(RectangleF, Color)>();
			foreach (var item4 in list)
			{
				float num3 = (float)((double)bar.Width * item4.Item2 / num);
				parts.Add((new RectangleF(num2, bar.Y, num3, bar.Height), item4.Item3));
				num2 += num3;
			}
			int clipRadius = S(4f);
			b.Add(delegate(Graphics g)
			{
				g.SmoothingMode = SmoothingMode.AntiAlias;
				using GraphicsPath path = RoundedPath(bar, clipRadius);
				GraphicsState gstate = g.Save();
				g.SetClip(path, CombineMode.Intersect);
				foreach (var item5 in parts)
				{
					var (rectangleF, _) = item5;
					using SolidBrush brush = new SolidBrush(item5.Color);
					g.FillRectangle(brush, rectangleF.X, rectangleF.Y, rectangleF.Width + 0.5f, rectangleF.Height);
				}
				g.Restore(gstate);
				g.SmoothingMode = SmoothingMode.None;
			});
		}
		b.Y = bar.Bottom + S(6f);
		int num4 = b.Pad;
		int height = fonts.Small.Height;
		foreach (var item6 in list)
		{
			string item = item6.Item1;
			double item2 = item6.Item2;
			Color item3 = item6.Item3;
			string text = $"{item} {item2:0.0} W";
			int num5 = S(12f) + b.MeasureWidth(text, fonts.Small) + S(12f);
			if (num4 + num5 > b.Width - b.Pad && num4 > b.Pad)
			{
				num4 = b.Pad;
				b.Y += height + S(2f);
			}
			Rectangle rect = new Rectangle(num4, b.Y + height / 2 - S(3f), S(7f), S(7f));
			b.Fill(rect, item3, S(4f));
			b.Text(text, fonts.Small, theme.Secondary, num4 + S(11f), b.Y, num5);
			num4 += num5;
		}
		b.Y += height + S(8f);
	}

	private void Warning(Builder b, string title, string? detail)
	{
		Theme theme = _theme;
		b.Glyph("\ue7ba", _fonts.IconSmall, theme.Orange, new Rectangle(b.Pad, b.Y, S(14f), _fonts.Body.Height));
		b.Y += b.Text(title, _fonts.BodyBold, theme.Orange, b.Pad + S(20f), b.Y, b.Inner - S(20f), wrap: true);
		if (detail != null)
		{
			b.Y += b.Text(detail, _fonts.Small, theme.Secondary, b.Pad + S(20f), b.Y, b.Inner - S(20f), wrap: true);
		}
		b.Y += S(6f);
	}

	private void BuildSparkline(Builder b)
	{
		Theme theme = _theme;
		List<PowerSample> samples = _model.History.ToList();
		List<PowerSample> list = samples;
		TimeSpan timeSpan = list[list.Count - 1].At - samples[0].At;
		string text = ((timeSpan.TotalMinutes >= 1.0) ? $"LAST {Math.Max(1, (int)Math.Round(timeSpan.TotalMinutes))} MIN" : $"LAST {Math.Max(1, (int)timeSpan.TotalSeconds)} S");
		double num = samples.Max((PowerSample s) => Math.Abs(s.Watts));
		double value = samples.Min((PowerSample s) => Math.Abs(s.Watts));
		b.Text(text, _fonts.Caption, theme.Tertiary, b.Pad, b.Y, b.Inner / 2);
		b.Text($"{value:0.0}–{num:0.0} W", _fonts.Caption, theme.Tertiary, b.Pad + b.Inner / 2, b.Y, b.Inner / 2, wrap: false, right: true);
		b.Y += _fonts.Caption.Height + S(3f);
		Rectangle area = new Rectangle(b.Pad, b.Y, b.Inner, S(34f));
		List<PowerSample> list2 = samples;
		Color color = (list2[list2.Count - 1].FromBattery ? theme.Orange : theme.Accent);
		double top = Math.Max(num * 1.1, 1.0);
		PointF[] points = samples.Select((PowerSample s, int i) => new PointF((float)area.X + ((samples.Count == 1) ? 0f : ((float)i / (float)(samples.Count - 1) * (float)area.Width)), (float)((double)area.Bottom - Math.Abs(s.Watts) / top * (double)area.Height))).ToArray();
		b.Add(delegate(Graphics g)
		{
			g.SmoothingMode = SmoothingMode.AntiAlias;
			using GraphicsPath graphicsPath = new GraphicsPath();
			graphicsPath.AddLines(points);
			graphicsPath.AddLine(points[^1], new PointF(area.Right, area.Bottom));
			graphicsPath.AddLine(new PointF(area.Right, area.Bottom), new PointF(area.X, area.Bottom));
			graphicsPath.CloseFigure();
			using (LinearGradientBrush brush = new LinearGradientBrush(area, Color.FromArgb(70, color), Color.FromArgb(5, color), LinearGradientMode.Vertical))
			{
				g.FillPath(brush, graphicsPath);
			}
			using Pen pen = new Pen(color, Math.Max(1.2f, 1.5f * (float)base.DeviceDpi / 96f))
			{
				LineJoin = LineJoin.Round
			};
			if (points.Length > 1)
			{
				g.DrawLines(pen, points);
			}
			g.SmoothingMode = SmoothingMode.None;
		});
		b.Y = area.Bottom + S(10f);
	}

	private void BuildThrottle(Builder b, ThrottleSnapshot cpu, PowerSnapshot p)
	{
		Theme theme = _theme;
		Fonts fonts = _fonts;
		ThrottleLevel level = cpu.Level;
		Color color = level switch
		{
			ThrottleLevel.None => theme.Tertiary, 
			ThrottleLevel.Slight => theme.Secondary, 
			ThrottleLevel.Moderate => theme.Orange, 
			_ => theme.Red, 
		};
		b.Glyph("\uec4a", fonts.IconSmall, theme.Secondary, new Rectangle(b.Pad, b.Y, S(14f), fonts.Body.Height));
		b.Text("Throttling", fonts.Body, theme.Text, b.Pad + S(20f), b.Y, S(150f));
		b.Text(level.Label(), fonts.BodyBold, color, b.Pad, b.Y, b.Inner, wrap: false, right: true);
		b.Y += fonts.Body.Height + S(4f);
		double? achievedMHz = cpu.AchievedMHz;
		if (achievedMHz.HasValue)
		{
			double valueOrDefault = achievedMHz.GetValueOrDefault();
			achievedMHz = cpu.FractionOfCeiling;
			double num;
			if (!achievedMHz.HasValue)
			{
				double? baseMHz = cpu.BaseMHz;
				num = ((baseMHz.HasValue && baseMHz.GetValueOrDefault() > 0.0) ? Math.Min(1.0, valueOrDefault / cpu.BaseMHz.Value) : 0.0);
			}
			else
			{
				num = achievedMHz.GetValueOrDefault();
			}
			double value = num;
			Rectangle rect = new Rectangle(b.Pad, b.Y, b.Inner, S(5f));
			b.Fill(rect, theme.Track, S(3f));
			Rectangle rect2 = new Rectangle(rect.X, rect.Y, Math.Max(S(3f), (int)((double)rect.Width * Math.Clamp(value, 0.0, 1.0))), rect.Height);
			b.Fill(rect2, (level >= ThrottleLevel.Moderate) ? color : theme.Accent, S(3f));
			b.Y = rect.Bottom + S(4f);
			string text = Format.GHz(valueOrDefault);
			achievedMHz = cpu.CeilingMHz;
			object obj;
			if (achievedMHz.HasValue)
			{
				double valueOrDefault2 = achievedMHz.GetValueOrDefault();
				obj = " of " + Format.GHz(valueOrDefault2);
			}
			else
			{
				achievedMHz = cpu.BaseMHz;
				if (achievedMHz.HasValue)
				{
					double valueOrDefault3 = achievedMHz.GetValueOrDefault();
					obj = " (base " + Format.GHz(valueOrDefault3) + ")";
				}
				else
				{
					obj = "";
				}
			}
			string text2 = text + (string)obj;
			achievedMHz = cpu.BusyPercent;
			if (achievedMHz.HasValue)
			{
				double valueOrDefault4 = achievedMHz.GetValueOrDefault();
				text2 += $" · {valueOrDefault4:0}% busy";
			}
			string text3 = ThrottleReader.Reason(cpu, p, _model.Reading.Mode);
			if (text3 != null)
			{
				text2 = text2 + " · " + Format.LowercaseFirst(text3);
			}
			b.Y += b.Text(text2, fonts.Tiny, theme.Secondary, b.Pad, b.Y, b.Inner, wrap: true);
		}
		foreach (GpuReading gpu in p.Gpus)
		{
			List<string> limitingReasons = gpu.LimitingReasons;
			achievedMHz = gpu.GraphicsMHz;
			if (!achievedMHz.HasValue)
			{
				continue;
			}
			double valueOrDefault5 = achievedMHz.GetValueOrDefault();
			achievedMHz = gpu.UtilizationPercent;
			if (!achievedMHz.HasValue || !(achievedMHz.GetValueOrDefault() < 20.0) || limitingReasons.Count != 0)
			{
				string obj2 = $"{gpu.Name}: {valueOrDefault5 / 1000.0:0.00} GHz";
				achievedMHz = gpu.MaxGraphicsMHz;
				object obj3;
				if (achievedMHz.HasValue)
				{
					double valueOrDefault6 = achievedMHz.GetValueOrDefault();
					obj3 = $" of {valueOrDefault6 / 1000.0:0.00}";
				}
				else
				{
					obj3 = "";
				}
				string text4 = obj2 + (string)obj3;
				achievedMHz = gpu.UtilizationPercent;
				if (achievedMHz.HasValue)
				{
					double valueOrDefault7 = achievedMHz.GetValueOrDefault();
					text4 += $" · {valueOrDefault7:0}% busy";
				}
				achievedMHz = gpu.TemperatureC;
				if (achievedMHz.HasValue)
				{
					double valueOrDefault8 = achievedMHz.GetValueOrDefault();
					text4 += $" · {valueOrDefault8:0} °C";
				}
				if (limitingReasons.Count > 0)
				{
					text4 = text4 + " · held back by " + string.Join(", ", limitingReasons);
				}
				b.Y += b.Text(text4, fonts.Tiny, limitingReasons.Any((string l) => l.StartsWith("heat")) ? theme.Orange : theme.Secondary, b.Pad, b.Y, b.Inner, wrap: true);
			}
		}
		b.Y += S(10f);
	}

	private void BuildPowerMode(Builder b, PowerModeState mode, PowerSnapshot p)
	{
		Theme theme = _theme;
		Fonts fonts = _fonts;
		if (mode.OverlayAvailable)
		{
			b.Glyph("\uec0a", fonts.IconSmall, theme.Secondary, new Rectangle(b.Pad, b.Y, S(14f), fonts.Body.Height));
			string text = "Power mode";
			if (mode.Overlay == Overlay.BetterPerformance)
			{
				text += " · better performance";
			}
			string effective = mode.Effective;
			bool flag = effective != null;
			if (flag)
			{
				flag = ((effective == "Game mode" || effective == "Energy saver") ? true : false);
			}
			if (flag)
			{
				text = text + " · " + effective.ToLowerInvariant() + " in effect";
			}
			b.Text(text, fonts.Body, theme.Text, b.Pad + S(20f), b.Y, b.Inner - S(20f));
			b.Y += fonts.Body.Height + S(5f);
			(Overlay, string)[] array = new(Overlay, string)[3]
			{
				(Overlay.BestEfficiency, "Efficiency"),
				(Overlay.Balanced, "Balanced"),
				(Overlay.BestPerformance, "Performance")
			};
			Rectangle rect = new Rectangle(b.Pad, b.Y, b.Inner, S(26f));
			b.Fill(rect, theme.Track, S(6f));
			int num = rect.Width / array.Length;
			for (int i = 0; i < array.Length; i++)
			{
				(Overlay, string) tuple = array[i];
				Overlay overlay = tuple.Item1;
				string item = tuple.Item2;
				Rectangle rect2 = new Rectangle(rect.X + i * num + S(2f), rect.Y + S(2f), num - S(4f), rect.Height - S(4f));
				bool flag2 = mode.Overlay == overlay;
				string id = "mode:" + overlay;
				if (flag2)
				{
					b.Fill(rect2, theme.Accent, S(5f));
				}
				else if (b.Hovered(id))
				{
					b.Fill(rect2, theme.Hover, S(5f));
				}
				b.Text(item, flag2 ? fonts.BodyBold : fonts.Body, flag2 ? theme.OnAccent : theme.Text, rect2.X, rect2.Y + (rect2.Height - fonts.Body.Height) / 2, rect2.Width, wrap: false, right: false, center: true);
				b.Click(rect2, id, delegate
				{
					_model.SetPowerMode(overlay);
				});
			}
			b.Y = rect.Bottom + S(8f);
		}
		else
		{
			string schemeName = mode.SchemeName;
			if (schemeName != null)
			{
				b.Glyph("\uec0a", fonts.IconSmall, theme.Secondary, new Rectangle(b.Pad, b.Y, S(14f), fonts.Body.Height));
				b.Text("Power plan: " + schemeName, fonts.Body, theme.Text, b.Pad + S(20f), b.Y, b.Inner - S(20f));
				b.Y += fonts.Body.Height + S(8f);
			}
		}
		if (p.HasBattery)
		{
			uint? energySaverThresholdDc = mode.EnergySaverThresholdDc;
			if (energySaverThresholdDc.HasValue)
			{
				uint valueOrDefault = energySaverThresholdDc.GetValueOrDefault();
				bool always = valueOrDefault >= 100;
				b.Glyph("\ue8be", fonts.IconSmall, p.EnergySaverOn ? theme.Yellow : theme.Secondary, new Rectangle(b.Pad, b.Y, S(14f), fonts.Body.Height));
				b.Text("Energy saver always on battery", fonts.Body, theme.Text, b.Pad + S(20f), b.Y, b.Inner - S(70f));
				Rectangle rect3 = new Rectangle(b.Width - b.Pad - S(40f), b.Y - S(1f), S(40f), S(20f));
				Toggle(b, rect3, always, "saver", delegate
				{
					_model.SetEnergySaverAlways(!always);
				});
				b.Y += fonts.Body.Height + S(2f);
				string text2 = (p.EnergySaverOn ? "On now" : "Off now") + (always ? "" : $" · turns on by itself at {valueOrDefault}%");
				b.Y += b.Text(text2, fonts.Tiny, theme.Tertiary, b.Pad + S(20f), b.Y, b.Inner - S(20f)) + S(6f);
				goto IL_0693;
			}
		}
		if (p.EnergySaverOn)
		{
			b.Y += b.Text("Energy saver is on", fonts.Small, theme.Yellow, b.Pad + S(20f), b.Y, b.Inner - S(20f)) + S(6f);
		}
		goto IL_0693;
		IL_0693:
		string powerModeError = _model.PowerModeError;
		if (powerModeError != null)
		{
			b.Y += b.Text(powerModeError, fonts.Tiny, theme.Red, b.Pad, b.Y, b.Inner, wrap: true) + S(6f);
		}
	}

	private void Toggle(Builder b, Rectangle rect, bool on, string id, Action action)
	{
		Theme theme = _theme;
		b.Fill(rect, on ? theme.Accent : (b.Hovered(id) ? theme.Hover : theme.Card), rect.Height / 2);
		if (!on)
		{
			b.Stroke(rect, theme.Tertiary, rect.Height / 2);
		}
		int num = S(12f);
		Rectangle rect2 = new Rectangle(on ? (rect.Right - num - S(4f)) : (rect.X + S(4f)), rect.Y + (rect.Height - num) / 2, num, num);
		b.Fill(rect2, on ? theme.OnAccent : theme.Secondary, num / 2);
		b.Click(rect, id, action);
	}

	private void IconButton(Builder b, Rectangle rect, string glyph, string id, string tip, Action action, bool dim = false)
	{
		if (b.Hovered(id))
		{
			b.Fill(rect, _theme.Hover, S(5f));
		}
		b.Glyph(glyph, _fonts.Icon, dim ? _theme.Tertiary : _theme.Secondary, rect);
		b.Click(rect, id, action);
	}

	private void BuildBody(Builder b)
	{
		Theme theme = _theme;
		Fonts fonts = _fonts;
		b.Y = 0;
		if (_model.Settings.ShowDevices)
		{
			List<Card> cards = CardBuilder.Build(_model.Reading, _model.Settings);
			string text = _search.Text;
			List<Card> list = CardBuilder.Filter(cards, text);
			if (list.Count == 0)
			{
				b.Y += b.Text((text.Length == 0) ? "Nothing connected" : ("No device matches “" + text + "”"), fonts.Body, theme.Secondary, b.Pad, b.Y, b.Inner) + S(8f);
			}
			foreach (Card item in list)
			{
				BuildCard(b, item);
			}
		}
		if (_model.Settings.ShowPortSummary)
		{
			string portSummary = _model.Reading.PortSummary;
			if (portSummary != null)
			{
				b.Y += b.Text(portSummary, fonts.Tiny, theme.Tertiary, b.Pad, b.Y + S(2f), b.Inner, wrap: true) + S(6f);
			}
		}
		b.Y += S(4f);
	}

	private void BuildCard(Builder b, Card card)
	{
		Theme t = _theme;
		Fonts fonts = _fonts;
		int y = b.Y;
		int num = S(10f);
		int num2 = b.Pad + num;
		int num3 = b.Inner - 2 * num;
		int count = _ops.Count;
		bool flag = _expanded.Contains(card.Id);
		bool num4 = card.Rows.Count > 0 || card.NamingDevice != null || card.HostRouter != null;
		int num5 = y + num;
		b.Glyph(color: (card.Warnings.Count > 0) ? t.Orange : ((card.Role == CardRole.Thunderbolt) ? t.Yellow : t.Accent), glyph: Glyph.For(card.Icon), font: fonts.Icon, rect: new Rectangle(num2, num5, S(18f), fonts.Title.Height));
		int num6 = num2 + S(26f);
		int num7 = ((card.Trailing != null) ? (b.MeasureWidth(card.Trailing, fonts.Small) + S(6f)) : 0);
		int num8 = (num4 ? S(16f) : 0);
		b.Text(card.Title, fonts.Title, t.Text, num6, num5, num3 - S(26f) - num7 - num8);
		if (card.Trailing != null)
		{
			b.Text(card.Trailing, fonts.Small, t.Secondary, num2 + num3 - num8 - num7, num5 + S(1f), num7);
		}
		if (num4)
		{
			b.Glyph(flag ? "\ue70e" : "\ue70d", fonts.IconTiny, t.Tertiary, new Rectangle(num2 + num3 - num8, num5, num8, fonts.Title.Height));
		}
		num5 += fonts.Title.Height + S(2f);
		num5 += b.Text(card.Subtitle, fonts.Small, t.Secondary, num6, num5, num3 - S(26f));
		if (card.Detail != null)
		{
			num5 += S(1f) + b.Text(card.Detail, fonts.Small, t.Tertiary, num6, num5 + S(1f), num3 - S(26f));
		}
		Rectangle rect = new Rectangle(b.Pad, y, b.Inner, num5 - y + S(4f));
		if (num4)
		{
			b.Click(rect, "card:" + card.Id, delegate
			{
				Toggle(_expanded, card.Id);
			});
		}
		foreach (string warning in card.Warnings)
		{
			num5 += S(4f);
			b.Glyph("\ue7ba", fonts.IconTiny, t.Orange, new Rectangle(num6, num5, S(12f), fonts.Small.Height));
			num5 += b.Text(warning, fonts.Small, t.Orange, num6 + S(16f), num5, num3 - S(42f), wrap: true);
		}
		if (flag)
		{
			num5 += S(8f);
			foreach (var row in card.Rows)
			{
				string item = row.Label;
				string item2 = row.Value;
				num5 = Row(b, item, item2, num6, num5, num3 - S(26f));
			}
			UsbDevice namingDevice = card.NamingDevice;
			if (namingDevice != null)
			{
				num5 = Inspector(b, namingDevice, num6, num5, num3 - S(26f), includeLink: true);
			}
			if (card.HostRouter != null && card.OffersUsb4Read)
			{
				num5 = Usb4Button(b, num6, num5, num3 - S(26f));
			}
		}
		foreach (var router in card.Routers)
		{
			Usb4Router item3 = router.Router;
			int item4 = router.Depth;
			num5 += S(6f);
			int num9 = num6 + S(14f) * (item4 - 1);
			b.Glyph("\ue945", fonts.IconTiny, t.Secondary, new Rectangle(num9, num5, S(12f), fonts.Small.Height));
			num5 += b.Text(item3.DisplayName, fonts.SmallBold, t.Text, num9 + S(16f), num5, num3 - (num9 - num6) - S(42f));
			string text = item3.Link?.Summary;
			if (text != null)
			{
				int num10 = num5;
				string state = item3.Link.State;
				num5 = num10 + b.Text(text + ((state != null) ? (", " + state) : ""), fonts.Tiny, t.Secondary, num9 + S(16f), num5, num3 - (num9 - num6) - S(42f));
			}
			string text2 = item3.Link?.TunnelSummary;
			if (text2 != null)
			{
				num5 += b.Text("Carrying " + text2, fonts.Tiny, t.Tertiary, num9 + S(16f), num5, num3 - (num9 - num6) - S(42f), wrap: true);
			}
			if (item3.Link == null)
			{
				num5 += b.Text(item3.KindLabel, fonts.Tiny, t.Tertiary, num9 + S(16f), num5, num3 - (num9 - num6) - S(42f));
			}
		}
		if (card.Devices.Count > 0)
		{
			num5 += S(6f);
			foreach (var device in card.Devices)
			{
				UsbDevice item5 = device.Device;
				int item6 = device.Depth;
				num5 = DeviceRow(b, card, item5, item6, num6, num5, num3 - S(26f));
			}
		}
		num5 += num;
		Rectangle cardRect = new Rectangle(b.Pad, y, b.Inner, num5 - y);
		string hoverId = "card:" + card.Id;
		_ops.Insert(count, new Op(Zone.Body, delegate(Graphics g)
		{
			g.SmoothingMode = SmoothingMode.AntiAlias;
			using GraphicsPath path = RoundedPath(cardRect, S(8f));
			using SolidBrush brush = new SolidBrush((_hover == hoverId) ? Theme.Blend(t.Card, t.Hover, 0.6) : t.Card);
			g.FillPath(brush, path);
			using Pen pen = new Pen((card.Warnings.Count > 0) ? Theme.Blend(t.CardBorder, t.Orange, 0.45) : t.CardBorder);
			g.DrawPath(pen, path);
			g.SmoothingMode = SmoothingMode.None;
		}));
		b.Y = num5 + S(8f);
	}

	private int Row(Builder b, string label, string value, int x, int y, int width)
	{
		int num = S(86f);
		b.Text(label, _fonts.Small, _theme.Tertiary, x, y, num - S(6f));
		int val = b.Text(value, _fonts.Small, _theme.Text, x + num, y, width - num, wrap: true);
		return y + Math.Max(val, _fonts.Small.Height) + S(3f);
	}

	private int DeviceRow(Builder b, Card card, UsbDevice device, int depth, int x, int y, int width)
	{
		Theme theme = _theme;
		Fonts fonts = _fonts;
		string id = "dev:" + card.Id + ":" + device.Id;
		bool num = _expandedDevices.Contains(id);
		int num2 = S(14f) * depth;
		int num3 = y;
		int num4 = fonts.Small.Height + S(6f);
		Rectangle rect = new Rectangle(x - S(4f), num3, width + S(8f), num4);
		if (b.Hovered(id))
		{
			b.Fill(rect, theme.Hover, S(4f));
		}
		b.Glyph(color: (device.ProblemCode.HasValue || device.Verdict != null || device.AltModeFailure != null) ? theme.Orange : theme.Secondary, glyph: Glyph.For(CardBuilder.IconFor(device)), font: fonts.IconTiny, rect: new Rectangle(x + num2, num3 + S(3f), S(12f), fonts.Small.Height));
		string text = device.LinkSummary ?? "";
		int num5 = ((text.Length > 0) ? (b.MeasureWidth(text, fonts.Tiny) + S(4f)) : 0);
		string text2 = device.Name + ((_model.Settings.ShowVendors && device.Vendor != null && !device.VendorFromTable && !device.Name.Contains(device.Vendor, StringComparison.OrdinalIgnoreCase)) ? (" · " + device.Vendor) : "");
		b.Text(text2, fonts.Small, theme.Text, x + num2 + S(18f), num3 + S(3f), width - num2 - S(18f) - num5);
		if (text.Length > 0)
		{
			b.Text(text, fonts.Tiny, theme.Tertiary, x + width - num5, num3 + S(4f), num5, wrap: false, right: true);
		}
		b.Click(rect, id, delegate
		{
			Toggle(_expandedDevices, id);
		});
		y += num4;
		if (num)
		{
			y = Inspector(b, device, x + num2 + S(18f), y + S(2f), width - num2 - S(18f), includeLink: true) + S(4f);
		}
		return y;
	}

	private int Inspector(Builder b, UsbDevice device, int x, int y, int width, bool includeLink)
	{
		Theme theme = _theme;
		Fonts fonts = _fonts;
		foreach (var (text, list) in CardBuilder.Inspector(device))
		{
			if (!includeLink && text == "Link" && list.All<(string, string)>(delegate((string Label, string Value) r)
			{
				var (text2, _) = r;
				return (text2 == "Speed" || text2 == "Version") ? true : false;
			}))
			{
				continue;
			}
			y += S(2f);
			y += b.Text(text.ToUpperInvariant(), fonts.Caption, theme.Tertiary, x, y, width) + S(2f);
			foreach (var item3 in list)
			{
				string item = item3.Item1;
				string item2 = item3.Item2;
				y = Row(b, item, item2, x, y, width);
			}
		}
		List<VolumeInfo> list2 = _model.Reading.VolumesOn(device);
		if (list2.Count > 0)
		{
			y += S(2f);
			y += b.Text("VOLUMES", fonts.Caption, theme.Tertiary, x, y, width) + S(2f);
			foreach (VolumeInfo item4 in list2)
			{
				y = VolumeRow(b, device, item4, x, y, width);
			}
			string ejectError = _model.EjectError;
			if (ejectError != null)
			{
				y += b.Text(ejectError, fonts.Tiny, theme.Red, x, y, width, wrap: true) + S(2f);
			}
		}
		List<ConnectionEvent> list3 = _model.Log.History(device.PersistentKey);
		y += S(2f);
		y += b.Text("HISTORY", fonts.Caption, theme.Tertiary, x, y, width) + S(2f);
		if (list3.Count == 0)
		{
			y += b.Text($"Attached since before {_model.Log.WatchingSince:t}, when Wattson started watching.", fonts.Tiny, theme.Secondary, x, y, width, wrap: true) + S(2f);
		}
		foreach (ConnectionEvent item5 in list3.Take(5))
		{
			y = Row(b, item5.Connected ? "Connected" : "Removed", item5.TimeLabel, x, y, width);
		}
		if (!device.HasStableIdentity)
		{
			y += b.Text("No serial number: this history follows the port, not the device.", fonts.Tiny, theme.Tertiary, x, y, width, wrap: true) + S(2f);
		}
		return y + S(2f);
	}

	private int VolumeRow(Builder b, UsbDevice device, VolumeInfo volume, int x, int y, int width)
	{
		Theme theme = _theme;
		Fonts fonts = _fonts;
		int num = S(110f);
		string text = volume.DisplayName + " (" + volume.Root?.TrimEnd('\\') + ")";
		b.Text(text, fonts.SmallBold, theme.Text, x, y, width - num);
		b.Text(volume.Summary + ((volume.FileSystem != null) ? (" · " + volume.FileSystem) : ""), fonts.Tiny, theme.Secondary, x, y + fonts.SmallBold.Height, width - num);
		Rectangle rect = new Rectangle(x + width - num + S(4f), y + S(2f), S(50f), S(22f));
		Rectangle rect2 = new Rectangle(rect.Right + S(6f), rect.Y, S(50f), S(22f));
		Pill(b, rect, "Open", "open:" + volume.Id, delegate
		{
			AppModel.Reveal(volume);
		});
		bool ejecting = _model.Ejecting.Contains(volume.Id);
		Pill(b, rect2, ejecting ? "…" : "Eject", "eject:" + volume.Id, delegate
		{
			if (!ejecting)
			{
				_model.Eject(device, volume);
			}
		});
		return y + Math.Max(S(28f), fonts.SmallBold.Height + fonts.Tiny.Height + S(4f));
	}

	private void Pill(Builder b, Rectangle rect, string text, string id, Action action)
	{
		Theme theme = _theme;
		b.Fill(rect, b.Hovered(id) ? theme.Hover : theme.Background, S(5f));
		b.Stroke(rect, theme.CardBorder, S(5f));
		b.Text(text, _fonts.Small, theme.Text, rect.X, rect.Y + (rect.Height - _fonts.Small.Height) / 2, rect.Width, wrap: false, right: false, center: true);
		b.Click(rect, id, action);
	}

	private int Usb4Button(Builder b, int x, int y, int width)
	{
		Theme theme = _theme;
		Fonts fonts = _fonts;
		y += S(4f);
		string text = (_model.Usb4Busy ? "Reading link details…" : "Read link details (asks for administrator)");
		Rectangle rect = new Rectangle(x, y, Math.Min(width, b.MeasureWidth(text, fonts.Small) + S(24f)), S(24f));
		Pill(b, rect, text, "usb4read", delegate
		{
			if (!_model.Usb4Busy && MessageBox.Show(FindForm(), "Windows only lets an administrator read the USB4 drivers' own trace events, which is where link speed, lane width and tunnels are reported.\n\nWattson will run WattsonCli --usb4 once, elevated. It opens a trace session for a few seconds, saves what the drivers report to\n" + Usb4Rundown.FilePath + "\nand exits. Nothing is installed and nothing keeps running.", "Read USB4 / Thunderbolt link details", MessageBoxButtons.OKCancel, MessageBoxIcon.Asterisk) == DialogResult.OK)
			{
				_model.ReadUsb4Details();
			}
		});
		y = rect.Bottom + S(4f);
		string usb4Error = _model.Usb4Error;
		if (usb4Error != null)
		{
			y += b.Text(usb4Error, fonts.Tiny, theme.Red, x, y, width, wrap: true) + S(2f);
		}
		return y;
	}

	private void BuildFooter(Builder b)
	{
		b.Divider(0);
		b.Y = S(6f);
		if (_model.Settings.ShowDebugOptions)
		{
			MenuItem(b, "Capture raw hardware data…", null, "capture", delegate
			{
				this.CaptureRequested?.Invoke();
			});
		}
		MenuItem(b, "Settings…", null, "menu-settings", delegate
		{
			this.SettingsRequested?.Invoke();
		});
		MenuItem(b, "Quit Wattson", null, "quit", delegate
		{
			this.QuitRequested?.Invoke();
		});
		b.Y += S(6f);
	}

	private void MenuItem(Builder b, string text, string? trailing, string id, Action action)
	{
		Rectangle rect = new Rectangle(S(5f), b.Y, b.Width - S(10f), S(28f));
		if (b.Hovered(id))
		{
			b.Fill(rect, _theme.Hover, S(5f));
		}
		b.Text(text, _fonts.Body, _theme.Text, rect.X + S(10f), rect.Y + (rect.Height - _fonts.Body.Height) / 2, rect.Width - S(20f));
		if (trailing != null)
		{
			b.Text(trailing, _fonts.Small, _theme.Tertiary, rect.X, rect.Y + (rect.Height - _fonts.Small.Height) / 2, rect.Width - S(10f), wrap: false, right: true);
		}
		b.Click(rect, id, action);
		b.Y = rect.Bottom;
	}

	private void Toggle(HashSet<string> set, string id)
	{
		if (!set.Add(id))
		{
			set.Remove(id);
		}
		Rebuild();
	}

	private void ClampScroll()
	{
		int max = Math.Max(0, _bodyHeight - BodyVisible);
		_scroll = Math.Clamp(_scroll, 0, max);
	}

	private void PositionSearch()
	{
		if (_searchBox.IsEmpty)
		{
			if (_search.Visible)
			{
				_search.Visible = false;
			}
			return;
		}
		_search.Bounds = _searchBox;
		if (!_search.Visible)
		{
			_search.Visible = true;
		}
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Render(e.Graphics);
	}

	internal void Render(Graphics g)
	{
		g.Clear(_theme.Background);
		Rectangle clip = new Rectangle(0, BodyTop, base.ClientSize.Width, BodyVisible);
		GraphicsState gstate = g.Save();
		g.SetClip(clip);
		g.TranslateTransform(0f, BodyTop - _scroll);
		foreach (Op item in _ops.Where((Op o) => o.Zone == Zone.Body))
		{
			item.Draw(g);
		}
		g.Restore(gstate);
		if (_bodyHeight - _scroll > BodyVisible + 1)
		{
			Rectangle rect = new Rectangle(0, clip.Bottom - S(18f), base.ClientSize.Width, S(18f));
			using LinearGradientBrush brush = new LinearGradientBrush(rect, Color.FromArgb(0, _theme.Background), _theme.Background, LinearGradientMode.Vertical);
			g.FillRectangle(brush, rect.X, rect.Y + 1, rect.Width, rect.Height - 1);
		}
		foreach (Op item2 in _ops.Where((Op o) => o.Zone == Zone.Header))
		{
			item2.Draw(g);
		}
		gstate = g.Save();
		g.TranslateTransform(0f, FooterTop);
		foreach (Op item3 in _ops.Where((Op o) => o.Zone == Zone.Footer))
		{
			item3.Draw(g);
		}
		g.Restore(gstate);
	}

	private Hit? HitAt(Point point)
	{
		Zone zone;
		Point pt;
		if (point.Y < BodyTop)
		{
			zone = Zone.Header;
			pt = point;
		}
		else if (point.Y >= FooterTop)
		{
			zone = Zone.Footer;
			pt = new Point(point.X, point.Y - FooterTop);
		}
		else
		{
			zone = Zone.Body;
			pt = new Point(point.X, point.Y - BodyTop + _scroll);
		}
		for (int num = _hits.Count - 1; num >= 0; num--)
		{
			if (_hits[num].Zone == zone && _hits[num].Rect.Contains(pt))
			{
				return _hits[num];
			}
		}
		return null;
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);
		Hit hit = HitAt(e.Location);
		string text = hit?.Id;
		Cursor = ((hit != null) ? Cursors.Hand : Cursors.Default);
		if (!(text == _hover))
		{
			_hover = text;
			Invalidate();
		}
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		base.OnMouseLeave(e);
		if (_hover != null)
		{
			_hover = null;
			Invalidate();
		}
	}

	protected override void OnMouseClick(MouseEventArgs e)
	{
		base.OnMouseClick(e);
		if (e.Button == MouseButtons.Left)
		{
			HitAt(e.Location)?.Click();
			Rebuild();
		}
	}

	protected override void OnMouseWheel(MouseEventArgs e)
	{
		base.OnMouseWheel(e);
		int scroll = _scroll;
		_scroll -= e.Delta * S(48f) / 120;
		ClampScroll();
		if (_scroll != scroll)
		{
			_hover = HitAt(e.Location)?.Id;
			Invalidate();
		}
	}

	protected override bool IsInputKey(Keys keyData)
	{
		if ((uint)(keyData - 33) > 1u && keyData != Keys.Up && keyData != Keys.Down)
		{
			return base.IsInputKey(keyData);
		}
		return true;
	}

	protected override void OnKeyDown(KeyEventArgs e)
	{
		base.OnKeyDown(e);
		int num = e.KeyCode switch
		{
			Keys.Down => S(40f), 
			Keys.Up => -S(40f), 
			Keys.Next => BodyVisible - S(40f), 
			Keys.Prior => -(BodyVisible - S(40f)), 
			_ => 0, 
		};
		if (e.KeyCode == Keys.Escape)
		{
			this.CloseRequested?.Invoke();
		}
		if (num != 0)
		{
			_scroll += num;
			ClampScroll();
			Invalidate();
		}
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			_fonts.Dispose();
		}
		base.Dispose(disposing);
	}
}
