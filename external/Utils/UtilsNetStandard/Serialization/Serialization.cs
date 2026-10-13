using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Text;
using System.Xml;

namespace UtilsNetStandard
{
	public static class DataContractSerialization
	{
		public static void SerializeToStream<T>(T obj, Stream ms)
		{
			DataContractSerializer serializer = new DataContractSerializer(typeof(T));

			var settings = new XmlWriterSettings()
			{
				Indent = true,
				IndentChars = "\t"
			};

			using (var writer = XmlWriter.Create(ms, settings))
			{
				serializer.WriteObject(writer, obj);
			}

			//serializer.WriteObject(ms, obj);
			ms.Position = 0;

			/*StreamWriter sw = new StreamWriter(ms);
			{
				
				//sw.WriteLine("Hello world");
				sw.Flush();
				
			}*/
		}

		public static byte[] SerializeToData<T>(T obj)
		{
			using (MemoryStream ms = new MemoryStream())
			{
				SerializeToStream(obj, ms);
				ms.Position = 0;
				return ms.ToArray();
			}
		}

		/// <summary>
		/// 
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="obj"></param>
		/// <param name="filename"></param>
		/// <param name="mode">CreateNew, OpenOrCreate or Append</param>
		public static void SerializeToFile<T>(T obj, string filename, FileMode mode)
		{
			using (var fs = new FileStream(filename, mode))
			{
				//using (StreamWriter sw = new StreamWriter(fs))
				SerializeToStream(obj, fs);
			}
		}

		public static T DeserializeFromFile<T>(string filename)
		{
			return DeserializeFromString<T>(File.ReadAllText(filename));
		}

		public static string SerializeToString<T>(T obj)
		{
			using (var ms = new MemoryStream())
			{
				SerializeToStream(obj, ms);
				return new StreamReader(ms).ReadToEnd();
			}
		}

		public static T DeserializeFromData<T>(byte[] data)
		{
			DataContractSerializer s = new DataContractSerializer(typeof(T));
			using (MemoryStream ms = new MemoryStream())
			{
				ms.Write(data, 0, data.Length);
				ms.Position = 0;
				return (T)s.ReadObject(ms);
			}
		}

		public static T DeserializeFromStream<T>(Stream ms)
		{
			DataContractSerializer s = new DataContractSerializer(typeof(T));
			return (T)s.ReadObject(ms);
		}

		public static T DeserializeFromString<T>(string s)
		{
			using (var ms = new MemoryStream())
			{
				StreamWriter streamWriter = new StreamWriter(ms);
				{
					streamWriter.WriteLine(s);
				}
				streamWriter.Flush();
				ms.Position = 0;
				return DeserializeFromStream<T>(ms);
			}
		}
	}
}
