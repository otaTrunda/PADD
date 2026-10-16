using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Utils.Serialization
{
	/// <summary>
	/// JSON serialization (Newtonsoft.Json) of generic objects.
	/// </summary>
	public static class JsonSerialization
	{
		public static T Deserialize<T>(string filename)
		{
			return DeserializeFromString<T>(File.ReadAllText(filename));
		}

		public static T DeserializeFromString<T>(string json)
		{
			var res = Newtonsoft.Json.JsonConvert.DeserializeObject<T>(json);
			return res;
		}

		public static void Serialize<T>(T result, string fileName)
		{
			var json = Newtonsoft.Json.JsonConvert.SerializeObject(result);
			File.WriteAllText(fileName, json);
		}

		public static string SerializeToString<T>(T result)
		{
			var json = Newtonsoft.Json.JsonConvert.SerializeObject(result);
			return json;
		}
	}
}
