using System;
using System.Drawing;
using System.Windows.Forms;

namespace Wattson.App;

internal sealed class ToastForm : Form
{
	private readonly Timer _timer = new Timer
	{
		Interval = 6000
	};

	private Notice? _notice;

	private Theme _theme = Theme.Current();

	protected override bool ShowWithoutActivation => true;

	protected override CreateParams CreateParams
	{
		get
		{
			CreateParams createParams = base.CreateParams;
			createParams.ExStyle |= 134217864;
			createParams.ClassStyle |= 131072;
			return createParams;
		}
	}

	public event Action? Clicked;

	public ToastForm()
	{
		base.FormBorderStyle = FormBorderStyle.None;
		base.ShowInTaskbar = false;
		base.StartPosition = FormStartPosition.Manual;
		base.TopMost = true;
		base.AutoScaleMode = AutoScaleMode.Dpi;
		DoubleBuffered = true;
		_timer.Tick += delegate
		{
			_timer.Stop();
			Hide();
		};
		base.Click += delegate
		{
			Hide();
			this.Clicked?.Invoke();
		};
	}

	protected override void OnHandleCreated(EventArgs e)
	{
		base.OnHandleCreated(e);
		NativeUi.RoundCorners(base.Handle);
	}

	public void Present(Notice notice)
	{
		_notice = notice;
		_theme = Theme.Current();
		float num = (float)base.DeviceDpi / 96f;
		int num2 = (int)(340f * num);
		using Font font = new Font(Theme.TextFamily, 13f * num, FontStyle.Bold, GraphicsUnit.Pixel);
		using Font font2 = new Font(Theme.TextFamily, 12f * num, GraphicsUnit.Pixel);
		int width = num2 - (int)(56f * num);
		int num3 = (int)(14f * num) + TextRenderer.MeasureText(notice.Title, font, new Size(width, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPadding).Height;
		string detail = notice.Detail;
		int num4 = num3 + ((detail != null) ? ((int)(3f * num) + TextRenderer.MeasureText(detail, font2, new Size(width, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPadding).Height) : 0) + (int)(14f * num);
		Rectangle rectangle = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1920, 1080);
		int num5 = (int)(12f * num);
		base.Bounds = new Rectangle(rectangle.Right - num2 - num5, rectangle.Bottom - num4 - num5, num2, num4);
		BackColor = _theme.Background;
		Invalidate();
		if (!base.Visible)
		{
			Show();
		}
		_timer.Stop();
		_timer.Interval = (notice.Pending ? 11000 : (notice.Urgent ? 10000 : 6000));
		_timer.Start();
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Notice notice = _notice;
		if ((object)notice == null)
		{
			return;
		}
		Graphics graphics = e.Graphics;
		float num = (float)base.DeviceDpi / 96f;
		graphics.Clear(_theme.Background);
		using Pen pen = new Pen(_theme.CardBorder);
		graphics.DrawRectangle(pen, 0, 0, base.Width - 1, base.Height - 1);
		using Font font = new Font(Theme.IconFamily, 18f * num, GraphicsUnit.Pixel);
		using Font font2 = new Font(Theme.TextFamily, 13f * num, FontStyle.Bold, GraphicsUnit.Pixel);
		using Font font3 = new Font(Theme.TextFamily, 12f * num, GraphicsUnit.Pixel);
		int num2 = (int)(14f * num);
		TextRenderer.DrawText(graphics, notice.Glyph, font, new Rectangle(num2, num2, (int)(24f * num), (int)(24f * num)), notice.Urgent ? _theme.Orange : _theme.Accent, TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
		int num3 = (int)(48f * num);
		int width = base.Width - num3 - num2;
		TextFormatFlags flags = TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding;
		int height = TextRenderer.MeasureText(notice.Title, font2, new Size(width, int.MaxValue), flags).Height;
		TextRenderer.DrawText(graphics, notice.Title, font2, new Rectangle(num3, num2, width, height), _theme.Text, flags);
		string detail = notice.Detail;
		if (detail != null)
		{
			TextRenderer.DrawText(graphics, detail, font3, new Rectangle(num3, num2 + height + (int)(3f * num), width, base.Height), _theme.Secondary, flags);
		}
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			_timer.Dispose();
		}
		base.Dispose(disposing);
	}
}
