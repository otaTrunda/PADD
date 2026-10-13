using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;

namespace Utils.MachineLearning
{
	[Serializable]
	public abstract class NNLayer
	{
		[JsonProperty(Order = -2)]
		public abstract string Type { get; }
		/*public virtual int OutputSize
		{
			get
			{
				throw new NotImplementedException();
			}
		}*/

		public abstract string Serialize();

		internal static NNLayer ParseAbstract(dynamic layer)
		{
			switch ((string)layer.Type)
			{
				case ConvolutionalLayer.TypeName:
					return ConvolutionalLayer.Parse(layer);
				case DropOutLayer.TypeName:
					return DropOutLayer.Parse(layer);
				case FlatteningLayer.TypeName:
					return FlatteningLayer.Parse(layer);
				case GraphConvolutionalLayer.TypeName:
					return GraphConvolutionalLayer.Parse(layer);
				case NNDenseLayer.TypeName:
					return NNDenseLayer.Parse(layer);
				case PoolingLayer.TypeName:
					return PoolingLayer.Parse(layer);
				case LSTMLayer.TypeName:
					return LSTMLayer.Parse(layer);
				case GRULayer.TypeName:
					return GRULayer.Parse(layer);
				case ActivationFunctionLayer.TypeName:
					return ActivationFunctionLayer.Parse(layer);
				default:
					throw new NotImplementedException();
			}
		}
	}

	[Serializable]
	public class NNDenseLayer : NNLayer
	{
		int size;
		public NNDenseLayer(int size)
		{
			this.size = size;
		}
		public int OutputSize => this.size;

		public const string TypeName = "DenseLayer";
		public override string Type => TypeName;

		public static List<NNLayer> FromArray(params int[] sizes)
		{
			return sizes
				.SelectMany(size =>
					new NNLayer[] {
						new NNDenseLayer(size),
						new ActivationFunctionLayer(ActivationFunction.Relu)
					}
				)
				.ToList<NNLayer>();
		}
		public override string ToString()
		{
			return size.ToString();
		}

		public override string Serialize()
		{
			throw new NotImplementedException();
		}

		internal static NNLayer Parse(dynamic layer)
		{
			int size = (int)layer.OutputSize;
			return new NNDenseLayer(size);
		}
	}

	[Serializable]
	public enum ActivationFunction
	{
		Relu, LeakyRelu, Sigmoid, SoftMax, TanhA, Identity
	}

	[Serializable]
	public class ActivationFunctionLayer : NNLayer
	{
		[JsonConverter(typeof(StringEnumConverter))]
		public ActivationFunction ActivationFunction { get; }
		public const string TypeName = "ActivationFunctionLayer";
		public override string Type => TypeName;

		public ActivationFunctionLayer(ActivationFunction ActivationFunction)
		{
			this.ActivationFunction = ActivationFunction;
		}

		private string getStrActivationFunction()
		{
			switch (ActivationFunction)
			{
				case ActivationFunction.Relu:
					return "ReluActivation";
				case ActivationFunction.LeakyRelu:
					return "LeakyReluActivation";
				case ActivationFunction.Sigmoid:
					return "SigmoidActivation";
				case ActivationFunction.SoftMax:
					return "SoftMaxActivation";
				case ActivationFunction.TanhA:
					return "TanhActivation";
				case ActivationFunction.Identity:
					return "Identity";
				default:
					throw new NotImplementedException();
			}
		}

		internal static NNLayer Parse(dynamic layer)
		{
			if (!Enum.TryParse<ActivationFunction>((string)layer.ActivationFunction, out ActivationFunction activationFunction))
				throw new NotImplementedException();
			return new ActivationFunctionLayer(activationFunction);
		}

		public override string Serialize() => 
			throw new NotImplementedException();
	}

	[Serializable]
	public class FlatteningLayer : NNLayer
	{
		public const string TypeName = "FlatteningLayer";
		public override string Type => TypeName;

		internal static NNLayer Parse(dynamic layer)
		{
			return new FlatteningLayer();
		}

		public override string Serialize() => "FlatteningLayer";
	}

	[Serializable]
	public class DropOutLayer : NNLayer
	{
		public readonly double DropOutProbability;
		public DropOutLayer(double dropOutProbability)
		{
			this.DropOutProbability = dropOutProbability;
		}

		public const string TypeName = "DropOut";
		public override string Type => TypeName;

		public override string Serialize()
		{
			return "DropOut " + DropOutProbability;
		}

