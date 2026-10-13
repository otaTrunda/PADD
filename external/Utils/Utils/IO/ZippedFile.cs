using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO.Compression;

namespace Utils.IO
{
	public static class ZippedFile
	{
		public static IEnumerable<string> ReadLines(string zippedFilePath)
		{
			using (ZipArchive zip = ZipFile.Open(zippedFilePath, ZipArchiveMode.Read))
			{
				foreach (ZipArchiveEntry entry in zip.Entries)
				{
					var stream = entry.Open();
					using (var reader = new System.IO.StreamReader(stream))
						yield return reader.ReadLine();
				}
			}
		}
	}
}
