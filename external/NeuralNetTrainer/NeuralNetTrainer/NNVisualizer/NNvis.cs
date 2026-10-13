using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Microsoft.Msagl.Drawing;
using MSColor = Microsoft.Msagl.Drawing.Color;
using Color = System.Drawing.Color;
using Microsoft.Msagl.GraphViewerGdi;
using BrightWire;
using GraphUtils;
using BrightWire.ExecutionGraph.Node.Layer;
using Utils.ExtensionMethods;
using Utils.MachineLearning;
using UtilsNetStandard;

namespace NeuralNetTrainer.NNVisualizer
{
	/// <summary>
	/// Allows to visualize all layers of given network. It shows parameters as well as activation of each layer.
	/// </summary>
	public partial class NNvis : Form
	{
		protected static Dictionary<string, (MSColor color, Shape shape)> nodeAttributes = new Dictionary<string, (MSColor, Shape)>()
			{
				{ "LSTM", (MSColor.DarkOliveGreen, Shape.Box) },
				{ "SoftMax", (MSColor.LightBlue, Shape.Box) },
				{ "LeakyReLU", (MSColor.LightBlue, Shape.Box) },
				{ "ReLU", (MSColor.LightBlue, Shape.Box) },
				{ "FF", (MSColor.LightCoral, Shape.Box) },
				{ "Convolutional", (MSColor.SandyBrown, Shape.Box) },
				{ "DropOut", (MSColor.Gray, Shape.Circle)},
				{ "FlowThrough", (MSColor.GhostWhite, Shape.DoubleCircle)},
				{ "INPUT", (MSColor.GhostWhite, Shape.DoubleCircle)},
				{ "Flatten", (MSColor.GhostWhite, Shape.Circle)},
				{ "Backpropagate", (MSColor.GhostWhite, Shape.Circle)},
				{ "MaxPooling", (MSColor.Azure, Shape.Box)},
				{ "BackpropagateThroughTime", (MSColor.GhostWhite, Shape.Circle)},
			};

		protected static Dictionary<string, (bool hasInputs, bool hasParams, bool hasOutputs)> layerAttributes =
			new Dictionary<string, (bool hasInputs, bool hasParams, bool hasOutputs)>()
			{
				{ "LSTM", (true, true, true)  },
				{ "SoftMax", (true, false, true) },
				{ "LeakyReLU", (true, false, true) },
				{ "ReLU", (true, false, true) },
				{ "FF",  (true, true, true)},
				{ "Convolutional",  (true, true, true) },
				{ "DropOut",  (false, false, false)},
				{ "FlowThrough",  (false, false, false)},
				{ "INPUT",  (true, false, true)},
				{ "Flatten",  (false, false, false)},
				{ "Backpropagate",  (false, false, false)},
				{ "BackpropagateThroughTime",  (false, false, false)},
				{ "MaxPooling",  (true, false, true)},
			};

		protected static int IDHolder = 1;
		protected GViewer graphViewer;
		protected float[] input;
		protected (int x, int y) inputDimension;
		protected IGraphEngine currentNet;
		protected Node selectedNode = null;
		protected bool isConvolutional;

		protected Dictionary<int, float[,]> dataOnScreens = new Dictionary<int, float[,]>()
		{ { 0, null }, { 1, null }, { 2, null } };

		protected char[] separators = new char[] { ' ', '(', ')', ',' };

		protected void setInput(float[] data, int width, int height)
		{
			this.input = data;
			this.inputDimension = (height, width);
		}

		protected void executeNet()
		{
			if (!isConvolutional)
				currentNet.Execute(input);
			else
			{
				var dataTable = BrightWireProvider.CreateDataTableBuilder();
				dataTable.AddColumn(ColumnType.Tensor, "Inputs");
				dataTable.AddColumn(ColumnType.Vector, "Targets", isTarget: true);
				TrainingSample sample = new TrainingSample(input.ToDoubles(), new double[1]);
				var (inputs, targets) = sample.Reshape(inputDimension.y, inputDimension.x);
				dataTable.Add(inputs, targets);
				var built = dataTable.Build();
				var source = new BrightWire.ExecutionGraph.GraphFactory(currentNet.LinearAlgebraProvider).CreateDataSource(built);
				currentNet.Execute(source, 1);
			}
		}

