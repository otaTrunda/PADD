using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Utils.Serialization
{
	using System;
	using System.Collections;
	using System.Collections.Generic;
	using System.Collections.ObjectModel;
	using System.Dynamic;
	using System.Linq;
	using System.Text;
	using Newtonsoft.Json.Linq;

	/// <summary>
	/// Parses JSON into a dynamic object. Originally based on System.Web's JavaScriptSerializer (not available in modern .NET);
	/// now parsed by Newtonsoft.Json, producing the same value types as JavaScriptSerializer did:
	/// objects as IDictionary&lt;string, object&gt;, arrays as ArrayList, integers as int (long if too big), other numbers as decimal.
	/// </summary>
	public sealed class DynamicJsonConverter
	{
		public static dynamic Deserialize(string json)
		{
			var value = ToPlainValue(JToken.Parse(json));
			return value is IDictionary<string, object> dictionary ? new DynamicJsonObject(dictionary) : value;
		}

		private static object ToPlainValue(JToken token)
		{
			switch (token.Type)
			{
				case JTokenType.Object:
					var dictionary = new Dictionary<string, object>();
					foreach (var property in ((JObject)token).Properties())
						dictionary[property.Name] = ToPlainValue(property.Value);
					return dictionary;
				case JTokenType.Array:
					return new ArrayList(((JArray)token).Select(ToPlainValue).ToList());
				case JTokenType.Integer:
					var integer = token.Value<long>();
					return integer >= int.MinValue && integer <= int.MaxValue ? (object)(int)integer : integer;
				case JTokenType.Float:
					return token.Value<decimal>();
				case JTokenType.Null:
				case JTokenType.Undefined:
					return null;
				default:
					return ((JValue)token).Value;
			}
		}

		#region Nested type: DynamicJsonObject

		private sealed class DynamicJsonObject : DynamicObject
		{
			private readonly IDictionary<string, object> _dictionary;

			public DynamicJsonObject(IDictionary<string, object> dictionary)
			{
				if (dictionary == null)
					throw new ArgumentNullException("dictionary");
				_dictionary = dictionary;
			}

			public override string ToString()
			{
				var sb = new StringBuilder("{");
				ToString(sb);
				return sb.ToString();
			}

			private void ToString(StringBuilder sb)
			{
				var firstInDictionary = true;
				foreach (var pair in _dictionary)
				{
					if (!firstInDictionary)
						sb.Append(",");
					firstInDictionary = false;
					var value = pair.Value;
					var name = pair.Key;
					if (value is string)
					{
						sb.AppendFormat("{0}:\"{1}\"", name, value);
					}
					else if (value is IDictionary<string, object>)
					{
						new DynamicJsonObject((IDictionary<string, object>)value).ToString(sb);
					}
					else if (value is ArrayList)
					{
						sb.Append(name + ":[");
						var firstInArray = true;
						foreach (var arrayValue in (ArrayList)value)
						{
							if (!firstInArray)
								sb.Append(",");
							firstInArray = false;
							if (arrayValue is IDictionary<string, object>)
								new DynamicJsonObject((IDictionary<string, object>)arrayValue).ToString(sb);
							else if (arrayValue is string)
								sb.AppendFormat("\"{0}\"", arrayValue);
							else
								sb.AppendFormat("{0}", arrayValue);

						}
						sb.Append("]");
					}
					else
					{
						sb.AppendFormat("{0}:{1}", name, value);
					}
				}
				sb.Append("}");
			}

			public override bool TryGetMember(GetMemberBinder binder, out object result)
			{
				if (!_dictionary.TryGetValue(binder.Name, out result))
				{
					// return null to avoid exception.  caller can check for null this way...
					result = null;
					return true;
				}

				result = WrapResultObject(result);
				return true;
			}

			public override bool TryGetIndex(GetIndexBinder binder, object[] indexes, out object result)
			{
				if (indexes.Length == 1 && indexes[0] != null)
				{
					if (!_dictionary.TryGetValue(indexes[0].ToString(), out result))
					{
						// return null to avoid exception.  caller can check for null this way...
						result = null;
						return true;
					}

					result = WrapResultObject(result);
					return true;
				}

				return base.TryGetIndex(binder, indexes, out result);
			}

			private static object WrapResultObject(object result)
			{
				var dictionary = result as IDictionary<string, object>;
				if (dictionary != null)
					return new DynamicJsonObject(dictionary);

				var arrayList = result as ArrayList;
				if (arrayList != null && arrayList.Count > 0)
				{
					return arrayList[0] is IDictionary<string, object>
						? new List<object>(arrayList.Cast<IDictionary<string, object>>().Select(x => new DynamicJsonObject(x)))
						: new List<object>(arrayList.Cast<object>());
				}

				return result;
			}
		}

		#endregion
	}
}
