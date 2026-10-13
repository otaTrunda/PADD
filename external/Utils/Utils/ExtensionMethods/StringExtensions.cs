using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;

namespace Utils.ExtensionMethods
{
	public static class StringExtensions
	{
		public static List<string> Lines(this string str)
		{
			var res = new List<string>();
			using (StringReader sr = new StringReader(str))
			{
				string line;
				while ((line = sr.ReadLine()) != null)
					res.Add(line);
			}
			return res;
		}

		public static string JoinLines(this string str1, string str2, bool padd = true, string separator = " ")
		{
			var lines1 = str1.Lines();
			var lines2 = str2.Lines();
			int width1 = lines1.Select(line => line.Length).Max();
			int nLines = Math.Max(lines1.Count, lines2.Count);
			var lines = Enumerable.Range(0, nLines).Select(i =>
				lines1.GetOrDefault(i, "").PadRight(padd ? width1 : 0) + separator + lines2.GetOrDefault(i, "")
			);
			return string.Join(Environment.NewLine, lines);
		}

		public static string[] Split(this string s, string separator, StringSplitOptions option = StringSplitOptions.None)
		{
			return s.Split(new string[] { separator }, option);
		}

		/// <summary>
		/// Returns indexes of all occurences of <paramref name="value"/> in <paramref name="str"/>.
		/// DOESN'T DETECT OVERLAPING OCCURENCES!! E.g. AllIndexesOf("ccc", "cc") yields { 0 }; instead of { 0, 1 }
		/// </summary>
		/// <param name="str"></param>
		/// <param name="value"></param>
		/// <returns></returns>
		public static IEnumerable<int> AllIndexesOf(this string str, string value)
		{
			if (string.IsNullOrEmpty(value))
				throw new ArgumentException("The string to find may not be empty", "value");
			for (int index = 0; ; index += value.Length)
			{
				index = str.IndexOf(value, index);
				if (index == -1)
					break;
				yield return index;
			}
		}
	}
}