		protected Dictionary<int, INode> layersByGraphNodeIDs;
		protected Dictionary<int, int> previousNodeIDByNodeID;
		protected Dictionary<int, (int[] inputShape, int[] paramsShape, int[] outputShape)> tensorShapesByNodeID;

		public NNvis()
		{
			InitializeComponent();
			this.graphViewer = new GViewer();
			right_panel.Controls.Add(this.graphViewer);
			graphViewer.Dock = DockStyle.Fill;
			layersByGraphNodeIDs = new Dictionary<int, INode>();
			previousNodeIDByNodeID = new Dictionary<int, int>();
			tensorShapesByNodeID = new Dictionary<int, (int[] inputShape, int[] paramsShape, int[] outputShape)>();

			graphViewer.MouseClick += GraphViewer_MouseClick;
		}

		private void GraphViewer_MouseClick(object sender, MouseEventArgs e)
		{
			if (graphViewer.SelectedObject is Node)
			{
				selectedNode = graphViewer.SelectedObject as Node;
				drawNodeInfo(selectedNode);
			}
		}

		protected void loadInput()
		{
			var form = new InputSelectionForm();
			form.ShowDialog(this);

			input = form.selectedData;
			if (input == null)
				return;
			inputDimension = (form.inputShape[0], form.inputShape.Length > 1 ? form.inputShape[1] : 1);
			executeNet();
		}

		protected void drawData(int screenIndex, float[,] data)
		{
			Image img = null;
			switch (screenIndex)
			{
				case 0:
					img = this.upper_pictureBox.Image;
					break;
				case 1:
					img = this.middle_pictureBox.Image;
					break;
				case 2:
					img = this.lower_pictureBox.Image;
					break;
				default:
					throw new ArgumentException();
			}
			dataOnScreens[screenIndex] = data;
			throw new NotImplementedException();
			//DrawingUtils.draw2DArray(data, img);
		}

		protected void drawData(int screenIndex, List<float[,]> data)
		{
			Image img = null;
			switch (screenIndex)
			{
				case 0:
					img = this.upper_pictureBox.Image;
					break;
				case 1:
					img = this.middle_pictureBox.Image;
					break;
				case 2:
					img = this.lower_pictureBox.Image;
					break;
				default:
					throw new ArgumentException();
			}
			dataOnScreens[screenIndex] = CollectionsExtenstensions.ConcatArrays(data, concatVertically: false);
			throw new NotImplementedException();
			//DrawingUtils.drawSeveralArrays(data, img);
		}

		protected void copyDataToClipboard(int screenIndex)
		{
			if (dataOnScreens[screenIndex] == null)
				return;

			char columnSeparator = '\t', rowSeparator = '\n';
			StringBuilder sb = new StringBuilder();

			float[,] data = dataOnScreens[screenIndex].Transpose();
			for (int i = 0; i < data.GetLength(0); i++)
			{
				for (int j = 0; j < data.GetLength(1); j++)
				{
					sb.Append(data[i, j]);
					sb.Append(columnSeparator);
				}
				sb.Append(rowSeparator);
			}
			Clipboard.SetText(sb.ToString());
		}

		protected void drawInputs(int nodeID, string layerType)
		{
			var inputs = getInputs(nodeID);
			if (layerType == "MaxPooling")
			{
				var previousConvolutionalID = previousNodeIDByNodeID[previousNodeIDByNodeID[nodeID]];
				var convOutputShape = getOutputs(previousConvolutionalID).tensorShape;

				var data = formatAsConvolutionalOutput(inputs.data, convOutputShape);
				drawData(0, data);
				return;
			}
			if (layerType == "ReLU")
			{
				var previousLayerID = previousNodeIDByNodeID[nodeID];
				var previousShape = getOutputs(previousLayerID).tensorShape;

				if (previousShape.Length == 1)  //previous is FF
				{
					drawData(0, inputs.data.Reshape(inputs.tensorShape.Length > 1 ? inputs.tensorShape[0] : 1));
					return;
				}

				var data = formatAsConvolutionalOutput(inputs.data, previousShape);
				drawData(0, data);
				return;
			}

			drawData(0, inputs.data.Reshape(inputs.tensorShape.Length > 1 ? inputs.tensorShape[0] : 1));
		}

