using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Utils.Datastructures
{
	/// <summary>
	///		This class manages a pool of resources. Threads can borow (Pull)
	///		a resource from the pool and later return it back so the resource can be reused.
	/// </summary>
	/// <typeparam name="T">The type of resource stored in pool.</typeparam>
	public class ResourcePool<T>
	{
		private Func<T> generator;
		private Queue<T> resources = new Queue<T>();
		/// <summary>
		///		Creates new ResourcePool. Initially it contains zero resources.
		///		The resources are generated on demand by calling the generator
		///		function.
		/// </summary>
		/// <param name="generator">
		///		A function which is called when there are not enought resources
		///		in the pool to create new resource. This function doesn't need
		///		to be reentrant. All calls from one resource pool are ensured
		///		to be called serially.
		/// </param>
		public ResourcePool(Func<T> generator)
		{
			this.generator = generator;
		}
		/// <summary>
		///		This function borows one resource from resource pool. The caller
		///		is responsible for calling Push function later to return the
		///		resource back to pool.
		///		This function is reentrant and can be called from multiple threads.
		/// </summary>
		/// <returns>
		///		An existing resource from pool or newly generated resource
		///		if neccessary.
		/// </returns>
		public T Pull()
		{
			lock (this)
			{
				if (resources.Count > 0)
					return resources.Dequeue();
				else
					return generator();
			}
		}
		/// <summary>
		///		This method returns the resource praviously taken from the pool
		///		by the Pull function back to the pool.
		///		This function is reentrant and can be called from multiple threads.
		/// </summary>
		/// <param name="resource"></param>
		public void Push(T resource)
		{
			lock (this)
			{
				resources.Enqueue(resource);
			}
		}
	}
}
