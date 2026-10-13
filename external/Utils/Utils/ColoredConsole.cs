using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Utils
{
	/// <summary>
	///		Methods for writing to console by using different colors.
	/// </summary>
	public static class ColoredConsole
	{
		static ConsoleColor originalColor = Console.ForegroundColor;
		public static void Write(this ConsoleColor color, string message, bool continueLine = false)
		{
			try
			{
				if ((Console.CursorLeft != 0) && (!continueLine)) Console.Error.WriteLine();
				Console.ForegroundColor = color;
				Console.Error.Write(message);
				Console.ForegroundColor = originalColor;
			}
			catch { }
		}
		public static void WriteLine(this ConsoleColor color, string message, bool continueLine = false)
		{
			try
			{
				if ((Console.CursorLeft != 0) && (!continueLine)) Console.Error.WriteLine();
				Console.ForegroundColor = color;
				Console.Error.WriteLine(message);
				Console.ForegroundColor = originalColor;
			}
			catch { }
		}
	}
}
