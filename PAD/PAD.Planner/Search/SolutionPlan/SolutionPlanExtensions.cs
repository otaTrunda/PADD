using System;
using System.Collections.Generic;

namespace PAD.Planner.Search
{
    /// <summary>
    /// Extension methods for solution plans.
    /// </summary>
    public static class SolutionPlanExtensions
    {
        /// <summary>
        /// Enables "foreach (var op in solutionPlan)" over the operators of a plan (used by the thesis code; reconstructed from the
        /// thesis version of PAD, which is not available).
        /// </summary>
        /// <param name="plan">Solution plan.</param>
        /// <returns>Enumerator of the plan operators.</returns>
        public static IEnumerator<IOperator> GetEnumerator(this ISolutionPlan plan)
        {
            if (plan is IEnumerable<IOperator> operators)
            {
                return operators.GetEnumerator();
            }
            throw new NotSupportedException($"The solution plan ({plan.GetType().Name}) is not a sequence of operators.");
        }
    }
}
