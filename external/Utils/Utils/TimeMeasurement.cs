using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Diagnostics;
using Utils.ExtensionMethods;
using System.IO;

namespace Utils
{
	/// <summary>
	///		This class has two purposes.
	///		1. It contains static methods for time measurement
	///		2. Instance of this class can be used for pretty print of time 
	///		measuments of time-consuming tasks along with finish estimates.
	///		
	/// </summary>
	public class TimeMeasurement
	{
		readonly int totalCount;
		Stopwatch sw = new Stopwatch();
		Statistics statistics = new Statistics();
		Process process = Process.GetCurrentProcess();
		TimeSpan startCPUTime;
		DateTime startTime = DateTime.Now;
		public TimeMeasurement(int totalCount)
		{
			this.totalCount = totalCount;
			sw.Start();
			startCPUTime = process.UserProcessorTime;
		}
		public void ItemProcessed()
		{
			statistics.Add(sw.Elapsed.TotalSeconds);
			sw.Restart();
		}
		public double ItemsPerHour => 60 * 60 / statistics.Average;
		public (TimeSpan, TimeSpan) TimeToFinish(int count)
		{
			count -= statistics.Count;
			double stdSeconds = Math.Sqrt(count * statistics.SampleVariance);
			stdSeconds = double.IsNaN(stdSeconds) ? 0 : stdSeconds;
			double x = count * statistics.Average;
			if (double.IsNaN(x)) x = 0;
			return
				(TimeSpan.FromSeconds(x),
				TimeSpan.FromSeconds(stdSeconds)
				);
		}

		public string StatisticsString()
		{
			int nProcessed = statistics.Count;
			var elapsed = new TimeSpan((long)(statistics.Sum * 1E7));

			var cpuTime = process.UserProcessorTime - startCPUTime;
			var (finish, finishStd) = TimeToFinish(totalCount);
			double finished = nProcessed / (totalCount + 0.0);

			var table = new object[,] {
				{ "", "Processed", "Left", "Total"},
				{ "Absolute", nProcessed, totalCount-nProcessed,  totalCount},
				{ "Percetage", (100*nProcessed / totalCount)+"%", (100*(totalCount - nProcessed) / totalCount)+"%", "100%"},
				{ "Elapsed", elapsed.PrettyFormat(), finish.PrettyFormat(), (elapsed+finish).PrettyFormat()},
				{ "CPU time", cpuTime.PrettyFormat(), cpuTime.Multiply((1-finished)/finished).PrettyFormat(), cpuTime.Multiply(1 / finished).PrettyFormat()},
				{ "Date", DateTime.Now, "", DateTime.Now + finish},
				{ "Started at", startTime, "", ""}
			};

			return table.TextTable();
		}

		public string SpeedTable()
		{
			int second = 1;
			int minute = 60 * second;
			int hour = 60 * minute;
			int day = 24 * hour;
			double year = 365.25 * day;
			double month = year / 12;

			int nProcessed = statistics.Count;
			double elapsed = new TimeSpan((long)(statistics.Sum * 1E7)).TotalSeconds;
			double speed = nProcessed / elapsed;

			var table = new object[,] {
				{ "second", speed * second },
				{ "minute", speed * minute },
				{ "hour", speed * hour },
				{ "day", speed * day },
				{ "month", speed * month },
				{ "year", speed * year }
			};
			return "Estimated speed" + Environment.NewLine + table.TextTable();
		}

		public string PeriodTable()
		{
			int nProcessed = statistics.Count;
			double elapsed = new TimeSpan((long)(statistics.Sum * 1E7)).TotalSeconds;
			double speed = nProcessed / elapsed;
			double periodSeconds = 1 / speed;
			var period = TimeSpan.FromSeconds(periodSeconds);
			var tableLines = new List<object[]>();
			int i = 1;
			while (true)
			{
				tableLines.Add(new object[] { i, period.Multiply(i).PrettyFormat() });
				if (i > totalCount) break;
				i *= 10;
			}
			tableLines.Add(new object[] { totalCount, period.Multiply(totalCount).PrettyFormat() });
			
			return "Time to process # items:" + Environment.NewLine + tableLines.TextTable();
		}

		public void PrettyPrint()
		{
			Console.BackgroundColor = ConsoleColor.White;
			//ConsoleColor.Green.WriteLine(StatisticsString());
			//ConsoleColor.Yellow.WriteLine(SpeedTable().JoinLines(PeriodTable()));
			ConsoleColor.Blue.WriteLine(StatisticsString());
			ConsoleColor.Black.WriteLine(SpeedTable().JoinLines(PeriodTable()));
			Console.BackgroundColor = ConsoleColor.Black;
		}

		public static TimeSpan Measure(Action action)
		{
			var sw = new Stopwatch();
			sw.Start();
			action();
			sw.Stop();
			return sw.Elapsed;
		}
		public static (TimeSpan,T) Measure<T>(Func<T> action)
		{
			var sw = new Stopwatch();
			sw.Start();
			T res = action();
			sw.Stop();
			return (sw.Elapsed, res);
		}
	}

