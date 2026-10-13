using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Formatters.Binary;

namespace Utils.Serialization
{
	/// <summary>
	///		Methods for binary serialization and deserialization of generic objects.
	///		Which can be used more easily even in one-liners compared
	///		to here-wrapped 10 lines default serialization methods.
	/// </summary>
	public static class BinarySerialization
	{
		public static T Deserialize<T>(string filename)
		{
			IFormatter formatter = new BinaryFormatter();
			using (Stream stream = new FileStream(filename, FileMode.Open, FileAccess.Read, FileShare.Read))
			{
				T obj = (T)formatter.Deserialize(stream);
				stream.Close();
				return obj;
			}
		}
		public static string TryReadAllText(string filename)
		{
			try
			{
				return File.ReadAllText(filename);
			}
			catch (OutOfMemoryException)
			{
				throw;
			}
			catch
			{
				return null;
			}
		}
		public static void Serialize<T>(T result, string fileName)
		{
			IFormatter formatter = new BinaryFormatter();
			Stream stream = new FileStream(fileName, FileMode.Create, FileAccess.Write, FileShare.None);
			formatter.Serialize(stream, result);
			stream.Close();
		}

		/// <summary>
		/// Serializes the object to an array of bytes
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="result"></param>
		/// <returns></returns>
		public static byte[] SerializeToData<T>(T result, bool compress = false)
		{
			IFormatter formatter = new BinaryFormatter();

			using (var stream = new MemoryStream())
			{
				formatter.Serialize(stream, result);
				stream.Position = 0;
				if (compress)
					return Compress(stream);
				else return stream.ToArray();
			}
		}

		public static string SerializeToString<T>(T result, bool compress = false)
		{
			return System.Convert.ToBase64String(SerializeToData<T>(result, compress: true));
		}

		public static T DeserializeFromString<T>(string input, bool isCompressed = false)
		{
			byte[] inputBytes = Convert.FromBase64String(input);
			return DeserializeFromData<T>(inputBytes, isCompressed: isCompressed);
		}

		private static byte[] Compress(Stream input)
		{
			using (var compressStream = new MemoryStream())
			using (var compressor = new DeflateStream(compressStream, CompressionMode.Compress))
			{
				input.CopyTo(compressor);
				compressor.Close();
				return compressStream.ToArray();
			}
		}

		private static Stream Decompress(byte[] input)
		{
			var output = new MemoryStream();

			using (var compressStream = new MemoryStream(input))
			using (var decompressor = new DeflateStream(compressStream, CompressionMode.Decompress))
				decompressor.CopyTo(output);

			output.Position = 0;
			return output;
		}

		/// <summary>
		/// Reads object previously serialized by SerializeToData
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="data"></param>
		/// <returns></returns>
		public static T DeserializeFromData<T>(byte[] data, bool isCompressed = false)
		{
			IFormatter formatter = new BinaryFormatter();
			if (isCompressed)
			{
				using (Stream stream = Decompress(data))
				{
					T obj = (T)formatter.Deserialize(stream);
					stream.Close();
					return obj;
				}
			}
			else
				using (Stream stream = new MemoryStream(data))
				{
					T obj = (T)formatter.Deserialize(stream);
					stream.Close();
					return obj;
				}
		}

		/// <summary>
		/// Serializes stream of elements to a single file. Doesn't throw exception when the number of elements is too large like the Serialize method does.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="obj"></param>
		/// <param name="fileName"></param>
		public static void SerializeEnumerable<T>(IEnumerable<T> obj, string fileName, bool compress = false)
		{
			var data = obj.Select(q => SerializeToData(q, compress));
			using (var metaWritter = new StreamWriter(fileName + ".meta.part"))
			{
				metaWritter.WriteLine(compress);
				using (var writter = new StreamWriter(fileName + ".part"))
				{
					foreach (var item in data)
					{
						char[] c = item.Select(b => (char)b).ToArray();
						writter.Write(c);
						metaWritter.WriteLine(item.Length);
					}
				}
			}
			File.Delete(fileName + ".meta");
			File.Delete(fileName);
			File.Move(fileName + ".meta.part", fileName + ".meta");
			File.Move(fileName + ".part", fileName);
		}

		/// <summary>
		/// Reads stream of elements previously serialized by SerializeEnumerable
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="fileName"></param>
		/// <returns></returns>
		public static IEnumerable<T> DeserializeEnumerable<T>(string fileName)
		{
			using (var metaReader = new StreamReader(fileName + ".meta"))
			{
				bool compressed = bool.Parse(metaReader.ReadLine());
				using (var reader = new StreamReader(fileName))
				{
					while (!metaReader.EndOfStream)
					{
						int length = int.Parse(metaReader.ReadLine());
						char[] data = new char[length];
						reader.ReadBlock(data, 0, length);

						var bytes = data.Select(c => (byte)c).ToArray();
						T obj = DeserializeFromData<T>(bytes, compressed);
						yield return obj;
					}
				}
			}
		}
	}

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

	public static class UniversalSerialization
	{
		public static T Deserialize<T>(string filename, SerializationType type)
		{
			switch (type)
			{
				case SerializationType.binary:
					return BinarySerialization.Deserialize<T>(filename);
				case SerializationType.Json:
					return JsonSerialization.Deserialize<T>(filename);
				default:
					throw new NotImplementedException();
			}

		}

		public static void Serialize<T>(T result, string fileName, SerializationType type)
		{
			switch (type)
			{
				case SerializationType.binary:
					BinarySerialization.Serialize(result, fileName);
					break;
				case SerializationType.Json:
					JsonSerialization.Serialize(result, fileName);
					break;
				default:
					throw new NotImplementedException();
			}

		}

		public static T Deserialize<T>(string filename, bool useJson)
		{
			return Deserialize<T>(filename, useJson ? SerializationType.Json : SerializationType.binary);
		}

		public static void Serialize<T>(T result, string fileName, bool useJson)
		{
			Serialize<T>(result, fileName, useJson ? SerializationType.Json : SerializationType.binary);
		}
	}

	public enum SerializationType
	{
		binary, Json
	}
}