		protected void drawParams(int nodeID, string layerType)
		{
			var parms = getParams(nodeID);
			if (parms.tensorShape.Length == 2)  //is FF layer
				drawData(1, parms.weights.Concat(parms.biases).ToArray().Reshape(parms.tensorShape[1]));
			if (layerType == "Convolutional")
			{
				//Console.WriteLine("Warning: convolutional layers will NOT visualize their biases!");
				float[,] paramsByFilters = (parms.weights.Concat(parms.biases).ToArray()).Reshape(parms.tensorShape[2]).Transpose();
				List<float[,]> filtersParams = Enumerable.Range(0, parms.tensorShape[2]).Select(i => paramsByFilters.Projection(0, i).Reshape(parms.tensorShape[1])).ToList();
				drawData(1, filtersParams);
			}
		}

		protected void drawOutputs(int nodeID, string layerType)
		{
			var outputs = getOutputs(nodeID);
			if (layerType == "Convolutional")
			{
				var d = formatAsConvolutionalOutput(outputs.data, outputs.tensorShape);
				drawData(2, d);
				return;
			}
			
			if (layerType == "ReLU")
			{
				var previousLayerID = previousNodeIDByNodeID[nodeID];
				var previousShape = getOutputs(previousLayerID).tensorShape;
				if (previousShape.Length == 1)  //previous is FF
				{
					drawData(2, outputs.data.Reshape(outputs.tensorShape.Length > 1 ? outputs.tensorShape[1] : 1));
					return;
				}
				var data = formatAsConvolutionalOutput(outputs.data, previousShape);
				drawData(2, data);
				return;
			}
			if (layerType == "MaxPooling")
			{
				var data = formatAsConvolutionalOutput(outputs.data, outputs.tensorShape);
				drawData(2, data);
				return;
			}

			drawData(2, outputs.data.Reshape(outputs.tensorShape.Length > 1 ? outputs.tensorShape[1] : 1));
		}

		protected void drawNodeInfo(Node node)
		{
			int nodeID = int.Parse(node.Id);
			INode layer = layersByGraphNodeIDs[nodeID];
			string layerDescription = layer.GetDescription();
			string layerType = layerDescription.Split(separators).First();

			if (layerType == "INPUT")
			{
				loadInput();
			}

			if (layerAttributes[layerType].hasInputs && this.input != null)
			{
				drawInputs(nodeID, layerType);
			}
			else
				drawNA(upper_pictureBox.Image);
			upper_pictureBox.Refresh();

			if (layerAttributes[layerType].hasParams)
			{
				drawParams(nodeID, layerType);
			}
			else
				drawNA(middle_pictureBox.Image);
			middle_pictureBox.Refresh();

			if (layerAttributes[layerType].hasOutputs && this.input != null)
			{
				drawOutputs(nodeID, layerType);
			}
			else
				drawNA(lower_pictureBox.Image);
			lower_pictureBox.Refresh();
		}

		protected void drawNA(Image img)
		{
			Graphics g = Graphics.FromImage(img);
			g.Clear(Color.WhiteSmoke);
			Pen p = new Pen(Color.Red, 5);
			g.DrawLine(p, 0, 0, img.Width, img.Height);
			g.DrawLine(p, 0, img.Height, img.Width, 0);
		}

		public void draw(IGraphEngine n)
		{
			currentNet = n;

			layersByGraphNodeIDs.Clear();

			lower_pictureBox.Image = new Bitmap(lower_pictureBox.Width, lower_pictureBox.Height);
			middle_pictureBox.Image = new Bitmap(middle_pictureBox.Width, middle_pictureBox.Height);
			upper_pictureBox.Image = new Bitmap(upper_pictureBox.Width, upper_pictureBox.Height);
			
			this.graphViewer.Graph = getMSAGLGraph(n);
			right_panel.Refresh();
		}

		protected Graph getMSAGLGraph(IGraphEngine network)
		{
			Graph g = new Graph();

			Node n = null;

			var t = network.Start;
			do
			{
				Node nextNode = addNode(t, g, n);
				if (n != null)
					g.AddEdge(n.Id, nextNode.Id);
				n = nextNode;
				if (t.Output.Count == 0)
					break;
				t = t.Output.First().SendTo;
			}
			while (t != null);

			return g;
		}

