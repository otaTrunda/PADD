using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;

namespace Utils.IO
{
	public static class IO_Utils
	{
		/// <summary>
		/// Tab-separated variant (the original signature, used by the thesis code).
		/// </summary>
		public static List<List<string>> readTSV(string tsvFile, bool containsHeader)
		{
			return readTSV(tsvFile, "\t", containsHeader);
		}

		public static List<List<string>> readTSV(string tsvFile, string delimiter = "\t", bool containsHeader = false)
		{
			var separators = new[] { delimiter };
			if (containsHeader)
				return File.ReadLines(tsvFile).Skip(1).Select(q => q.Split(separators, StringSplitOptions.None).ToList()).ToList();
			return File.ReadLines(tsvFile).Select(q => q.Split(separators, StringSplitOptions.None).ToList()).ToList();
		}

		public static List<T> readTSV<T>(string tsvFile, Func<List<string>, T> parser, string delimiter = "\t",  bool containsHeader = false)
		{
			return readTSV(tsvFile, delimiter, containsHeader).Select(q => parser(q)).ToList();
		}

		public static IEnumerable<List<string>> readLinesTSV(string tsvFile, bool containsHeader = false)
		{
			if (containsHeader)
				return File.ReadLines(tsvFile).Skip(1).Select(q => q.Split('\t').ToList());
			return File.ReadLines(tsvFile).Select(q => q.Split('\t').ToList());
		}

		public static void writeTSV(string tsvFile, List<List<string>> data, string delimiter = "\t", bool containsHeader = false)
		{
			File.WriteAllLines(tsvFile, data.Select(q => string.Join("\t", q)));
		}


	}
}
