using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Wattson.Core;

namespace Wattson.App;

internal sealed record UpdateRelease(
	Version Version,
	string TagName,
	string ReleaseNotes,
	string HtmlUrl,
	string? DownloadUrl,
	string? AssetName);

internal sealed class UpdateChecker : IDisposable
{
	public const string RepoOwner = "Nessuno6";
	public const string RepoName = "wattson-windows";
	public const string RepoUrl = "https://github.com/" + RepoOwner + "/" + RepoName;
	private const string LatestReleaseApi = "https://api.github.com/repos/" + RepoOwner + "/" + RepoName + "/releases/latest";

	private static readonly TimeSpan CheckInterval = TimeSpan.FromHours(24);
	private static readonly HttpClient Http = CreateHttpClient();

	private readonly AppModel _model;
	private readonly SynchronizationContext _ui;
	private readonly Action<UpdateRelease> _onUpdateAvailable;
	private readonly Action<Notice> _onNotice;
	private readonly Action _onRequestQuit;
	private readonly System.Windows.Forms.Timer _pollTimer;

	private bool _checking;
	private UpdateRelease? _latestRelease;
	private UpdateDialog? _dialog;

	public static Version CurrentVersion =>
		typeof(UpdateChecker).Assembly.GetName().Version ?? new Version(1, 0, 0);

	public UpdateRelease? AvailableUpdate => _latestRelease;

	public UpdateChecker(
		AppModel model,
		SynchronizationContext ui,
		Action<UpdateRelease> onUpdateAvailable,
		Action<Notice> onNotice,
		Action onRequestQuit)
	{
		_model = model;
		_ui = ui;
		_onUpdateAvailable = onUpdateAvailable;
		_onNotice = onNotice;
		_onRequestQuit = onRequestQuit;

		_pollTimer = new System.Windows.Forms.Timer
		{
			Interval = (int)TimeSpan.FromHours(1).TotalMilliseconds
		};
		_pollTimer.Tick += delegate
		{
			CheckIfDue();
		};
		_pollTimer.Start();

		// Perform initial check shortly after startup if 24 hours have elapsed
		Task.Delay(TimeSpan.FromSeconds(15)).ContinueWith(delegate
		{
			_ui.Post(delegate
			{
				CheckIfDue();
			}, null);
		});
	}

	private static HttpClient CreateHttpClient()
	{
		HttpClient client = new HttpClient
		{
			Timeout = TimeSpan.FromSeconds(30)
		};
		client.DefaultRequestHeaders.UserAgent.ParseAdd("Wattson-Windows/" + CurrentVersion.ToString(3));
		client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
		return client;
	}

	public void CheckIfDue()
	{
		Settings settings = _model.Settings;
		if (!settings.AutoCheckUpdates)
		{
			return;
		}
		DateTime? last = settings.LastUpdateCheckUtc;
		if (last.HasValue && DateTime.UtcNow - last.Value < CheckInterval)
		{
			return;
		}
		_ = CheckForUpdatesAsync(interactive: false);
	}

	public async Task CheckForUpdatesAsync(bool interactive)
	{
		if (_checking)
		{
			return;
		}
		_checking = true;
		try
		{
			UpdateRelease? release = await FetchLatestReleaseAsync().ConfigureAwait(false);
			_ui.Post(delegate
			{
				_model.Settings.LastUpdateCheckUtc = DateTime.UtcNow;
				_model.Settings.Save();

				if (release == null)
				{
					if (interactive)
					{
						MessageBox.Show(
							"No published releases were found on GitHub yet.",
							"Wattson Updates",
							MessageBoxButtons.OK,
							MessageBoxIcon.Information);
					}
					return;
				}

				Version current = Normalize(CurrentVersion);
				Version remote = Normalize(release.Version);

				if (remote > current)
				{
					_latestRelease = release;
					_onUpdateAvailable(release);

					if (interactive)
					{
						ShowUpdateDialog(release);
					}
					else if (!string.Equals(_model.Settings.SkippedUpdateVersion, release.TagName, StringComparison.OrdinalIgnoreCase))
					{
						_onNotice(new Notice(
							"update",
							$"Wattson {release.TagName} is available",
							"Click to view release notes and update",
							"\ue896"));
					}
				}
				else if (interactive)
				{
					MessageBox.Show(
						$"You're up to date.\n\nWattson for Windows v{current.ToString(3)} is the latest version.",
						"Wattson Updates",
						MessageBoxButtons.OK,
						MessageBoxIcon.Information);
				}
			}, null);
		}
		catch (Exception ex)
		{
			if (interactive)
			{
				string msg = ex.Message;
				_ui.Post(delegate
				{
					MessageBox.Show(
						"Could not check for updates:\n\n" + msg,
						"Wattson Updates",
						MessageBoxButtons.OK,
						MessageBoxIcon.Warning);
				}, null);
			}
		}
		finally
		{
			_checking = false;
		}
	}

