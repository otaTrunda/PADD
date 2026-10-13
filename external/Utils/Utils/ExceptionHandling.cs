using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Utils
{
#pragma warning disable CA2237
	public class StanfordNotFoundException : Exception {
		public StanfordNotFoundException() : base() { }
		public StanfordNotFoundException(string message)
			: base(message) {}
	}
	/// <summary>
	///		Base class for ExceptionHandlers. That are classes which specify the behaviour when exception is caught.
	/// </summary>
	public abstract class ExceptionHandler
	{
		/// <summary>
		///		Method for calling actions which can throw excepttions to be handled.
		/// </summary>
		/// <typeparam name="CustomException"></typeparam>
		/// <param name="action"></param>
		public void Try<CustomException>(Action action)
			where CustomException : Exception
		{
			Try<CustomException, object>(() => { action(); return (object)null; });
		}
		/// <summary>
		///		Method for calling functions which can throw excepttions to be handled.
		/// </summary>
		/// <typeparam name="CustomException"></typeparam>
		/// <typeparam name="T"></typeparam>
		/// <param name="action"></param>
		/// <returns></returns>
		public abstract T Try<CustomException,T>(Func<T> action)
			where CustomException : Exception;

		public abstract Task<T> TryAsync<CustomException, T>(Func<Task<T>> action)
			where CustomException : Exception;
	}

	/// <summary>
	///		Exception handler which passes all exceptions through and do not catch them
	/// </summary>
	public class ExceptionIgnoringHandler : ExceptionHandler
	{
		public readonly static ExceptionIgnoringHandler Singleton = new ExceptionIgnoringHandler();
		public override T Try<CustomException, T>(Func<T> action)
		{
			return action();
		}

		public override Task<T> TryAsync<CustomException, T>(Func<Task<T>> action)
		{
			return action();
		}
	}

	/// <summary>
	///		Exception handler which tries to call the method specified amount of time before giving up.
	/// </summary>
	public class ExceptionRepeater : ExceptionHandler
	{
		private string message;
		private int sleepTime;
		private int step;
		public ExceptionRepeater(string message, int sleepTime = 5, int nextSleepTime = 6)
		{
			this.message = message;
			this.sleepTime = sleepTime;
			this.step = nextSleepTime - sleepTime;
			if (step < 0) throw new ArgumentException();
		}

		public override T Try<CustomException, T>(Func<T> action)
		{
			int i = 0;
			while (true)
			{
				try
				{
					return action();
				}
				catch (CustomException e)
				{
					ConsoleColor.Magenta.WriteLine(message);
					Console.Error.WriteLine(e);
					int currentSleepTime = sleepTime + i * step;
					ConsoleColor.Magenta.WriteLine($"Sleeping {currentSleepTime} seconds");
					System.Threading.Thread.Sleep(currentSleepTime * 1000);
				}
				i++;
			}
		}

		public async override Task<T> TryAsync<CustomException, T>(Func<Task<T>> action)
		{
			int i = 0;
			while (true)
			{
				try
				{
					return await action();//.ConfigureAwait(false);
				}
				catch (CustomException e)
				{
					ConsoleColor.Magenta.WriteLine(message);
					Console.Error.WriteLine(e);
					int currentSleepTime = sleepTime + i * step;
					ConsoleColor.Magenta.WriteLine($"Sleeping {currentSleepTime} seconds");
					System.Threading.Thread.Sleep(currentSleepTime * 1000);
				}
				i++;
			}
		}
	}


	/// <summary>
	///		Exception handler which tries to call the method infinite amount of times but it increases
	///		retring interval by specified parameters of aritmethic sequence.
	/// </summary>
	public class ExceptionRepeater<ReThrowType> : ExceptionHandler where ReThrowType : Exception
	{
		private string message;
		private int sleepTime;
		private int step;
		public ExceptionRepeater(string message, int sleepTime = 5, int nextSleepTime = 6)
		{
			this.message = message;
			this.sleepTime = sleepTime;
			this.step = nextSleepTime - sleepTime;
			if (step < 0) throw new ArgumentException();
		}

		public override T Try<CustomException, T>(Func<T> action)
		{
			int i = 0;
			while (true)
			{
				try
				{
					return action();
				}
				catch (ReThrowType e)
				{
					ConsoleColor.Magenta.WriteLine(message);
					Console.Error.WriteLine(e);
					int currentSleepTime = sleepTime + i * step;
					ConsoleColor.Magenta.WriteLine($"Rethrowing exception");
					throw;
				}
				catch (CustomException e)
				{
					ConsoleColor.Magenta.WriteLine(message);
					Console.Error.WriteLine(e);
					int currentSleepTime = sleepTime + i * step;
					ConsoleColor.Magenta.WriteLine($"Sleeping {currentSleepTime} seconds");
					System.Threading.Thread.Sleep(currentSleepTime * 1000);
				}
				i++;
			}
		}

		public async override Task<T> TryAsync<CustomException, T>(Func<Task<T>> action)
		{
			int i = 0;
			while (true)
			{
				try
				{
					return await action();//.ConfigureAwait(false);
				}
				catch (ReThrowType e)
				{
					ConsoleColor.Magenta.WriteLine(message);
					Console.Error.WriteLine(e);
					int currentSleepTime = sleepTime + i * step;
					ConsoleColor.Magenta.WriteLine($"Rethrowing exception");
					throw;
				}
				catch (CustomException e)
				{
					ConsoleColor.Magenta.WriteLine(message);
					Console.Error.WriteLine(e);
					int currentSleepTime = sleepTime + i * step;
					ConsoleColor.Magenta.WriteLine($"Sleeping {currentSleepTime} seconds");
					System.Threading.Thread.Sleep(currentSleepTime * 1000);
				}
				i++;
			}
		}
	}

	/// <summary>
	///		Exception handler returing default value on exception.
	/// </summary>
	public class DefaultValue : ExceptionHandler
	{
		private DefaultValue() { }
		public static DefaultValue Instance = new DefaultValue();

		public override T Try<CustomException,T>(Func<T> func)
		{
			try
			{
				return func();
			}
			catch (CustomException)
			{
				return default(T);
			}
		}

		public async override Task<T> TryAsync<CustomException, T>(Func<Task<T>> func)
		{
			try
			{
				return await func();
			}
			catch (CustomException)
			{
				return default(T);
			}
		}
	}
}
