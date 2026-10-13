using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Utils.TimeSeries
{
	[Serializable]
	public class ValueRecord<Val> : IComparable<ValueRecord<Val>>
	{
		public DateTime timeStamp;
		public Val value;

		public ValueRecord(DateTime timeStamp, Val value)
		{
			this.timeStamp = timeStamp;
			this.value = value;
		}

		public int CompareTo(ValueRecord<Val> other)
		{
			return this.timeStamp.Date.CompareTo(other.timeStamp.Date);
		}

		public override string ToString()
		{
			return timeStamp.ToShortDateString() + ": " + value.ToString();
		}
	}
}