		internal static NNLayer Parse(dynamic layer)
		{
			return new DropOutLayer(
				(double)layer.DropOutProbability
			);
		}
	}
	[Serializable]
	public class LSTMLayer : NNLayer
	{
		public readonly int memorySize;
		public LSTMLayer(int memorySize)
		{
			this.memorySize = memorySize;
		}

		public const string TypeName = "LSTMLayer";
		public override string Type => TypeName;

		public override string Serialize()
		{
			throw new NotImplementedException();
		}

		internal static NNLayer Parse(dynamic layer)
		{
			return new LSTMLayer(layer.memorySize);
		}
	}

	[Serializable]
	public class GRULayer : NNLayer
	{
		public readonly int memorySize;
		public GRULayer(int memorySize)
		{
			this.memorySize = memorySize;
		}

		public const string TypeName = "GRULayer";
		public override string Type => TypeName;

		public override string Serialize()
		{
			throw new NotImplementedException();
		}

		internal static NNLayer Parse(dynamic layer)
		{
			return new GRULayer(layer.memorySize);
		}
	}

	[Serializable]
	public class GraphConvolutionalLayer : NNLayer
	{
		public readonly int graphFilterSize, filterPositions, filtersCount, graphNodeLabelSize;

		public GraphConvolutionalLayer(int graphFilterSize, int filterPositions, int filtersCount, int graphNodeLabelSize)
		{
			this.graphFilterSize = graphFilterSize;
			this.filterPositions = filterPositions;
			this.filtersCount = filtersCount;
			this.graphNodeLabelSize = graphNodeLabelSize;
		}

		public const string TypeName = "GraphConvolutional";
		public override string Type => TypeName;

		public override string Serialize()
		{
			throw new Exception("TODO filtersCount, graphNodeLabelSize is uninitialized");
			//return "GraphConvolutional " + filtersCount + " " + graphFilterSize + " " + graphNodeLabelSize + " " + filterPositions;
		}

		internal static NNLayer Parse(dynamic layer)
		{
			int graphFilterSize = (int)layer.graphFilterSize;
			int filterPositions = (int)layer.filterPositions;
			int filtersCount = (int)layer.filtersCount;
			int graphNodeLabelSize = (int)layer.graphNodeLabelSize;
			return new GraphConvolutionalLayer(
				graphFilterSize,
				filterPositions,
				filtersCount,
				graphNodeLabelSize
			);
		}
	}
	[Serializable]
	public enum PoolingFunction
	{
		Max, Average
	}
	[Serializable]
	public class PoolingLayer : NNLayer
	{
		public PoolingLayer(
			PoolingFunction poolingFunction,
			int[] stride,
			int[] filterSizes
		)
		{
			this.poolingFunction = poolingFunction;
			this.stride = stride;
			this.filterSizes = filterSizes;
		}

		[JsonConverter(typeof(StringEnumConverter))]
		PoolingFunction poolingFunction;
		int[] stride;
		int[] filterSizes;

		public const string TypeName = "PoolingLayer";
		public override string Type => TypeName;

		public override string Serialize()
		{
			throw new NotImplementedException();

		}

		internal static NNLayer Parse(dynamic layer)
		{
			PoolingFunction poolingFunction = (PoolingFunction)layer.poolingFunction;
			int[] stride = (int[])layer.stride;
			int[] filterSizes = (int[])layer.filterSizes;
			return new PoolingLayer(
				poolingFunction,
				stride,
				filterSizes
			);
		}
	}
	[Serializable]
	public class ConvolutionalLayer : NNLayer
	{
		public readonly int[] Stride;
		public readonly int[] FilterSizes;
		public readonly int[] Padding;
		public readonly int FiltersCount;

		public ConvolutionalLayer(
			int[] filterSizes,
			int[] stride,
			int[] padding,
			int filtersCount
		)
		{
			this.FilterSizes = filterSizes;
			this.Stride = stride;
			this.Padding = padding;
			this.FiltersCount = filtersCount;
		}

		public const string TypeName = "Convolutional";
		public override string Type => TypeName;

		public override string Serialize()
		{
			return "Convolutional " + FiltersCount + " " + string.Join(",", Padding) + " " + string.Join(",", FilterSizes) + " " + string.Join(",", Stride);
		}

		internal static NNLayer Parse(dynamic layer)
		{
			int[] stride = (int[])layer.Stride;
			int[] filterSizes = (int[])layer.FilterSizes;
			int[] padding = (int[])layer.Padding;
			int filtersCount = (int)layer.FiltersCount;
			return new ConvolutionalLayer(
				filterSizes,
				stride,
				padding,
				filtersCount
			);
		}
	}
}
