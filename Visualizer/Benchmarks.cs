using System;
using System.IO;

namespace PADD.Visualizer
{
	static class Benchmarks
	{
		/// <summary>
		/// The repository's "benchmarks" folder, found by searching upwards from the application folder; null if not found.
		/// </summary>
		public static readonly string Folder = find();

		static string find()
		{
			for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
			{
				var candidate = Path.Combine(dir.FullName, "benchmarks");
				if (Directory.Exists(candidate))
					return candidate;
			}
			return null;
		}
	}
}
