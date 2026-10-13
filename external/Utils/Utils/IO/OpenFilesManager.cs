using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;

namespace Utils.IO
{
	/// <summary>
	/// This manages all files that are currently open and allows to close after the program finishes
	/// </summary>
	public class OpenFilesManager
	{
		private OpenFilesManager()
		{
			openFiles = new HashSet<string>();
		}

		private static Lazy<OpenFilesManager> singleton = new Lazy<OpenFilesManager>(() => new OpenFilesManager());

		public static OpenFilesManager GetInstance() => singleton.Value;

		HashSet<string> openFiles;

		public string GetNewFileNameToOpen()
		{
			var folder = Path.Combine(Environment.GetEnvironmentVariable("LanguageProcessingData"), "FileStreamBuffer2");
			if (!System.IO.Directory.Exists(folder))
			{
				System.IO.Directory.CreateDirectory(folder);
			}

			string res = Path.Combine(folder, Path.GetRandomFileName());
			var existingFiles = System.IO.Directory.EnumerateFiles(folder).ToList();
			while (existingFiles.Any(f => f == res))
			{
				res = Path.Combine(folder, Path.GetRandomFileName());
			}

			openFiles.Add(res);
			return res;
		}

		public HashSet<string> GetNamesOfOpenFiles => openFiles;

		public void MarkAsClosed(string filename)
		{
			openFiles.Remove(filename);
		}

	}
}
