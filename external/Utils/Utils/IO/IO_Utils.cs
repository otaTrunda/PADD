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
		public static List<List<string>> readTSV(string tsvFile, bool containsHeader = false)
		{
			if (containsHeader)
				return File.ReadLines(tsvFile).Skip(1).Select(q => q.Split('\t').ToList()).ToList();
			return File.ReadLines(tsvFile).Select(q => q.Split('\t').ToList()).ToList();
		}


	}
}
