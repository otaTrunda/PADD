using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Diagnostics;

namespace Utils
{
	/// <summary>
	///		This class works similarly to timer, but synchronously.
	///		It runs a certain task regularly when an interval has passed
	///		and procedure MaybeWork was called.
	/// </summary>
	public class IntervalWorker
	{
		TimeSpan interval;
		readonly Action work;
		Stopwatch sw = new Stopwatch();
		public IntervalWorker(TimeSpan interval, Action work)
		{
			this.interval = interval;
			this.work = work;
			this.sw.Start();
		}
		public void MaybeWork()
		{
			if (sw.Elapsed > interval)
			{
				work();
				sw.Restart();
			}
		}
	}
}
