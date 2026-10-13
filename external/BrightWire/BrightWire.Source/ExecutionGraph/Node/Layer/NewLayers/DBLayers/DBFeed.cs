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
	internal class DBFeed : DBFeedBase<TrainingSampleArrayDB<float>, float[]>
	{
		public DBFeed(TrainingSampleArrayDB<float> DB, ILinearAlgebraProvider provider, string name = null) : base(DB, provider, name)
		{
		}

		protected override float[] getDataFromDB(int DBKey)
		{
			return this.DB.getData(DBKey);
		}

		protected override (string Description, byte[] Data) _GetInfo()
		{
			return ("DBF", _WriteData(WriteTo));
		}
	}
}
