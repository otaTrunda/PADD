using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Utils.GUI;
using Utils.ExtensionMethods;

namespace Utils.Visualisation
{
	public class Demo
	{
		public static void Run()
		{
			var dataVisualiserComponent = new DataVisualiserComponent();
			var layer = new Layer(dataVisualiserComponent.dataVisualiser);

			layer.Add(new Func(Math.Log, dataVisualiserComponent.dataVisualiser.GenerateColor()));
			layer.Add(new Serie(Create.Array(10, i => Math.Sin(i)), dataVisualiserComponent.dataVisualiser.GenerateColor()));
			layer.Add(new DataPoints(
				Create.Array(1000, i => new PointD(
					(1 + i / 100.0) * Math.Sin(i),
					(1 + i / 100.0) * Math.Cos(i)
				)),
				dataVisualiserComponent.dataVisualiser.GenerateColor()
			));
			dataVisualiserComponent.dataVisualiser.AddLayer(layer);
			var form = new ControlViewer("sample graphs", dataVisualiserComponent);
			form.ShowDialog();
		}
	}
}
