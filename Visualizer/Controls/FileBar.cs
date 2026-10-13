using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Platform.Storage;

namespace PADD.Visualizer.Controls
{
	/// <summary>
	/// A path box with "Browse..." and "Load" buttons, and a status line.
	/// </summary>
	public class FileBar : DockPanel
	{
		readonly TextBox pathBox;
		readonly TextBlock status;
		readonly string[] extensions;

		/// <summary>Raised when the user asks to load the file in the path box.</summary>
		public event Func<string, Task> LoadRequested;

		public string Path
		{
			get => pathBox.Text;
			set => pathBox.Text = value;
		}

		public FileBar(string hint, params string[] extensions)
		{
			this.extensions = extensions;
			Margin = new Avalonia.Thickness(6);
			var browse = new Button() { Content = "Browse...", Margin = new Avalonia.Thickness(6, 0, 0, 0) };
			var load = new Button() { Content = "Load", Margin = new Avalonia.Thickness(6, 0, 0, 0) };
			pathBox = new TextBox() { PlaceholderText = hint };
			status = new TextBlock() { Margin = new Avalonia.Thickness(0, 4, 0, 0), TextWrapping = Avalonia.Media.TextWrapping.Wrap };

			var row = new DockPanel();
			DockPanel.SetDock(load, Dock.Right);
			DockPanel.SetDock(browse, Dock.Right);
			row.Children.Add(load);
			row.Children.Add(browse);
			row.Children.Add(pathBox);

			DockPanel.SetDock(row, Dock.Top);
			Children.Add(row);
			Children.Add(status);

			browse.Click += async (s, e) => await browseAsync();
			load.Click += async (s, e) => await loadAsync();
			pathBox.KeyDown += async (s, e) =>
			{
				if (e.Key == Avalonia.Input.Key.Enter)
					await loadAsync();
			};
		}

		public void setStatus(string text) => status.Text = text;

		public async Task loadAsync()
		{
			var path = Path?.Trim().Trim('"');
			if (string.IsNullOrEmpty(path) || !File.Exists(path))
			{
				setStatus("File not found: " + path);
				return;
			}
			if (LoadRequested != null)
				await LoadRequested(path);
		}

		async Task browseAsync()
		{
			var storage = TopLevel.GetTopLevel(this)?.StorageProvider;
			if (storage == null || !storage.CanOpen)
			{
				setStatus("File dialogs are not available here; type the path instead.");
				return;
			}
			try
			{
				var options = new FilePickerOpenOptions()
				{
					AllowMultiple = false,
					FileTypeFilter = new[] { new FilePickerFileType("Problem files") { Patterns = extensions.Select(e => "*" + e).ToList() } }
				};
				var startFolder = Directory.Exists(System.IO.Path.GetDirectoryName(Path ?? "")) ? System.IO.Path.GetDirectoryName(Path) : Benchmarks.Folder;
				if (startFolder != null)
					options.SuggestedStartLocation = await storage.TryGetFolderFromPathAsync(startFolder);

				var files = await storage.OpenFilePickerAsync(options);
				var file = files.FirstOrDefault()?.TryGetLocalPath();
				if (file != null)
				{
					Path = file;
					await loadAsync();
				}
			}
			catch (Exception ex)
			{
				setStatus("File dialog failed (" + ex.Message + "); type the path instead.");
			}
		}
	}
}