	public void ShowAvailableUpdateDialog()
	{
		if (_latestRelease != null)
		{
			ShowUpdateDialog(_latestRelease);
		}
		else
		{
			_ = CheckForUpdatesAsync(interactive: true);
		}
	}

	private void ShowUpdateDialog(UpdateRelease release)
	{
		if (_dialog != null && !_dialog.IsDisposed)
		{
			_dialog.Activate();
			return;
		}
		_dialog = new UpdateDialog(release, _model.Settings, _onRequestQuit);
		_dialog.Show();
		_dialog.Activate();
	}

	private static async Task<UpdateRelease?> FetchLatestReleaseAsync()
	{
		using HttpResponseMessage response = await Http.GetAsync(LatestReleaseApi).ConfigureAwait(false);
		if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
		{
			return null;
		}
		response.EnsureSuccessStatusCode();
		string json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
		using JsonDocument doc = JsonDocument.Parse(json);
		JsonElement root = doc.RootElement;

		string tag = root.TryGetProperty("tag_name", out JsonElement tagEl) ? (tagEl.GetString() ?? "") : "";
		if (!TryParseTagVersion(tag, out Version version))
		{
			return null;
		}
		string body = root.TryGetProperty("body", out JsonElement bodyEl) ? (bodyEl.GetString() ?? "") : "";
		string htmlUrl = root.TryGetProperty("html_url", out JsonElement urlEl) ? (urlEl.GetString() ?? RepoUrl + "/releases") : RepoUrl + "/releases";

		string? downloadUrl = null;
		string? assetName = null;
		if (root.TryGetProperty("assets", out JsonElement assetsEl) && assetsEl.ValueKind == JsonValueKind.Array)
		{
			foreach (JsonElement asset in assetsEl.EnumerateArray())
			{
				string name = asset.TryGetProperty("name", out JsonElement nEl) ? (nEl.GetString() ?? "") : "";
				string url = asset.TryGetProperty("browser_download_url", out JsonElement dEl) ? (dEl.GetString() ?? "") : "";
				if (name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(url))
				{
					downloadUrl = url;
					assetName = name;
					break;
				}
			}
		}

		return new UpdateRelease(version, tag, body, htmlUrl, downloadUrl, assetName);
	}

	private static bool TryParseTagVersion(string tag, out Version version)
	{
		string cleaned = tag.Trim().TrimStart('v', 'V');
		int dash = cleaned.IndexOf('-');
		if (dash > 0)
		{
			cleaned = cleaned.Substring(0, dash);
		}
		return Version.TryParse(cleaned, out version!);
	}

	private static Version Normalize(Version v)
	{
		return new Version(
			Math.Max(v.Major, 0),
			Math.Max(v.Minor, 0),
			Math.Max(v.Build, 0));
	}

