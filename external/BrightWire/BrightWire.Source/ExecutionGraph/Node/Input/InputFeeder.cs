using System.IO;
using System.Linq;

namespace BrightWire.ExecutionGraph.Node.Input
{
    public class InputFeeder : NodeBase
    {
        int _index;

        public InputFeeder(int index, string name = null) : base(name)
        {
            _index = index;
        }

        public override void ExecuteForward(IContext context)
        {
            var input = context.BatchSequence.Input[_index];
			setLastInput(() => input.GetMatrix().Data.Row.SelectMany(v => v.Data).ToArray(), context);
			setLastOutput(() => _lastInput, context);

			_AddNextGraphAction(context, input, null);
        }

        protected override (string Description, byte[] Data) _GetInfo()
        {
            return ("INPUT", _WriteData(WriteTo));
        }

        public override void WriteTo(BinaryWriter writer)
        {
            writer.Write(_index);
        }

        public override void ReadFrom(GraphFactory factory, BinaryReader reader)
        {
            _index = reader.ReadInt32();
        }

		public override string GetDescription()
		{
			return "INPUT (" + _index + ")";
		}
	}
}
