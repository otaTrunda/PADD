using BrightWire.ExecutionGraph.Helper;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace BrightWire.ExecutionGraph.Node.Layer
{
    /// <summary>
    /// Max pooling convolutional neural network
    /// </summary>
    public class MaxPool : NodeBase
    {
		TensorShape inputShape;
		class Backpropagation : SingleBackpropagationBase<MaxPool>
        {
            readonly I4DTensor _indices;
            readonly int _inputColumns, _inputRows, _outputColumns, _outputRows, _depth, _filterWidth, _filterHeight, _xStride, _yStride;

            public Backpropagation(MaxPool source, I4DTensor indices, int inputColumns, int inputRows, int outputColumns, int outputRows, int depth, int filterWidth, int filterHeight, int xStride, int yStride)
                : base(source)
            {
	            _indices = indices;
                _inputColumns = inputColumns;
                _inputRows = inputRows;
                _outputColumns = outputColumns;
                _outputRows = outputRows;
                _depth = depth;
	            _filterWidth = filterWidth;
				_filterHeight = filterHeight;
				_xStride = xStride;
				_yStride = yStride;
            }

            protected override IGraphData _Backpropagate(INode fromNode, IGraphData errorSignal, IContext context, IReadOnlyList<INode> parents)
            {
	            var errorMatrix = errorSignal.GetMatrix();
                var tensor = errorMatrix.ReshapeAs4DTensor(_outputRows, _outputColumns, _depth);
                var output = tensor.ReverseMaxPool(_indices, _inputRows, _inputColumns, _filterWidth, _filterHeight, _xStride, _yStride);

				//output.AsMatrix().Constrain(-1f, 1f);

//#if DEBUG
//				Debug.Assert(output.ReshapeAsVector().IsEntirelyFinite());
//#endif

				return new Tensor4DGraphData(output.ReshapeAsMatrix(), output.RowCount, output.ColumnCount, output.Depth);
            }
        }
        int _filterWidth, _filterHeight, _xStride, _yStride;

		public MaxPool(int filterWidth, int filterHeight, int xStride, int yStride, string name = null) : base(name)
		{
			_filterWidth = filterWidth;
			_filterHeight = filterHeight;
			_xStride = xStride;
			_yStride = yStride;
		}

		public MaxPool(int filterWidth, int filterHeight, int strideWidth, int strideHeight, TensorShape inputShape, string name = null)
			: this(filterWidth, filterHeight, strideWidth, strideHeight, name)
		{
			this.inputShape = inputShape;
		}

		public override void ExecuteForward(IContext context)
        {
            var input = context.Data;
            var tensor = input.GetMatrix().ReshapeAs4DTensor(input.Rows, input.Columns, input.Depth);
            var (output, index) = tensor.MaxPool(_filterWidth, _filterHeight, _xStride, _yStride, true);

			setLastInput(() => tensor.ReshapeAsMatrix().Data.Row.SelectMany(v => v.Data).ToArray(), context);
			setLastOutput(() => output.ReshapeAsMatrix().Data.Row.SelectMany(v => v.Data).ToArray(), context);

			//#if DEBUG
			//			Debug.Assert(output.ReshapeAsVector().IsEntirelyFinite());
			//			Debug.Assert(index.ReshapeAsVector().IsEntirelyFinite());
			//#endif

			var graphData = new Tensor4DGraphData(output);
            _AddNextGraphAction(context, graphData, () => new Backpropagation(this, index, tensor.ColumnCount, tensor.RowCount, output.ColumnCount, output.RowCount, output.Depth, _filterWidth, _filterHeight, _xStride, _yStride));
        }

		public (int width, int height, int depth) computeOutputShape()
		{
			int outputWidth = (inputShape.x - _filterWidth) / _xStride + 1;
			int outputHeight = (inputShape.y - _filterHeight) / _yStride + 1;
			return (outputWidth, outputHeight, inputShape.z);
		}

		public override string GetDescription()
		{
			var shape = computeOutputShape();

			return $"MaxPooling(filterHeigth: {this._filterHeight}, filterWidth: {this._filterWidth}, stride: {this._yStride} x {this._xStride}, inputShape: {inputShape} outputSize: {shape.height} x {shape.width} x {inputShape.z})";
		}

		protected override (string Description, byte[] Data) _GetInfo()
        {
            return ("MAX", _WriteData(WriteTo));
        }

        public override void ReadFrom(GraphFactory factory, BinaryReader reader)
        {
            _filterWidth = reader.ReadInt32();
            _filterHeight = reader.ReadInt32();
            _xStride = reader.ReadInt32();
            _yStride = reader.ReadInt32();
        }

        public override void WriteTo(BinaryWriter writer)
        {
            writer.Write(_filterWidth);
            writer.Write(_filterHeight);
            writer.Write(_xStride);
            writer.Write(_yStride);
        }
    }
}