	internal static async Task DownloadAndInstallAsync(
		UpdateRelease release,
		IProgress<int> progress,
		Action onRequestQuit)
	{
		if (string.IsNullOrEmpty(release.DownloadUrl))
		{
			Process.Start(new ProcessStartInfo(release.HtmlUrl) { UseShellExecute = true });
			return;
		}

		string tagSafe = release.TagName.TrimStart('v', 'V').Replace('/', '_').Replace('\\', '_');
		string zipPath = Path.Combine(Path.GetTempPath(), $"wattson-update-{tagSafe}.zip");
		string extractDir = Path.Combine(Path.GetTempPath(), $"wattson-update-{tagSafe}");

		if (File.Exists(zipPath))
		{
			File.Delete(zipPath);
		}
		if (Directory.Exists(extractDir))
		{
			Directory.Delete(extractDir, recursive: true);
		}

		using (HttpResponseMessage resp = await Http.GetAsync(release.DownloadUrl, HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false))
		{
			resp.EnsureSuccessStatusCode();
			long? total = resp.Content.Headers.ContentLength;
			using Stream input = await resp.Content.ReadAsStreamAsync().ConfigureAwait(false);
			using FileStream output = File.Create(zipPath);
			byte[] buffer = new byte[81920];
			long copied = 0;
			int read;
			while ((read = await input.ReadAsync(buffer, 0, buffer.Length).ConfigureAwait(false)) > 0)
			{
				await output.WriteAsync(buffer, 0, read).ConfigureAwait(false);
				copied += read;
				if (total.HasValue && total.Value > 0)
				{
					progress.Report((int)Math.Min(100, copied * 100L / total.Value));
				}
			}
		}

		ZipFile.ExtractToDirectory(zipPath, extractDir, overwriteFiles: true);

		// Handle archives that either contain files at root or inside a single subfolder
		string sourceDir = extractDir;
		if (!File.Exists(Path.Combine(sourceDir, "Wattson.exe")))
		{
			string[] subdirs = Directory.GetDirectories(extractDir);
			if (subdirs.Length == 1 && File.Exists(Path.Combine(subdirs[0], "Wattson.exe")))
			{
				sourceDir = subdirs[0];
			}
		}

		if (!File.Exists(Path.Combine(sourceDir, "Wattson.exe")) || !File.Exists(Path.Combine(sourceDir, "Wattson.dll")))
		{
			throw new InvalidOperationException("Downloaded update archive does not contain Wattson.exe and Wattson.dll.");
		}

		string targetDir = AppContext.BaseDirectory.TrimEnd('\\', '/');
		int pid = Environment.ProcessId;
		string scriptPath = Path.Combine(Path.GetTempPath(), "wattson-apply-update.cmd");

		string script =
			"@echo off\r\n" +
			"setlocal\r\n" +
			":wait\r\n" +
			$"tasklist /FI \"PID eq {pid}\" 2>NUL | find /I \"{pid}\" >NUL\r\n" +
			"if not errorlevel 1 (\r\n" +
			"  timeout /t 1 /nobreak >NUL\r\n" +
			"  goto wait\r\n" +
			")\r\n" +
			$"xcopy /E /Y /I \"{sourceDir}\\*\" \"{targetDir}\\\" >NUL\r\n" +
			$"start \"\" \"{Path.Combine(targetDir, "Wattson.exe")}\"\r\n" +
			$"rmdir /S /Q \"{extractDir}\" 2>NUL\r\n" +
			$"del /Q \"{zipPath}\" 2>NUL\r\n" +
			"del /Q \"%~f0\" 2>NUL\r\n";

		File.WriteAllText(scriptPath, script);

		Process.Start(new ProcessStartInfo("cmd.exe", $"/C \"{scriptPath}\"")
		{
			UseShellExecute = false,
			CreateNoWindow = true,
			WindowStyle = ProcessWindowStyle.Hidden
		});

		onRequestQuit();
	}

	public void Dispose()
	{
		_pollTimer.Stop();
		_pollTimer.Dispose();
		if (_dialog != null && !_dialog.IsDisposed)
		{
			_dialog.Dispose();
		}
	}
}

internal sealed class UpdateDialog : Form
{
	private readonly UpdateRelease _release;
	private readonly Settings _settings;
	private readonly Action _onRequestQuit;
	private readonly ProgressBar _progress;
	private readonly Label _status;
	private readonly Button _installButton;

