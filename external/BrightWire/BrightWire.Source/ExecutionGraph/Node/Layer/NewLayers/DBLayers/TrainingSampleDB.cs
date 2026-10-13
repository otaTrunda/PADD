using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GraphUtils.Graphs;

namespace BrightWire.ExecutionGraph.Node.Layer.NewLayers.DBLayers
{
	/// <summary>
	/// A database that contains additional info for samples. Is accessible by a single int key.
	/// </summary>
	public class TrainingSampleDB<T>
	{
		private static int keyHolder = 0;

		protected Dictionary<int, T> dataByKey;

		public virtual T getData(int key)
		{
			return dataByKey[key];
		}

		public virtual int addData(T data)
		{
			int key = keyHolder++;
			dataByKey.Add(key, data);
			return key;
		}

		protected TrainingSampleDB()
		{
			this.dataByKey = new Dictionary<int, T>();
		}

		public static TrainingSampleDB<float[]> getInstance()
		{
			return singletonCreator.Value;
		}

		public static TrainingSampleGraphDB getGraphInstance()
		{
			return singletonGraphCreator.Value;
		}

		private static Lazy<TrainingSampleDB<float[]>> singletonCreator = new Lazy<TrainingSampleDB<float[]>>(() => new TrainingSampleDB<float[]>());

		private static Lazy<TrainingSampleGraphDB> singletonGraphCreator = new Lazy<TrainingSampleGraphDB>(() => new TrainingSampleGraphDB());

	}

	public class TrainingSampleArrayDB<Q> : TrainingSampleDB<Q[]>
	{
		int arrayLength;

		public TrainingSampleArrayDB(int arrayLength)
		{
			this.arrayLength = arrayLength;
		}

		public int OutputLength => arrayLength;

		public override int addData(Q[] data)
		{
			if (data.Length != this.arrayLength)
				throw new ArgumentException("Cannot insert array of this length. The length must be " + arrayLength);
			return base.addData(data);
		}
	}

	public class TrainingSampleGraphDB : TrainingSampleDB<VectorLabeledGraph>
	{
		protected int graphSizeLimit;

		/// <summary>
		/// Maximal number of vertices of graph that cen be stored in the DB. It is used to determine size of a neural network that works with these graphs.
		/// </summary>
		public int getMaxGraphSize()
		{
			if (graphSizeLimit != 0)
				return graphSizeLimit;
			return this.dataByKey.Max(t => t.Value.GetVertexCount());
		}

		public TrainingSampleGraphDB(int graphSizeLimit = 0)
		{
			this.graphSizeLimit = graphSizeLimit;
		}

	}
}
