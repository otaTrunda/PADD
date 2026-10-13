using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Color = Microsoft.Msagl.Drawing.Color;
using SystemColor = System.Drawing.Color;
using System.Runtime.Serialization;

namespace GraphUtils.Graphs
{
	[Serializable]
	public class GenericNode<T>
	{
		protected static int IDHolder = 0;
		protected int _ID;
		public string userString;

		public T label;
		protected SystemColor recomendedDrawwingColor = SystemColor.AliceBlue;

		public int ID => _ID;

		public GenericNode(T label)
		{
			this._ID = IDHolder++;
			this.label = label;
		}

		public GenericNode() :this(default(T))
		{
		}

		public GenericNode(T label, string userString)
			:this(label)
		{
			this.userString = userString;
		}

		public virtual string GetStringForDrawing(bool showIDs, bool showLabels)
		{
			StringBuilder sb = new StringBuilder();
			if (showIDs)
				sb.Append(this.ID + " ");
			if (showLabels)
				sb.Append(this.label.ToString() + " ");

			if (!string.IsNullOrEmpty(userString))
				sb.Append(userString);
			return sb.ToString();
		}

		/*
		public override bool Equals(object obj)
		{
			var node = obj as GraphNode;
			return node != null &&
				   _ID == node._ID;
		}

		public override int GetHashCode()
		{
			return -584414997 + _ID.GetHashCode();
		}
		*/

		public override string ToString()
		{
			return _ID.ToString();
		}

		public virtual SystemColor getRecomendedDrawingColor()
		{
			return recomendedDrawwingColor;
		}

		public virtual void SetRecommendedDrawingColor(SystemColor color)
		{
			this.recomendedDrawwingColor = color;
		}

	}

	[Serializable]
	public class GraphNode : GenericNode<int>
	{
		protected string _nodeText;

		public string nodeText => _nodeText != null && _nodeText != "" ? _nodeText : ID.ToString();

		public GraphNode(int intLabel)
			: base(intLabel)
		{
			//this.intLabel = intLabel;
			//this._data[intLabel] = 1;
		}

		public GraphNode()
			:this(0)
		{

		}

		public GraphNode(int nodeType, string nodeText) : this(nodeType)
		{
			this._nodeText = nodeText;
		}

		public override SystemColor getRecomendedDrawingColor()
		{
			if (colorsByLabel.ContainsKey(this.label))
				return colorsByLabel[label];
			return SystemColor.White;
		}


		public static Dictionary<int, SystemColor> colorsByLabel = new Dictionary<int, SystemColor>()
		{
			{ 0, SystemColor.Gray },
			{ 1, SystemColor.Red },
			{ 2, SystemColor.Green },
			{ 3, SystemColor.LightBlue },
			{ 4, SystemColor.Yellow },
			{ 5, SystemColor.White },
			{ 6, SystemColor.Plum },
			{ 7, SystemColor.Brown },
			{ 8, SystemColor.MistyRose },
			{ 9, SystemColor.LightGreen },
			{ 10, SystemColor.Orange },
			{ 11, SystemColor.Purple },
			{ 12, SystemColor.DarkKhaki },
			{ 13, SystemColor.Magenta },
		};
	}

	[Serializable]
	public class VectorGraphNode : GenericNode<float[]>
	{
		protected string _nodeText;

		public string nodeText => _nodeText != null && _nodeText != "" ? _nodeText : ID.ToString();

		public VectorGraphNode(float[] nodeLabel)
			:base(nodeLabel)
		{
			
		}

		public VectorGraphNode() : this(new float[0])
		{

		}

		public float[] vectorLabel => label;

		public void SetVectorLabel(float[] vectorLabel)
		{
			this.label = vectorLabel;
		}
	}

	[Serializable]
	[KnownType(typeof(GraphNodeFactory))]
	public abstract class GenericGraphNodeFactory<N, T> where N : GenericNode<T>
	{
		public abstract N Create(T label);
	}

	public static class GeneralFactory
	{
		public static object GetFactory<N, T>(N node) where N : GenericNode<T>
		{
			switch (node)
			{
				case GraphNode n:
					return GraphNodeFactory.singleton;
				case VectorGraphNode vn:
					return VectorGraphNodeFactory.singleton;
				default: throw new ArgumentException();
			}
		}
	}

	public class GenericFactory<T> : GenericGraphNodeFactory<GenericNode<T>, T>
	{
		public static GenericFactory<T> singleton = new GenericFactory<T>();

		private GenericFactory()
		{

		}

		public override GenericNode<T> Create(T label)
		{
			return new GenericNode<T>(label);
		}
	}

	[Serializable]
	public class GraphNodeFactory : GenericGraphNodeFactory<GraphNode, int>
	{
		public override GraphNode Create(int label)
		{
			return new GraphNode(label);
		}

		public static GraphNodeFactory singleton = new GraphNodeFactory();

		private GraphNodeFactory()
		{

		}
	}

	public class VectorGraphNodeFactory : GenericGraphNodeFactory<VectorGraphNode, float[]>
	{
		public override VectorGraphNode Create(float[] label)
		{
			return new VectorGraphNode(label);
		}
		public static VectorGraphNodeFactory singleton;

		private VectorGraphNodeFactory()
		{
		}

	}
}
