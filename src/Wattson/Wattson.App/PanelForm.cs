using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace Wattson.App;

internal sealed class PanelForm : Form
{
	private readonly PanelCanvas _canvas;

	private readonly AppModel _model;

	private Point _anchor;

	public DateTime HiddenAt { get; private set; }

	protected override CreateParams CreateParams
	{
		get
		{
			CreateParams createParams = base.CreateParams;
			createParams.ExStyle |= 128;
			createParams.ClassStyle |= 131072;
			return createParams;
		}
	}

	public event Action? SettingsRequested;

	public event Action? CaptureRequested;

	public event Action? QuitRequested;

	public PanelForm(AppModel model)
	{
		_model = model;
		base.FormBorderStyle = FormBorderStyle.None;
		base.ShowInTaskbar = false;
		base.StartPosition = FormStartPosition.Manual;
		base.TopMost = true;
		base.KeyPreview = true;
		base.AutoScaleMode = AutoScaleMode.Dpi;
		Text = "Wattson";
		_canvas = new PanelCanvas(model)
		{
			Dock = DockStyle.Fill
		};
		_canvas.SettingsRequested += delegate
		{
			HidePanel();
			this.SettingsRequested?.Invoke();
		};
		_canvas.CaptureRequested += delegate
		{
			HidePanel();
			this.CaptureRequested?.Invoke();
		};
		_canvas.QuitRequested += delegate
		{
			this.QuitRequested?.Invoke();
		};
		_canvas.CloseRequested += HidePanel;
		_canvas.LayoutChanged += FitToContent;
		base.Controls.Add(_canvas);
		model.Changed += OnModelChanged;
	}

	protected override void OnHandleCreated(EventArgs e)
	{
		base.OnHandleCreated(e);
		NativeUi.RoundCorners(base.Handle);
	}

	private void OnModelChanged()
	{
		if (base.Visible)
		{
			_canvas.Rebuild();
		}
	}

	public void ShowAt(Point anchor)
	{
		_anchor = anchor;
		_canvas.ResetState();
		_canvas.ApplyTheme();
		_model.IsPresented = true;
		FitToContent();
		Show();
		Activate();
		NativeUi.SetForegroundWindow(base.Handle);
		_canvas.Focus();
	}

	internal Bitmap RenderPreview(bool dark, bool expand)
	{
		CreateControl();
		int width = (int)((float)(380 * base.DeviceDpi) / 96f);
		_canvas.MaxHeight = 4000;
		_canvas.Dock = DockStyle.None;
		_canvas.Size = new Size(width, 400);
		_canvas.PreparePreview(dark, expand);
		_canvas.Size = new Size(width, _canvas.ContentHeight);
		_canvas.Rebuild();
		Bitmap bitmap = new Bitmap(width, _canvas.ContentHeight, PixelFormat.Format24bppRgb);
		using Graphics g = Graphics.FromImage(bitmap);
		_canvas.Render(g);
		return bitmap;
	}

	public void HidePanel()
	{
		if (base.Visible)
		{
			HiddenAt = DateTime.Now;
			Hide();
			_model.IsPresented = false;
		}
	}

	protected override void OnDeactivate(EventArgs e)
	{
		base.OnDeactivate(e);
		if (base.OwnedForms.Length == 0)
		{
			Form activeForm = Form.ActiveForm;
			if (activeForm == null || !activeForm.Modal)
			{
				HidePanel();
			}
		}
	}

	protected override bool ProcessDialogKey(Keys keyData)
	{
		if (keyData == Keys.Escape)
		{
			HidePanel();
			return true;
		}
		return base.ProcessDialogKey(keyData);
	}

	private void FitToContent()
	{
		Screen screen = Screen.FromPoint(_anchor);
		Rectangle workingArea = screen.WorkingArea;
		Rectangle bounds = screen.Bounds;
		float num = (float)base.DeviceDpi / 96f;
		int num2 = (int)(12f * num);
		int num3 = (int)(380f * num);
		_canvas.MaxHeight = workingArea.Height - 2 * num2;
		int num4 = Math.Max((int)(160f * num), _canvas.DesiredHeight);
		int x;
		int y;
		if (workingArea.Bottom < bounds.Bottom)
		{
			x = Math.Clamp(_anchor.X - num3 / 2, workingArea.Left + num2, workingArea.Right - num3 - num2);
			y = workingArea.Bottom - num4 - num2;
		}
		else if (workingArea.Top > bounds.Top)
		{
			x = Math.Clamp(_anchor.X - num3 / 2, workingArea.Left + num2, workingArea.Right - num3 - num2);
			y = workingArea.Top + num2;
		}
		else if (workingArea.Left > bounds.Left)
		{
			x = workingArea.Left + num2;
			y = Math.Clamp(_anchor.Y - num4 / 2, workingArea.Top + num2, workingArea.Bottom - num4 - num2);
		}
		else
		{
			x = workingArea.Right - num3 - num2;
			y = Math.Clamp(_anchor.Y - num4 / 2, workingArea.Top + num2, workingArea.Bottom - num4 - num2);
		}
		Rectangle rectangle = new Rectangle(x, y, num3, num4);
		if (base.Bounds != rectangle)
		{
			base.Bounds = rectangle;
		}
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			_model.Changed -= OnModelChanged;
		}
		base.Dispose(disposing);
	}
}