		protected Node addNode(INode networkLayer, Graph g, Node previousNode)
		{
			var splitted = networkLayer.GetDescription().Split(' ', '(', ')');
			var attributes = nodeAttributes[splitted[0]];
			if (splitted[0] == "Convolutional")
				isConvolutional = true;

			var node = g.AddNode((IDHolder++).ToString());
			node.Label.Text = getNodeLabel(networkLayer.GetDescription());

			node.Attr.FillColor = attributes.color;
			node.Attr.Shape = attributes.shape;
			layersByGraphNodeIDs.Add(int.Parse(node.Id), networkLayer);
			previousNodeIDByNodeID.Add(int.Parse(node.Id), previousNode == null ? -1 : int.Parse(previousNode.Id));

			return node;
		}

		protected List<float[,]> formatAsConvolutionalOutput(float[] data, int[] shape)
		{
			var shaped = Enumerable.Range(0, shape[2]).Select(i => data.Reshape(shape[0] * shape[1]).Projection(0, i)).ToList();
			var t1 = shaped.Select(t => t.Reshape(shape[0])).ToList();
			return t1;			
		}

		protected string getNodeLabel(string networkLayerDescription)
		{
			var splitted = networkLayerDescription.Split('(', ')', ',');
			return string.Join("\n", splitted);
		}

		protected (float[] data, int[] tensorShape) getInputs(int layerID)
		{
			var type = layersByGraphNodeIDs[layerID].GetDescription().Split(separators).First();
			int[] shape = new int[] { this.inputDimension.x };
			if (type == "INPUT" || type == "Convolutional")
				shape = new int[] { this.inputDimension.x, this.inputDimension.y };
			return (layersByGraphNodeIDs[layerID].GetLastInput(), shape);
		}

		protected (float[] weights, int[] tensorShape, float[] biases) getParams(int layerID)
		{
			INode n = layersByGraphNodeIDs[layerID];
			string type = n.GetDescription().Split(separators).First();
			switch (type)
			{
				case "FF":
					var ffLayer = (n as IFeedForward);
					return (ffLayer.Weight.Data.Row.SelectMany(r => r.Data).ToArray(), new int[] { ffLayer.InputSize, ffLayer.OutputSize }, ffLayer.Bias.Data.Data);
				case "Convolutional":
					var convLayer = (n as Convolutional);
					return (convLayer._filter.Data.Row.SelectMany(r => r.Data).ToArray(), new int[] { convLayer.FilterWidth, convLayer.FilterHeight, convLayer.FiltersCount },
						convLayer._bias.Data.Data);
				default:
					throw new ArgumentException();
			}
		}

		protected (float[] data, int[] tensorShape) getOutputs(int layerID)
		{
			int[] shape = new int[1];

			if (layersByGraphNodeIDs[layerID] is Convolutional)
			{
				var size = (layersByGraphNodeIDs[layerID] as Convolutional).computeOutputSize();
				shape = new int[] { size.x, size.y, size.z };
			}
			if (layersByGraphNodeIDs[layerID] is MaxPool)
			{
				var size = (layersByGraphNodeIDs[layerID] as MaxPool).computeOutputShape();
				shape = new int[] { size.height, size.width, size.depth };
			}
			if (layersByGraphNodeIDs[layerID] is FeedForward)
			{
				var size = (layersByGraphNodeIDs[layerID] as FeedForward).OutputSize;
				shape = new int[] { size };
			}
			return (layersByGraphNodeIDs[layerID].GetLastOutput(), shape);
		}

		private void NNvis_ResizeEnd(object sender, EventArgs e)
		{
			lower_pictureBox.Image = new Bitmap(lower_pictureBox.Width, lower_pictureBox.Height);
			middle_pictureBox.Image = new Bitmap(middle_pictureBox.Width, middle_pictureBox.Height);
			upper_pictureBox.Image = new Bitmap(upper_pictureBox.Width, upper_pictureBox.Height);
			if (selectedNode != null && selectedNode.Id != "2")
				drawNodeInfo(selectedNode);
		}

		private void handle_MouseClick(object sender, MouseEventArgs e)
		{
			int index = 0;
			if (e.Button == System.Windows.Forms.MouseButtons.Right)
			{
				if (sender == upper_pictureBox)
					index = 0;
				if (sender == middle_pictureBox)
					index = 1;
				if (sender == lower_pictureBox)
					index = 2;
			}
			copyDataToClipboard(index);
		}
	}
}