	public UpdateDialog(UpdateRelease release, Settings settings, Action onRequestQuit)
	{
		_release = release;
		_settings = settings;
		_onRequestQuit = onRequestQuit;

		Text = "Wattson Update Available";
		Icon = TrayApp.AppIcon;
		FormBorderStyle = FormBorderStyle.FixedDialog;
		MaximizeBox = false;
		MinimizeBox = false;
		StartPosition = FormStartPosition.CenterScreen;
		AutoScaleMode = AutoScaleMode.Dpi;
		Font = new Font(Theme.TextFamily, 9.5f);
		ClientSize = new Size(480, 340);
		Padding = new Padding(14);

		string current = UpdateChecker.CurrentVersion.ToString(3);
		Label header = new Label
		{
			Text = $"Wattson for Windows {release.TagName} is available (installed: v{current})",
			Font = new Font(Theme.TextFamily, 10.5f, FontStyle.Bold),
			Dock = DockStyle.Top,
			AutoSize = true,
			Padding = new Padding(0, 0, 0, 8)
		};

		TextBox notes = new TextBox
		{
			Multiline = true,
			ReadOnly = true,
			ScrollBars = ScrollBars.Vertical,
			Dock = DockStyle.Fill,
			Text = string.IsNullOrWhiteSpace(release.ReleaseNotes)
				? "No release notes provided."
				: release.ReleaseNotes.Replace("\r\n", "\n").Replace("\n", "\r\n"),
			BackColor = SystemColors.Window
		};

		_status = new Label
		{
			Text = release.DownloadUrl != null
				? "Ready to download " + (release.AssetName ?? "update package") + "."
				: "Download this update from GitHub Releases.",
			Dock = DockStyle.Bottom,
			AutoSize = true,
			ForeColor = SystemColors.GrayText,
			Padding = new Padding(0, 6, 0, 4)
		};

		_progress = new ProgressBar
		{
			Dock = DockStyle.Bottom,
			Height = 16,
			Minimum = 0,
			Maximum = 100,
			Visible = false
		};

		FlowLayoutPanel buttons = new FlowLayoutPanel
		{
			Dock = DockStyle.Bottom,
			FlowDirection = FlowDirection.RightToLeft,
			AutoSize = true,
			Padding = new Padding(0, 10, 0, 0)
		};

		_installButton = new Button
		{
			Text = release.DownloadUrl != null ? "Download && Install" : "Open Release Page",
			AutoSize = true
		};
		_installButton.Click += async delegate
		{
			await InstallAsync();
		};

		Button releasePage = new Button
		{
			Text = "View on GitHub",
			AutoSize = true
		};
		releasePage.Click += delegate
		{
			Process.Start(new ProcessStartInfo(_release.HtmlUrl) { UseShellExecute = true });
		};

		Button skip = new Button
		{
			Text = "Skip Version",
			AutoSize = true
		};
		skip.Click += delegate
		{
			_settings.SkippedUpdateVersion = _release.TagName;
			_settings.Save();
			Close();
		};

		Button later = new Button
		{
			Text = "Later",
			AutoSize = true
		};
		later.Click += delegate
		{
			Close();
		};

		buttons.Controls.Add(_installButton);
		buttons.Controls.Add(later);
		buttons.Controls.Add(skip);
		buttons.Controls.Add(releasePage);

		Controls.Add(notes);
		Controls.Add(header);
		Controls.Add(_progress);
		Controls.Add(_status);
		Controls.Add(buttons);
	}

	protected override void OnHandleCreated(EventArgs e)
	{
		base.OnHandleCreated(e);
		NativeUi.DarkTitleBar(Handle, !NativeUi.AppsUseLightTheme);
	}

	private async Task InstallAsync()
	{
		_installButton.Enabled = false;
		_progress.Visible = true;
		_progress.Value = 0;
		_status.Text = "Downloading update…";
		Progress<int> progress = new Progress<int>(delegate(int pct)
		{
			_progress.Value = Math.Clamp(pct, 0, 100);
			_status.Text = $"Downloading update… {pct}%";
		});

		try
		{
			await UpdateChecker.DownloadAndInstallAsync(_release, progress, delegate
			{
				BeginInvoke(_onRequestQuit);
			});
		}
		catch (Exception ex)
		{
			_installButton.Enabled = true;
			_progress.Visible = false;
			_status.Text = "Update failed.";
			MessageBox.Show(this, "Could not install update:\n\n" + ex.Message, "Wattson Update", MessageBoxButtons.OK, MessageBoxIcon.Warning);
		}
	}
}
