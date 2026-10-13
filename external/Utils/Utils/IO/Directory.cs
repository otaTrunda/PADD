using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;

namespace Utils.IO
{
	public static class Directory
	{
		private static Lazy<string> logsDirLazy = new Lazy<string>(getLogsDir);
		private static Lazy<string> cachesDirLazy = new Lazy<string>(getCachesDir);

		public static readonly string OutputDir = "outputs";
		public static string LogsDir => GetLogsDirValue();
		public static string CacheDir => GetCacheDirValue();
		/// <summary>
		/// Enumerates all files in the given directory ordered by their size (smallest first).
		/// </summary>
		/// <param name="path"></param>
		/// <returns></returns>
		public static IEnumerable<string> EnumerateFilesBySize(string path)
		{
			return System.IO.Directory.EnumerateFiles(path).Select(q => (q, new FileInfo(q))).OrderBy(q => q.Item2.Length).Select(q => q.q);
		}

		public static void CreateDirectoryIfDoesntExist(string dir)
		{
			if (!System.IO.Directory.Exists(dir))
				System.IO.Directory.CreateDirectory(dir);
		}

		private static string GetCacheDirValue()
		{
			return cachesDirLazy.Value;
		}

		private static string GetLogsDirValue()
		{
			return logsDirLazy.Value;
		}

		private static string getLogsDir()
		{
			if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("LanguageProcessingData")))
				return Path.Combine(Environment.GetEnvironmentVariable("LanguageProcessingData"), "logs");
			return Path.Combine(".", "logs");
		}

		private static string getCachesDir()
		{
			if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("LanguageProcessingData")))
				return Path.Combine(Environment.GetEnvironmentVariable("LanguageProcessingData"), "caches");
			return Path.Combine(".", "caches");
		}

		public static void DeleteNonEmpty(string folder)
		{
			if (!System.IO.Directory.Exists(folder))
				return;
			foreach (var item in System.IO.Directory.EnumerateDirectories(folder))
			{
				DeleteNonEmpty(item);
			}
			foreach (var item in System.IO.Directory.EnumerateFiles(folder))
			{
				System.IO.File.Delete(item);
			}
			System.IO.Directory.Delete(folder);
		}

		public static IEnumerable<FileInfo> EnumerateAllFilesRecursivelly(string startPath)
		{
			foreach (var item in System.IO.Directory.EnumerateFiles(startPath)) 
				yield return new FileInfo(item);
			foreach (var subDir in System.IO.Directory.EnumerateDirectories(startPath))
				foreach (var item in EnumerateAllFilesRecursivelly(subDir)) 
					yield return item;
		}
	}
}
