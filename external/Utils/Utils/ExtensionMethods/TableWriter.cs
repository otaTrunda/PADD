using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Utils.ExtensionMethods
{
	/// <summary>
	///		This class contains method for formating tables of objects to multiline string
	/// </summary>
	public static class TableWriter
	{
		private static string MyToString(object obj)
		{
			if (obj == null) return "null";
			if (obj is double) return ((double)obj).ToString("0.00");
			else return obj.ToString();
		}

		public static string TextTable(this object[,] table)
		{
			var strTable = table.Map(o => MyToString(o));
			int nRows = table.GetLength(0);
			int nCols = table.GetLength(1);
			int[] widths = new int[nCols];
			for (int i = 0; i < nRows; i++)
				for (int j = 0; j < nCols; j++)
					if (widths[j] < strTable[i, j].Length)
						widths[j] = strTable[i, j].Length;
			var sb = new StringBuilder();
			for (int i = 0; i < nRows; i++)
			{
				for (int j = 0; j < nCols; j++)
					sb.Append(strTable[i,j].PadLeft(widths[j]+1));
				if (i != nRows-1) sb.AppendLine();
			}
			return sb.ToString();
		}

		public static string TextTable(this List<object[]> tableLines)
		{
			var table = new object[tableLines.Count, 2];
			for (int line = 0; line < tableLines.Count; line++)
			{
				table[line, 0] = tableLines[line][0];
				table[line, 1] = tableLines[line][1];
			}
			return table.TextTable();
		}
	}
}
