using System;
using System.IO;

namespace PADD_Support
{
	/// <summary>
	/// Locations of the benchmark problems and of the data produced and used by the experiments.
	/// Both can be overridden by environment variables; by default they are folders in the repository.
	/// </summary>
	public static class DataPaths
	{
		/// <summary>
		/// Root folder of the repository (the first parent folder of the application that contains the "benchmarks" folder),
		/// or the current directory if not found.
		/// </summary>
		public static readonly string RepositoryFolder = findRepositoryFolder();

		/// <summary>
		/// Folder with the benchmark problems (it contains e.g. "benchmarksSAS_ALL_withoutAxioms").
		/// Environment variable SASProblems, or "benchmarks" in the repository.
		/// </summary>
		public static readonly string BenchmarksFolder = fromEnvironment("SASProblems", Path.Combine(RepositoryFolder, "benchmarks"));

		/// <summary>
		/// Folder for the experiments data: collected states, training samples, feature generators, networks, statistics
		/// (originally B:\SAS_Data). Environment variable PADD_DATA, or "data" in the repository.
		/// </summary>
		public static readonly string DataFolder = fromEnvironment("PADD_DATA", Path.Combine(RepositoryFolder, "data"));

		private static string fromEnvironment(string variable, string defaultValue)
		{
			var value = Environment.GetEnvironmentVariable(variable);
			return string.IsNullOrWhiteSpace(value) ? defaultValue : value;
		}

		private static string findRepositoryFolder()
		{
			for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
			{
				if (Directory.Exists(Path.Combine(dir.FullName, "benchmarks")))
					return dir.FullName;
			}
			return Directory.GetCurrentDirectory();
		}
	}
}
