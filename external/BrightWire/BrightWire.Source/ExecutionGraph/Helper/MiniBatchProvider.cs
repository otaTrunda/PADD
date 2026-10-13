using System;
using System.Collections.Generic;
using System.Linq;

namespace BrightWire.ExecutionGraph.Helper
{
    /// <summary>
    /// Divides epochs into a list of mini batches
    /// </summary>
    class MiniBatchProvider
    {
        class MiniBatchOperation : IGraphOperation
        {
            readonly IReadOnlyList<int> _rows;
            readonly MiniBatchProvider _provider;
            readonly Action<IMiniBatch> _handler;

            public MiniBatchOperation(IReadOnlyList<int> rows, MiniBatchProvider provider, Action<IMiniBatch> handler)
            {
                _rows = rows;
                _handler = handler;
                _provider = provider;
            }

            public void Execute(IExecutionContext executionContext)
            {
                var dataSource = _provider._dataSource;
                var miniBatch = dataSource.Get(executionContext, _rows);
                _handler(miniBatch);
            }
        }
        readonly IDataSource _dataSource;
        readonly bool _isStochastic;
		private Random r;

        public MiniBatchProvider(IDataSource dataSource, bool isStochastic)
        {
            _dataSource = dataSource;
            _isStochastic = isStochastic;
			r = isStochastic ? new Random() : new Random(0);
        }

        public IReadOnlyList<IGraphOperation> GetMiniBatches(int batchSize, Action<IMiniBatch> handler)
        {
            var ret = new List<IGraphOperation>();
			IEnumerable<IReadOnlyList<int>> buckets = _dataSource.GetBuckets();
			if (_isStochastic)
				//buckets.Shuffle();
				buckets = Utils.ExtensionMethods.RandomExtensionsAndShuffle.Randomly(buckets.ToList(), r);

			foreach (var bucket in buckets)
			{
                var range = Enumerable.Range(0, bucket.Count);
				var iterationOrder = (_isStochastic ? Utils.ExtensionMethods.RandomExtensionsAndShuffle.Randomly(range.ToList(), r) : range.ToList()).ToList();

                for (var j = 0; j < bucket.Count; j += batchSize) {
                    var maxRows = Math.Min(iterationOrder.Count, batchSize + j) - j;
                    var rows = iterationOrder.Skip(j).Take(maxRows).Select(i => bucket[i]).ToList();
                    ret.Add(new MiniBatchOperation(rows, this, handler));
                }
            }
            return ret;
        }
    }
}
