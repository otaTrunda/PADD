using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using PADD.Visualizer.Views;

namespace PADD.Visualizer
{
	public interface IProblemTab
	{
		Task loadAsync(string path);
		/// <summary>Selects the item with the given index in the tab's list (if it has one).</summary>
		void selectItem(int index);
		/// <summary>Raised when the loaded problem is displayed.</summary>
		event Action Shown;
	}

	public class MainWindow : Window
	{
		readonly TabControl tabs;
		readonly Dictionary<string, (TabItem item, IProblemTab tab)> tabsByName = new Dictionary<string, (TabItem, IProblemTab)>();

		public MainWindow(string[] args)
		{
			Title = "PADD Visualizer";
			Width = 1200;
			Height = 800;

			tabs = new TabControl();
			addTab("knowledge", "Knowledge graphs", new KnowledgeTab());
			addTab("blocks", "Blocksworld", new BlocksWorldTab());
			addTab("visitall", "VisitAll", new VisitAllTab());
			addTab("zenotravel", "Zenotravel delivery graph", new ZenotravelTab());
			addTab("graphs", "Graphs", new GraphsTab());
			Content = tabs;

			Opened += async (s, e) => await processArgsAsync(args);
		}

		void addTab(string name, string header, IProblemTab tab)
		{
			var item = new TabItem() { Header = header, Content = tab };
			tabs.Items.Add(item);
			tabsByName.Add(name, (item, tab));
		}

		async Task processArgsAsync(string[] args)
		{
			var list = args.ToList();
			string screenshotFile = null;
			int screenshotIndex = list.IndexOf("--screenshot");
			if (screenshotIndex >= 0 && screenshotIndex + 1 < list.Count)
			{
				screenshotFile = list[screenshotIndex + 1];
				list.RemoveRange(screenshotIndex, 2);
			}
			string statesFile = null;
			int statesIndex = list.IndexOf("--states");
			if (statesIndex >= 0 && statesIndex + 1 < list.Count)
			{
				statesFile = list[statesIndex + 1];
				list.RemoveRange(statesIndex, 2);
			}
			int item = -1;
			int itemIndex = list.IndexOf("--item");
			if (itemIndex >= 0 && itemIndex + 1 < list.Count)
			{
				item = int.Parse(list[itemIndex + 1]);
				list.RemoveRange(itemIndex, 2);
			}
			if (list.Count == 0)
				return;
			if (!tabsByName.TryGetValue(list[0].ToLowerInvariant(), out var target))
			{
				Console.Error.WriteLine("Unknown view '" + list[0] + "'. Use one of: " + string.Join(", ", tabsByName.Keys));
				return;
			}
			tabs.SelectedItem = target.item;
			if (list.Count < 2)
				return;

			bool selected = item < 0;
			target.tab.Shown += () =>
			{
				if (!selected)
				{
					selected = true;
					target.tab.selectItem(item);	//Shown is raised again when the selected item is displayed
				}
				else if (screenshotFile != null)
					DispatcherTimer.RunOnce(() => saveScreenshot(screenshotFile), TimeSpan.FromMilliseconds(500));
			};
			if (statesFile != null && target.tab is VisitAllTab visitAllTab)
				visitAllTab.statesFile = statesFile;
			await target.tab.loadAsync(list[1]);
		}

		void saveScreenshot(string file)
		{
			var size = new PixelSize((int)Bounds.Width, (int)Bounds.Height);
			using (var bitmap = new RenderTargetBitmap(size))
			{
				bitmap.Render(this);
				bitmap.Save(file, PngBitmapEncoderOptions.Default);
			}
			Console.WriteLine("Screenshot saved to " + file);
			Close();
		}
	}
}
