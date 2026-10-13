using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using System.Runtime.CompilerServices;

namespace Utils.Datastructures
{
	public abstract class Prerequisity
	{
		static List<Prerequisity> allPrerequsities = new List<Prerequisity>();
		string sourceCodeFile;
		int lineNumber;
		public Prerequisity(string sourceCodeFile, int lineNumber)
		{
			allPrerequsities.Add(this);
			this.sourceCodeFile = sourceCodeFile;
			this.lineNumber = lineNumber;
		}

		public abstract bool IsAvailable();

		public static void CheckAll()
		{
			int ok = 0;
			int total = 0;
			foreach (var prerequisity in allPrerequsities)
			{
				if (prerequisity.IsAvailable())
				{
					ConsoleColor.Green.Write("OK".PadRight(5));
					Console.WriteLine(prerequisity.ToString());
					ok++;
				}
				else
				{
					ConsoleColor.Red.Write("FAIL".PadRight(5));
					Console.WriteLine(prerequisity.ToString());
					Console.WriteLine($"\t{prerequisity.lineNumber}\t{prerequisity.sourceCodeFile}");
				}
				total++;
			}
			Console.WriteLine($"{ok} / {total} = {(100.0 * ok / total).ToString("0.00")}% requisities OK");
		}
	}

	public class RequiredFile : Prerequisity
	{
		public readonly string FileName;
		public static Dictionary<string, RequiredFile> dictionary
			= new Dictionary<string, RequiredFile>();
		private RequiredFile(string fileName, string sourceCodeFile, int lineNumber)
			:base(sourceCodeFile, lineNumber)
		{
			this.FileName = fileName;
		}

		public static RequiredFile ByName(string name, [CallerFilePath] string sourceCodeFile = null, [CallerLineNumber] int lineNumber = 0)
		{
			if (!dictionary.ContainsKey(name))
				dictionary[name] = new RequiredFile(name, sourceCodeFile, lineNumber);
			return dictionary[name];
		}

		public override bool IsAvailable()
		{
			return File.Exists(FileName);
		}

		public override string ToString()
		{
			return FileName;
		}
	}

	public class EnvironmentVariable : Prerequisity
	{
		public readonly string VariableName;
		public string Value => Environment.GetEnvironmentVariable(VariableName) ?? "";
		public static Dictionary<string, EnvironmentVariable> dictionary
			= new Dictionary<string, EnvironmentVariable>();
		private EnvironmentVariable(string variableName, string sourceCodeFile, int lineNumber)
			: base(sourceCodeFile, lineNumber)
		{
			this.VariableName = variableName;
		}

		public override bool IsAvailable()
		{
			return Value != "";
		}

		public static EnvironmentVariable ByName(string name, [CallerFilePath] string sourceCodeFile = null, [CallerLineNumber] int lineNumber = 0)
		{
			if (!dictionary.ContainsKey(name))
				dictionary[name] = new EnvironmentVariable(name, sourceCodeFile, lineNumber);
			return dictionary[name];
		}

		public override string ToString()
		{
			return "Environment variable " + VariableName;
		}
	}

	public class RequiredDirectory : Prerequisity
	{
		public readonly string Path;
		public static Dictionary<string, RequiredDirectory> dictionary
			= new Dictionary<string, RequiredDirectory>();

		private RequiredDirectory(string directory, string sourceCodeFile, int lineNumber)
			: base(sourceCodeFile, lineNumber)
		{
			this.Path = directory;
		}
		public static RequiredDirectory ByName(string name, [CallerFilePath] string sourceCodeFile = null, [CallerLineNumber] int lineNumber = 0)
		{
			if (!dictionary.ContainsKey(name))
				dictionary[name] = new RequiredDirectory(name, sourceCodeFile, lineNumber);
			return dictionary[name];
		}

		public override bool IsAvailable()
		{
			return System.IO.Directory.Exists(Path);
		}

		public override string ToString()
		{
			return "Directory " + Path;
		}
	}

	public class FailedDependency : Prerequisity
	{
		string message;
		public FailedDependency(string message, [CallerFilePath] string sourceCodeFile = null, [CallerLineNumber] int lineNumber = 0)
			: base(sourceCodeFile, lineNumber)
		{
			this.message = message;
		}
		public override bool IsAvailable() => false;

		public override string ToString()
		{
			return message;
		}
	}

	/*public class FileInPath : Prerequisity
	{
		public override bool IsAvailable()
		{
			throw new NotImplementedException();
		}
	}*/
}
