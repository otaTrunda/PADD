using BrightWire.ExecutionGraph.Helper;
using BrightWire.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace BrightWire.ExecutionGraph.Node.Layer
{
	/// <summary>
	/// Convolutional neural network layer
	/// https://en.wikipedia.org/wiki/Convolutional_neural_network
	/// </summary>
	public class Convolutional : NodeBase
	{
		class Backpropagation : SingleBackpropagationBase<Convolutional>
		{
			readonly I3DTensor _im2Col;
			readonly int _inputWidth, _inputHeight, _inputDepth, _inputCount, _newWidth, _newHeight;
			static int biasUpdates = 0;

			/// <summary>
			/// Maximum allowed relative change of the value after processing one batch. E.g. if it is set to 1.5f, current value is 10 and the update tries to add (or subtract) 30,
			/// the new value will now be 25 (-5) instead of 40 (-20) which would happen without the cap.
			/// This should protect against exploding gradient problem. 
			/// Reasonable values are (1, 10]. 
			/// CAREFULL: values smaller than or equal to 1 will not allow the value to switch from positive to negative or the other way around.
			/// </summary>
			const float maxRelativeChangePerUpdate = 2.5f;

			/// <summary>
			/// The minimum allowed change per update. It is in ABSOLUTE values. Reasonable values are between 1e-10 a 1e-3.
			/// </summary>
			const float minAbsoluteChangePerUpdate = 1e-6f;

			/// <summary>
			/// If set to true, the maxRelativeChangePerUpdate and minAbsoluteChangePerUpdate parameters will take effect. Otherwise the size of a change is not limited.
			/// </summary>
			const bool useMinMaxCap = false;

			IVector minChange;

			public Backpropagation(Convolutional source, I3DTensor im2Col, int inputWidth, int inputHeight, int inputDepth, int inputCount, int newWidth, int newHeight)
				: base(source)
			{
				_im2Col = im2Col;
				_newWidth = newWidth;
				_newHeight = newHeight;
				_inputWidth = inputWidth;
				_inputHeight = inputHeight;
				minChange = _source._bias.Clone();
				minChange.ConstrainInPlace(minAbsoluteChangePerUpdate, minAbsoluteChangePerUpdate);
				_inputDepth = inputDepth;
				_inputCount = inputCount;
			}

			void _UpdateBias(IVector delta, ILearningContext context)
			{               
				/*
				biasUpdates++;
				Console.WriteLine("Updating bias. Current bias: [" + string.Join(" ", _source._bias.Data.Data) + "]" + " increment: [" + string.Join(" ", delta.Data.Data) + "]" + " learning rate: " + context.BatchLearningRate);
				Console.WriteLine("Bias updates performed: " + biasUpdates);
				*/

				if (useMinMaxCap)
				{
					var absDelta = delta.Abs();
					var change = absDelta.ConstrainByVectors(minChange, _source._bias.Abs(), 1, context.BatchLearningRate, maxRelativeChangePerUpdate);
					change = change.PointwiseMultiply(delta.Sign());
					var supposedChange = delta.Clone();
					supposedChange.Multiply(context.BatchLearningRate);

					_source._bias.AddInPlace(change);
				}
				else
					_source._bias.AddInPlace(delta, 1f, context.BatchLearningRate);
			}

			protected override IGraphData _Backpropagate(INode fromNode, IGraphData errorSignal, IContext context, IReadOnlyList<INode> parents)
			{
				var tensor = errorSignal.GetMatrix().ReshapeAs4DTensor(_newHeight, _newWidth, _source._filter.ColumnCount);
				var padding = _source._padding;

				// calculate the weight and bias updates
				using (var update = _im2Col.TransposeThisAndMultiply(tensor)) {
					var weightUpdate = update.CombineDepthSlices();
					var biasUpdate = tensor.ColumnSums();

					context.LearningContext.StoreUpdate(_source, weightUpdate, err => _source.Update(err, context.LearningContext));
					context.LearningContext.StoreUpdate(_source, biasUpdate, bu => _UpdateBias(bu, context.LearningContext));
				}

				if (_source._shouldBackpropagate) {
					var filters = _source._filter;
					var inputDepth = _source._inputDepth;
					var filterWidth = _source._filterWidth;
					var filterHeight = _source._filterHeight;
					var xStride = _source._xStride;
					var yStride = _source._yStride;

					var outputRows = _inputHeight + padding * 2;
					var outputColumns = _inputWidth + padding * 2;
					var outputDepth = _inputDepth;

					var reverseIm2Col = tensor.ReverseIm2Col(filters, outputRows, outputColumns, outputDepth, filterWidth, filterHeight, xStride, yStride);
					var delta = reverseIm2Col;
					if (padding > 0) {
						var delta2 = delta.RemovePadding(padding);
						delta.Dispose();
						delta = delta2;
					}
					return new Tensor4DGraphData(delta.ReshapeAsMatrix(), _inputHeight, _inputWidth, inputDepth);
				}
				return errorSignal;
			}
		}
		IGradientDescentOptimisation _updater;
		int _padding, _filterWidth, _filterHeight, _xStride, _yStride, _inputDepth, _filterCount;
		public IMatrix _filter;
		public IVector _bias;

		public void SetConvParameters(IMatrix filter, IVector bias)
		{
			this._filter.SubtractInPlace(_filter);
			this._filter.AddInPlace(filter);
			this._bias.SubtractInPlace(_bias);
			this._bias.AddInPlace(bias);
		}

		public int Padding { get => _padding; }
		public int FilterWidth { get => _filterWidth; }
		public int FilterHeight { get => _filterHeight; }
		public int StrideWidth { get => _xStride; }
		public int StrideHeight { get => _yStride; }
		public int InputDepth { get => _inputDepth; }
		public int FiltersCount { get => _filterCount; }

		bool _shouldBackpropagate;
		(int x, int y) _inputSize;

		public Convolutional(
			bool shouldBackpropagate,
			IWeightInitialisation weightInitialisation,
			Func<IMatrix, IGradientDescentOptimisation> updater,
			int inputDepth,
			int filterCount,
			int padding,
			int filterWidth,
			int filterHeight,
			int xStride, 
			int yStride,
			(int x, int y) inputSize = default,
			string name = null) : base(name)
		{
			_shouldBackpropagate = shouldBackpropagate;
			_padding = padding;
			_filterWidth = filterWidth;
			_filterHeight = filterHeight;
			_xStride = xStride;
			_yStride = yStride;
			_filterCount = filterCount;
			_inputDepth = inputDepth;
			_inputSize = inputSize;

			_bias = weightInitialisation.CreateBias(filterCount);
			_filter = weightInitialisation.CreateWeight(_filterWidth * _filterHeight * _inputDepth, filterCount);
			_updater = updater(_filter);
		}

		public int FilterCount => _filter.ColumnCount;

		protected override void _Dispose(bool isDisposing)
		{
			_filter.Dispose();
			_bias.Dispose();
		}

		public void Update(IMatrix delta, ILearningContext context)
		{
			_updater.Update(_filter, delta, context);
		}

		public override void ExecuteForward(IContext context)
		{
			var input = context.Data;
			var tensor = input.GetMatrix().ReshapeAs4DTensor(input.Rows, input.Columns, input.Depth);

			setLastInput(() => tensor.ReshapeAsMatrix().Data.Row.SelectMany(v => v.Data).ToArray(), context);

			var inputWidth = tensor.ColumnCount;
			var inputHeight = tensor.RowCount;
			var newWidth = ((inputWidth - _filterWidth + (2 * _padding)) / _xStride) + 1;
			var newHeight = ((inputHeight - _filterHeight + (2 * _padding)) / _yStride) + 1;

			if (_padding > 0)
				tensor = tensor.AddPadding(_padding);

			var im2Col = tensor.Im2Col(_filterWidth, _filterHeight, _xStride, _yStride);
			var outputSignal = im2Col.Multiply(_filter);
			outputSignal.AddToEachRow(_bias);
			var outputTensor = outputSignal.ReshapeAs4DTensor(newHeight, newWidth);

			setLastOutput(() => outputTensor.ReshapeAsMatrix().Data.Row.SelectMany(v => v.Data).ToArray(), context);
			Debug.Assert(outputTensor.Depth == FilterCount && outputTensor.Count == tensor.Count);

			var graphData = new Tensor4DGraphData(outputTensor);
			_AddNextGraphAction(context, graphData, () => new Backpropagation(this, im2Col, inputWidth, inputHeight, tensor.Depth, tensor.Count, newWidth, newHeight));
		}

		protected override (string Description, byte[] Data) _GetInfo()
		{
			return ("CON", _WriteData(WriteTo));
		}

		public override void ReadFrom(GraphFactory factory, BinaryReader reader)
		{
			var lap = factory?.LinearAlgebraProvider;

			_padding = reader.ReadInt32();
			_filterWidth = reader.ReadInt32();
			_filterHeight = reader.ReadInt32();
			_xStride = reader.ReadInt32();
			_yStride = reader.ReadInt32();
			_inputDepth = reader.ReadInt32();
			_shouldBackpropagate = reader.ReadBoolean();

			// read the bias parameters
			var bias = FloatVector.ReadFrom(reader);
			if (_bias == null)
				_bias = lap.CreateVector(bias);
			else
				_bias.Data = bias;

			// read the weight parameters
			var weight = FloatMatrix.ReadFrom(reader);
			if (_filter == null)
				_filter = lap.CreateMatrix(weight);
			else
				_filter.Data = weight;

			// read the updater
			if (_updater == null) {
				_updater = factory?.CreateWeightUpdater(_filter);
			}
		}

		public override void WriteTo(BinaryWriter writer)
		{
			writer.Write(_padding);
			writer.Write(_filterWidth);
			writer.Write(_filterHeight);
			writer.Write(_xStride);
			writer.Write(_yStride);
			writer.Write(_inputDepth);
			writer.Write(_shouldBackpropagate);

			_bias.Data.WriteTo(writer);
			_filter.Data.WriteTo(writer);
		}

		/// <summary>
		/// Computes the size of output that this layer produces based on size of inputs and size and count of filters.
		/// </summary>
		/// <returns></returns>
		public (int x, int y, int z) computeOutputSize()
		{
			int sizeY = (StrideWidth == 0 ? 0 : (_inputSize.y + (2 * Padding) - FilterWidth) / StrideWidth) + 1;
			int sizeX = (StrideHeight == 0 ? 0 : (_inputSize.x + (2 * Padding) - FilterHeight) / StrideHeight) + 1;
			return (sizeX, sizeY, _filterCount);
		}

		public override string GetDescription()
		{
			var outputSize = computeOutputSize();
			return $"Convolutional(inputSize: {_inputSize.x} x {_inputSize.y}, filtersCount: {this._filterCount}, filterSize: {_filterHeight} x {_filterWidth} ," +
				$" padding: {_padding}, stride: {StrideHeight} x {StrideWidth}, outputSize: {outputSize.x} x {outputSize.y} x {outputSize.z})";
		}

	}
}
