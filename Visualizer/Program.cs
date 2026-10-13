using System;
using Avalonia;

namespace PADD.Visualizer
{
	/// <summary>
	/// Usage: PADD.Visualizer [knowledge|blocks|visitall|zenotravel|graphs] [file] [--item N] [--states file] [--screenshot file.png]
	/// The file is a problem file, or for "graphs" a list of graphs (see GraphsTab). --states (visitall only) shows the given states
	/// instead of solving the problem.
	/// With a view and a problem file, the problem is loaded on start. --item selects the N-th graph in the list (graph views)
	/// or the N-th state (plan views). With --screenshot, the window is saved to the PNG file once the problem is shown,
	/// and the application exits.
	/// </summary>
	class Program
	{
		public static string[] Args = Array.Empty<string>();

		[STAThread]
		public static void Main(string[] args)
		{
			Args = args;
			BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
		}

		public static AppBuilder BuildAvaloniaApp()
			=> AppBuilder.Configure<App>()
				.UsePlatformDetect()
				.LogToTrace();
	}
}
