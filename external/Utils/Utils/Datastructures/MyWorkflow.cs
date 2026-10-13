using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Utils.Datastructures
{
	public class Work<T>
	{
		public readonly T Data;
		public readonly Action Complete;
		public readonly Action<Exception> RecoverableFail;
		public readonly Action<Exception> FatalFail;
		public Work(
			T data,
			Action complete,
			Action<Exception> recoverableFail,
			Action<Exception> fatalFail
		)
		{
			this.Data = data;
			this.Complete = complete;
			this.RecoverableFail = recoverableFail;
			this.FatalFail = fatalFail;
		}
	}

	public class MyWorkflow<T> : IEnumerable<Work<T>>
	{
		private Func<Work<T>> generator;

		public MyWorkflow(Func<Work<T>> generator)
		{
			this.generator = generator;
		}

		private IEnumerable<Work<T>> generate()
		{
			while (true)
			{
				yield return generator();
			}
		}

		public IEnumerator<Work<T>> GetEnumerator()
		{
			return generate().GetEnumerator();
		}

		IEnumerator IEnumerable.GetEnumerator()
		{
			return this.GetEnumerator();
		}
	}
}
