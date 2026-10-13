using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using PADD.DomainDependentSolvers.VisitAll;

namespace PADD.Visualizer.Domains
{
	/// <summary>
	/// Draws the VisitAll grid: visited cells are yellow, the current position is a violet circle, each cell shows its node ID.
	/// </summary>
	class VisitAllView : Control
	{
		static readonly IBrush background = new SolidColorBrush(Colors.Beige), visitedBrush = Brushes.Yellow,
			positionBrush = Brushes.BlueViolet, idBrush = Brushes.DarkCyan;
		static readonly IPen gridPen = new Pen(Brushes.Gray, 1);
		const double positionMarginPercent = 20;

		VisitAllDomain domain;
		VisitAllState state;

		public VisitAllDomain Domain
		{
			get => domain;
			set { domain = value; InvalidateVisual(); }
		}

		public VisitAllState State
		{
			get => state;
			set { state = value; InvalidateVisual(); }
		}

		public VisitAllView()
		{
			ClipToBounds = true;
		}

		public override void Render(DrawingContext context)
		{
			context.FillRectangle(background, new Rect(Bounds.Size));
			if (domain == null || domain.nodes.Count == 0)
				return;

			int gridWidth = domain.nodes.Max(n => n.gridCoordX) + 1;
			int gridHeight = domain.nodes.Max(n => n.gridCoordY) + 1;
			double tileSize = Math.Min(Bounds.Width / (gridWidth + 1), Bounds.Height / (gridHeight + 1));
			if (tileSize <= 0)
				return;
			var origin = new Point((Bounds.Width - gridWidth * tileSize) / 2, (Bounds.Height - gridHeight * tileSize) / 2);
			double fontSize = Math.Clamp(tileSize / 3.5, 6, 14);
			double margin = tileSize * positionMarginPercent / 100;

			foreach (var node in domain.nodes)
			{
				var tile = new Rect(origin.X + node.gridCoordX * tileSize, origin.Y + node.gridCoordY * tileSize, tileSize, tileSize);
				if (state?.visited[node.ID] == true)
					context.FillRectangle(visitedBrush, tile.Deflate(1));
				context.DrawRectangle(gridPen, tile);
				if (state?.position == node.ID)
					context.DrawEllipse(positionBrush, null, tile.Deflate(margin));
				var text = new FormattedText(node.ID.ToString(), System.Globalization.CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
					Typeface.Default, fontSize, idBrush);
				context.DrawText(text, tile.TopLeft + new Vector(2, 1));
			}
		}
	}
}
