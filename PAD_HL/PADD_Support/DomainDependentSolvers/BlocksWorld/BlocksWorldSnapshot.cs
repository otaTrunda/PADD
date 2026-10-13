using System;
using System.Collections.Generic;
using System.Linq;

namespace PADD.DomainDependentSolvers.BlocksWorld
{
	public class BlockSnapshot
	{
		public int ID;
		public string name;
		/// <summary>ID of the block that should be below this one in the goal, or -1.</summary>
		public int targetBlockBelowID;
		public bool isCorrect;
	}

	/// <summary>
	/// Immutable copy of a blocks-world state, used for visualization.
	/// </summary>
	public class BlocksWorldSnapshot
	{
		/// <summary>Each tower is listed from the block on the table upwards.</summary>
		public List<List<BlockSnapshot>> towers = new List<List<BlockSnapshot>>();
		/// <summary>Number of actions performed before this state.</summary>
		public int actionsCount;

		public static BlocksWorldSnapshot create(BlocksWorldProblem problem, int actionsCount)
		{
			var result = new BlocksWorldSnapshot() { actionsCount = actionsCount };
			foreach (var bottom in problem.blocksByIDs.Values.Where(b => b.isOnTable()))
			{
				var tower = new List<BlockSnapshot>();
				for (var block = bottom; block != null; block = block.currentBlockAbove)
				{
					tower.Add(new BlockSnapshot()
					{
						ID = block.ID,
						name = block.originalName,
						targetBlockBelowID = block.targetBlockBelow?.ID ?? -1,
						isCorrect = block.isCorrect()
					});
				}
				result.towers.Add(tower);
			}
			return result;
		}
	}
}
