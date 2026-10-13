using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using PADD.DomainDependentSolvers.BlocksWorld;

namespace PADD.Visualizer.Domains
{
	/// <summary>
	/// Draws a blocks-world state as towers standing on a table. Correctly placed blocks are green, the others red.
	/// Each block shows "name(ID)" and, in brackets, the ID of the block that should be below it in the goal (-1 = table / unspecified).
	/// </summary>
	public class BlocksWorldView : Control
	{
		static readonly IBrush correctBrush = Brushes.LightGreen, incorrectBrush = Brushes.Salmon, background = Brushes.WhiteSmoke;
		static readonly IPen blockPen = new Pen(Brushes.Black, 1), tablePen = new Pen(Brushes.SaddleBrown, 4);

		BlocksWorldSnapshot snapshot;
		int maxTowers = 1, maxHeight = 1;

		public BlocksWorldSnapshot Snapshot
		{
			get => snapshot;
			set { snapshot = value; InvalidateVisual(); }
		}

		/// <summary>
		/// Sets the size of the scene so that the block size doesn't change while stepping through states.
		/// </summary>
		public void setSceneSize(int maxTowers, int maxHeight)
		{
			this.maxTowers = Math.Max(1, maxTowers);
			this.maxHeight = Math.Max(1, maxHeight);
			InvalidateVisual();
		}

		public BlocksWorldView()
		{
			ClipToBounds = true;
		}

		public override void Render(DrawingContext context)
		{
			context.FillRectangle(background, new Rect(Bounds.Size));
			if (snapshot == null)
				return;

			const double margin = 20;
			double blockSize = Math.Min((Bounds.Width - 2 * margin) / (maxTowers * 2 - 1), (Bounds.Height - 2 * margin) / maxHeight);
			blockSize = Math.Clamp(blockSize, 10, 120);
			double tableY = margin + maxHeight * blockSize;
			context.DrawLine(tablePen, new Point(margin / 2, tableY + 2), new Point(margin + (maxTowers * 2 - 1) * blockSize + margin / 2, tableY + 2));

			double fontSize = Math.Clamp(blockSize / 4, 8, 14);
			for (int i = 0; i < snapshot.towers.Count; i++)
			{
				var tower = snapshot.towers[i];
				for (int j = 0; j < tower.Count; j++)
				{
					var block = tower[j];
					var rect = new Rect(margin + i * 2 * blockSize, tableY - (j + 1) * blockSize, blockSize, blockSize);
					context.DrawRectangle(block.isCorrect ? correctBrush : incorrectBrush, blockPen, rect);

					var text = new FormattedText(block.name + "(" + block.ID + ")\n[" + block.targetBlockBelowID + "]",
						System.Globalization.CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Typeface.Default, fontSize, Brushes.Black)
					{
						MaxTextWidth = blockSize - 4,
						MaxTextHeight = blockSize - 4,
						TextAlignment = TextAlignment.Center
					};
					context.DrawText(text, new Point(rect.X + 2, rect.Y + (blockSize - text.Height) / 2));
				}
			}
		}
	}
}
