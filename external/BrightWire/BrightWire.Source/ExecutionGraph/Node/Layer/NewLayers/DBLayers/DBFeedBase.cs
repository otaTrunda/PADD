using System;
using System.Collections.Generic;
using System.Text;
using BrightWire.ExecutionGraph.Node.Layer;
using BrightWire.Models;
using System.IO;
using System.Linq;
using BrightWire.LinearAlgebra;
using System.Diagnostics;

namespace BrightWire.ExecutionGraph.Node.Layer.NewLayers.DBLayers
{
	/// <summary>
	/// Base class for layers that querry the DB. Derived classes MUST override ONE of the methods "ExecuteForward" or "getDataFromDB"
	/// </summary>
	/// <typeparam name="Q"></typeparam>
	/// <typeparam name="T"></typeparam>
	public abstract class DBFeedBase<Q, T> : NodeBase
		where Q : TrainingSampleDB<T>
	{
		protected Q DB;
		ILinearAlgebraProvider provider;

		/// <summary>
		/// Input size is allways 1 in this case.
		/// </summary>
		/// <param name="DB"></param>
		/// <param name="provider"></param>
		/// <param name="name"></param>
		public DBFeedBase(Q DB, ILinearAlgebraProvider provider, string name = null)
			: base(name)
		{
			this.DB = DB;
			this.provider = provider;

			Debug.Assert(DB != null);
		}

		public override void ExecuteForward(IContext context)
		{
			var input = context.Data.GetMatrix();
			var DBOutput = input.Data.Row.Select(vec => getDataFromDB((int)(vec.Data.First()))).ToList();

			var DBOutputAsMatrix = provider.CreateMatrix(MathNet.Numerics.LinearAlgebra.Matrix<float>.Build.DenseOfRowArrays(DBOutput));

			// set output
			_AddNextGraphAction(context, context.Data.ReplaceWith(DBOutputAsMatrix), null);
		}

		protected virtual float[] getDataFromDB(int DBKey)
		{
			return null;
		}

		protected override (string Description, byte[] Data) _GetInfo()
		{
			return ("DBBase", _WriteData(WriteTo));
		}
	

	}
}