	public class Measurement<T> : IDisposable
	{
		private static class GlobalVariables
		{
			public static int measurementCount;
		}
		int measurementID;
		ConsoleColor color = ConsoleColor.Cyan;
		Exception error = null;
		Stopwatch sw = new Stopwatch();
		string message;
		string parameter;
		Process process;
		TimeSpan cpuStartTime;
		TextWriter logWriter;
		T res;
		public Measurement(string message, string parameter, TextWriter logWriter)
		{
			this.logWriter = logWriter;
			lock (logWriter)
			{
				GlobalVariables.measurementCount++;
				measurementID = GlobalVariables.measurementCount;
			}
			this.process = Process.GetCurrentProcess();
			cpuStartTime = process.UserProcessorTime;
			this.message = message;
			this.parameter = stringEscape(parameter);
			ConsoleColor.Green.Write($"[{DateTime.Now}]       Started: ");
			StackTrace stackTrace = new StackTrace();
			color.WriteLine(message + " " + this.parameter, continueLine: true);
			logWriter.WriteLine($"{measurementID},{DateTime.Now},Started,{message},{this.parameter},,,,{stringEscape(stackTrace.ToString())}");
			logWriter.Flush();
		}

		public void Run()
		{
			sw.Restart();
		}

		public void SetError(Exception error)
		{
			this.error = error;
		}

		private static Exception genericErrorMessage = new Exception("Turn debug to false to see details about exception.");
		public T Run(Func<T> func)
		{
			sw.Restart();
			/*
			 * Debug set to true means:
If the measured function causes exception it won't be catched and rethrowed. This is useful if you want to find the source of the exception.
The drawback is that correct exception won't appear in the log.
When debug is set to false all exceptions are catched in order to log them and rethrowed. This makes them harder to find them during debugging.
			 */
			bool debug = true;
			if (debug)
			{
				this.error = genericErrorMessage;
				res = func();
				this.error = null;
				return res;
			}
			else
			{
				try
				{
					res = func();
					return res;
				}
				catch (Exception e)
				{
					this.error = e;
					// you can recomment these two lines for debugging purposes
					// (not recommended) or beter set debug = false
					throw;
					//return default(T);
				}
			}
		}

		public async Task<T> RunAsync(Func<Task<T>> func)
		{
			sw.Restart();
			try
			{
				res = await func();//.ConfigureAwait(false);
				return res;
			}
			catch (Exception e)
			{
				this.error = e;
				throw;
			}
		}

		private static string stringEscape(string original)
		{
			return "\"" + original.Replace("\"", "") + "\"";
		}

		public void Dispose()
		{
			Dispose(true);
		}
		protected virtual void Dispose(bool disposing)
		{
			GC.SuppressFinalize(this);
			if (!disposing) return;
			sw.Stop();
			var time = sw.Elapsed;
			string status;
			string resString;
			if (error == null)
			{
				status = "OK";
				if (res == null) resString = "null";
				else resString = res.ToString();
			}
			else
			{
				status = "FAIL";
				resString = error.StackTrace ?? "null";
			}
			resString = stringEscape(resString);
			var cpuTime = process.UserProcessorTime - cpuStartTime;
			ConsoleColor.Yellow.Write($"[{DateTime.Now}] {status.PadRight(5)} " + time.PrettyFormat() + " ");
			color.WriteLine(message + " " + parameter, continueLine: true);
			string strCpuUsage = (100.0 * cpuTime.Ticks / time.Ticks).ToString("0.00") + "%";
			Console.WriteLine("CPU time: " + cpuTime + " CPU usage: " + strCpuUsage);
			logWriter.WriteLine($"{measurementID},{DateTime.Now},{status},{message},{parameter},{time.TotalSeconds},{cpuTime.TotalSeconds},{strCpuUsage},{resString}");
			logWriter.Flush();
		}
	}

	public class Log
	{
		private static Lazy<Log> global = new Lazy<Log>(() => new Log(), true);
		private static TextWriter logWriter;

		private Log(string filename = null)
		{
			var now = DateTime.Now;
			if (filename == null)
			{
				string path = Utils.IO.Directory.LogsDir + System.IO.Path.DirectorySeparatorChar;
				Directory.CreateDirectory(path);
				string prefix = $"{now.Year}_{now.Month.ToString("00")}_{now.Day.ToString("00")}__{now.Hour.ToString("00")}_{now.Minute.ToString("00")}_{now.Second.ToString("00")}_{now.Millisecond}";
				filename = path + prefix + ".log.csv";
			}
			logWriter = TextWriter.Synchronized(File.AppendText(filename));
		}

		public static Log Global
		{
			get
			{
				//if (global == null) global = new Log();
				return global.Value;
			}
		}

		public void Action(string message, object parameter, Action action)
		{
			Func(message, parameter, () => { action(); return (object)null; });
		}
		public T Func<T>(string message, object parameter, Func<T> func)
		{
			using (var measurement = new Measurement<T>(message, parameter.ToString(), logWriter))
			{
				return measurement.Run(func);
			}
		}

		public async Task<T> FuncAsync<T>(string message, object parameter, Func<Task<T>> func)
		{
			using (var measurement = new Measurement<T>(message, parameter.ToString(), logWriter))
			{
				return await measurement.RunAsync(func).ConfigureAwait(false);
			}
		}

		public Measurement<object> GetMeasurement(string message, object parameter)
		{
			return new Measurement<object>(message, parameter.ToString(), logWriter);
		}
	}
}
