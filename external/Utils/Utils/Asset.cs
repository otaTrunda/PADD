using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using Utils.TimeSeries;
using Utils.Datastructures;
using Utils.ExtensionMethods;
using System.Net.Http;
using Newtonsoft.Json;
using System.Runtime.Serialization;

namespace Utils
{
	public interface IAsset
	{
		string AssetName { get; }
		int AssetId { get; }
		TimeSerie<double> ClosePrice { get; }
		TimeSerie<double> HighPrice { get; }
		TimeSerie<double> LowPrice { get; }
		TimeSerie<double> OpenPrice { get; }
		TimeSerie<double> ValuePrice { get; }
		TimeSerie<double> Volume { get; }

		bool Equals(object obj);
		int GetHashCode();
		TimeSerie<double> GetPrice();
		TimeSerie<double> GetPrice(DateTime start, DateTime end);
	}

	public static class AssetManager
	{
		private static Dictionary<string, Asset> allAssets;
		private static Dictionary<string, Entity> allEntities;

		private static string entitiesFilePath = @"D:\data\nasdaq_screener_1695061868299.csv";
		private static string assetsFolderpath = @"D:\data\data_2026_1_23\daily\us\nasdaq stocks";

		//private static string serializationPath = @"C:\Users\Já\Desktop\data\serialized.json";

		private static Lazy<Dictionary<string, Asset>> getAllAssets = new Lazy<Dictionary<string, Asset>>(() =>
		{
			if (allAssets == null) loadData(entitiesFilePath, assetsFolderpath);
			return allAssets;
		});

		private static Lazy<Dictionary<string, Entity>> getAllEntities = new Lazy<Dictionary<string, Entity>>(() =>
		{
			if (allAssets == null) loadData(entitiesFilePath, assetsFolderpath);
			return allEntities;
		});

		public static Dictionary<string, Asset> GetAllAssets()
		{
			return getAllAssets.Value;
		}

		public static Dictionary<string, Entity> GetAllEntities()
		{
			return getAllEntities.Value;
		}

		private static void loadData(string entitiesFilePath, string assetsFolderpath)
		{
			loadEntities(entitiesFilePath);
			loadAssets(assetsFolderpath);
			filterEntities();
		}

		private static void filterEntities()
		{
			allEntities = allEntities.Where(kv => kv.Value.DefaultAsset != null).ToDictionary(kv => kv.Key, kv => kv.Value);
		}

		private static void loadEntities(string filePath)
		{
			allEntities = new Dictionary<string, Entity>();
			var data = Utils.IO.IO_Utils.readTSV(filePath, delimiter: ",", containsHeader: true);
			foreach (var item in data)
			{
				Entity e = new Entity(item[1], item[0], item[0], item[9], item[10], item[6], 
					item[5] != "" ? double.Parse(item[5]) : 0, item[8] != "" ? double.Parse(item[8]) : 0);
				if (e.LastMarketCap < 1000) continue;   //too small company
				if (allEntities.ContainsKey(e.Ticker))
				{
					if (allEntities[e.Ticker].LastVolume < e.LastVolume) allEntities[e.Ticker] = e;
					continue;
				}
				allEntities.Add(e.Ticker, e);
			}
		}

		private static Asset loadAsset(string filePath)
		{
			List<List<string>> content = Utils.IO.IO_Utils.readTSV(filePath, delimiter: ",", containsHeader: true);
			var name = content.First()[0].Split('.').First();
			var openTS = parsePrice(2, 4, "open", content);
			var highTS = parsePrice(2, 5, "high", content);
			var lowTS = parsePrice(2, 6, "low", content);
			var closeTS = parsePrice(2, 7, "close", content);
			var volumeTS = parsePrice(2, 8, "volume", content);

			return new Asset(name, closeTS, highTS, lowTS, openTS, volumeTS);
		}

		private static TimeSerie<double> parsePrice(int dateColumn, int priceColumn, string serieName, List<List<string>> data)
		{
			return new TimeSerie<double>(data.Select(q =>
				new ValueRecord<double>(DateTimeParsers.ParseDateOnlyStyle_YYYYMMDD(q[dateColumn]), double.Parse(q[priceColumn]))).ToList(), serieName);
		}

		private static void loadAssets(string folderPath)
		{
			/*if (File.Exists(serializationPath))
			{
				allAssets = Serialization.UniversalSerialization
					.Deserialize<Dictionary<string, Asset>>(serializationPath, Serialization.SerializationType.binary);
			}*/
			allAssets = new Dictionary<string, Asset>();
			foreach (var item in Utils.IO.Directory.EnumerateAllFilesRecursivelly(folderPath))
			{
				if (item.Extension != ".txt") continue;
				if (item.Length == 0) continue;	//empty file
				var res = loadAsset(item.FullName);
				if (allEntities.ContainsKey(res.AssetName))
				{				
					allAssets.Add(res.AssetName, res);
					allEntities[res.AssetName].DefaultAsset = res;
				}
			}
			//Serialization.UniversalSerialization.Serialize(allAssets, serializationPath, Serialization.SerializationType.binary);
		}

		public static IAsset GetAssetByID(int assetID)
		{
			throw new NotImplementedException();
		}

		public static IEntity GetCompanyByID(int companyID)
		{
			throw new NotImplementedException();
		}

		public static IEntity GetById(int companyID, long id)
		{
			throw new NotImplementedException();
		}

		public static IEntity GetStandardCompanyBySymbol(string symbol)
		{
			return allEntities[symbol];
		}
	
		public static List<IEntity> GetTopCopaniesByMarketCap(int n)
		{
			return GetAllEntities().Values.OrderByDescending(e => e.LastMarketCap).Take(n).Cast<IEntity>().ToList();
		}
	}

	[Serializable]
	public class Asset : IAsset
	{
		private static int IDHolder = 0;

		public string AssetName;

		public int AssetId;

		public TimeSerie<double> ClosePrice;

		public TimeSerie<double> HighPrice;

		public TimeSerie<double> LowPrice;

		public TimeSerie<double> OpenPrice;

		public TimeSerie<double> Volume;

		public Asset(string assetName, 
			TimeSerie<double> closePrice, TimeSerie<double> highPrice, 
			TimeSerie<double> lowPrice, TimeSerie<double> openPrice, 
			TimeSerie<double> volume)
		{
			AssetName = assetName;
			AssetId = IDHolder++;
			ClosePrice = closePrice;
			HighPrice = highPrice;
			LowPrice = lowPrice;
			OpenPrice = openPrice;
			Volume = volume;
		}

		public TimeSerie<double> ValuePrice => ClosePrice;

		int IAsset.AssetId => AssetId;

		TimeSerie<double> IAsset.ClosePrice => ClosePrice;

		TimeSerie<double> IAsset.HighPrice => HighPrice;

		TimeSerie<double> IAsset.LowPrice => LowPrice;

		TimeSerie<double> IAsset.OpenPrice => OpenPrice;

		TimeSerie<double> IAsset.Volume => Volume;

		string IAsset.AssetName => AssetName;

		public TimeSerie<double> GetPrice()
		{
			return ClosePrice;
		}

		public TimeSerie<double> GetPrice(DateTime start, DateTime end)
		{
			return GetPrice().Between(start, end);
		}

		public override string ToString()
		{
			return "[Asset]_" + this.AssetName;
		}
	}

	//	public class Asset_OLD : IAsset
	//	{
	//		public static Asset_OLD NBI => GetAssetByID(6547);

	//		int assetId;
	//		public int AssetId => assetId;
	//		/*
	//		 * assetTypeId (unique for assetId. Can be derived from assetId)
	//		 * symbol (ticker in company table, Query for defaults joins on this columns.)
	//		 */

	//		public static bool UseCachedStockPrice = false;
	//		protected Lazy<MultiSerie<double>> priceData;
	//		protected Lazy<TimeSerie<double>> openPrice;
	//		protected Lazy<TimeSerie<double>> highPrice;
	//		protected Lazy<TimeSerie<double>> lowPrice;
	//		protected Lazy<TimeSerie<double>> closePrice;
	//		protected Lazy<TimeSerie<double>> valuePrice;

	//		private static Dictionary<int, Asset_OLD> assets = new Dictionary<int, Asset_OLD>();
	//		public static Asset_OLD GetAssetByID(int specificAssetID)
	//		{
	//			if (!assets.ContainsKey(specificAssetID))
	//				new Asset_OLD(specificAssetID);
	//			return assets[specificAssetID];
	//		}

	//		protected Lazy<TimeSerie<double>> volume;

	//		public TimeSerie<double> OpenPrice => openPrice.Value;
	//		public TimeSerie<double> HighPrice => highPrice.Value;
	//		public TimeSerie<double> LowPrice => lowPrice.Value;
	//		public TimeSerie<double> ClosePrice => closePrice.Value;
	//		public TimeSerie<double> ValuePrice => valuePrice.Value;
	//		public TimeSerie<double> Volume => volume.Value;

	//		protected Asset_OLD(int assetId)
	//		{
	//			assets.Add(assetId, this);
	//			//if (assets.ContainsKey(assetId))
	//			//	throw new ArgumentException();
	//			this.assetId = assetId;
	//			this.priceData = new Lazy<MultiSerie<double>>(() =>
	//				loadPrices()
	//			);
	//			this.openPrice = new Lazy<TimeSerie<double>>(() => priceData.Value.GetChannel(0));
	//			this.highPrice = new Lazy<TimeSerie<double>>(() => priceData.Value.GetChannel(1));
	//			this.lowPrice = new Lazy<TimeSerie<double>>(() => priceData.Value.GetChannel(2));
	//			this.closePrice = new Lazy<TimeSerie<double>>(() =>
	//			{
	//				var channel = priceData.Value.GetChannel(3);
	//				channel.Name = channel.Name.Replace("/Last", "");
	//				return channel;
	//			});
	//			this.volume = new Lazy<TimeSerie<double>>(() => priceData.Value.GetChannel(4));
	//			this.valuePrice = new Lazy<TimeSerie<double>>(() => priceData.Value.GetChannel(5));
	//			//this.type = EntityType.company;
	//		}

	//		public virtual TimeSerie<double> GetPrice()
	//		{
	//			return valuePrice.Value;
	//			//return closePrice.Value;
	//		}

	//		private ValueRecord<double[]> jsonToValueRecord(StockEodPriceDto json)
	//		{
	//			return new ValueRecord<double[]>(json.TradingDay,
	//				new double[]
	//				{
	//					json.Open,
	//					json.High,
	//					json.Low,
	//					json.Close,
	//					json.Volume,
	//					json.Value
	//				}
	//			);
	//		}
	//		private static EnvironmentVariable LanguageProcessingData = EnvironmentVariable.ByName("LanguageProcessingData");
	//		/// <summary>
	//		/// Path to a .tsv file containing price history for this company.
	//		/// </summary>
	//		private string priceFilePath => priceDirPath + $"assetID {assetId}" + ".tsv";
	//		private string priceDirPath => LanguageProcessingData.Value + @"\StockData\";
	//		private AssetRemoteModel getRemoteModel()
	//		{
	//			var client = new HttpClient();
	//			var jsonTextResponse = client.MyGet($"{Ai4Lab.Configuration.Services.Company.CallPrefix}/GetAsset?id=" + assetId);
	//			var jsonText = jsonTextResponse.Content.ReadAsStringAsync().Result;
	//			if (jsonText == "")
	//				throw new Exception("Trying to deserialize empty string");
	//			return Newtonsoft.Json.JsonConvert.DeserializeObject<AssetRemoteModel>(jsonText);
	//		}

	//		private MultiSerie<double> loadPrices()
	//		{
	//			DateTime yesterday = DateTime.Now.AddDays(-1);
	//			string fromDate = "1900-01-01";
	//			string toDate = $"{yesterday.Year}-{yesterday.Month}-{yesterday.Day}";
	//			string ticker = getRemoteModel().symbol;
	//			string uri = $"{Ai4Lab.Configuration.Services.Company.CallPrefix}/GetAssetEodPrices?ticker={ticker}&fromDate={fromDate}&toDate={toDate}";
	//			string stringResponse = String.Empty;
	//#if DEBUG
	//			if (Environment.MachineName == "A4L01" && UseCachedStockPrice)
	//			{
	//				return Serialization.BinarySerialization
	//					.Deserialize<MultiSerie<double>>(Path.Combine(Environment.GetEnvironmentVariable("LanguageProcessingData"), "fakeSerie.bin"));
	//			}

	//			if (Environment.MachineName == "A4L03" && false)
	//			{
	//				// I need this fast for debuging and repeated run.
	//				// I cannot wait 4 minutes for each program to start.
	//				// This is fast but not correct:
	//				stringResponse = System.IO.File.ReadAllText("prices.json");
	//			}
	//			else
	//			{
	//				if (Environment.MachineName == "A4L04" || Environment.MachineName == "A4L06")
	//				{
	//					stringResponse = LoadSerializedCachedStockEodPriceDtos(ticker);
	//				}


	//				if (stringResponse == String.Empty)
	//				{
	//					// KRI Data needs to be loaded from DB
	//					HttpResponseMessage response = new HttpClient().MyGet(uri);
	//					response.EnsureSuccessStatusCode();
	//					stringResponse = response.Content.ReadAsStringAsync().Result;
	//				}


	//				if (Environment.MachineName == "A4L04" || Environment.MachineName == "A4L06")
	//				{
	//					SaveSerializedCachedStockEodPriceDtos(ticker, stringResponse);
	//				}
	//			}
	//			// KRI Standard no DEBUG branch
	//#else

	//			HttpResponseMessage response = new HttpClient().MyGet(uri);
	//			response.EnsureSuccessStatusCode();
	//			stringResponse = response.Content.ReadAsStringAsync().Result;

	//#endif
	//			var array = JsonConvert.DeserializeObject<StockEodPriceDto[]>(stringResponse);
	//			if (array.Length == 0)
	//			{
	//				throw new Exception($"Could not get price of assetID {assetId} from server. Using CSV instead. TODO, change this behaviour!");
	//				return MultiSerie<double>.LoadFromTsv(priceFilePath, $"assetID {assetId}");
	//			}

	//			var valueRecords = array.Select(jsonToValueRecord);
	//			var channelNames = new[] {
	//				"Open",
	//				"High",
	//				"Low",
	//				"Close/Last",
	//				"Volume",
	//				"Value"
	//			};

	//			return new MultiSerie<double>(valueRecords.ToList(), $"assetID {assetId}", channelNames);
	//		}

	//		private string SerializedCachedStockEodPriceDtosFilePath(string ticker)
	//		{
	//			return $"{priceDirPath}{ticker}-SerializedCachedStockEodPriceDtos.json";
	//		}
	//		private string LoadSerializedCachedStockEodPriceDtos(string ticker)
	//		{
	//			string filePath = SerializedCachedStockEodPriceDtosFilePath(ticker);
	//			FileInfo cachedFileInfo = new FileInfo(filePath);

	//			if (cachedFileInfo.Exists && cachedFileInfo.CreationTime.Date == DateTime.Today.Date)
	//			{
	//				try
	//				{
	//					StreamReader sr = new StreamReader(filePath);
	//					string serializedStockPrices = sr.ReadToEnd();
	//					sr.Close();
	//					return serializedStockPrices;
	//				}
	//				catch
	//				{
	//					// Console Info about failure to read from cache
	//				}
	//			}
	//			// Read data from DB
	//			return String.Empty;
	//		}
	//		private void SaveSerializedCachedStockEodPriceDtos(string ticker, string serializedData)
	//		{
	//			string filePath = SerializedCachedStockEodPriceDtosFilePath(ticker);
	//			try
	//			{
	//				StreamWriter sw = new StreamWriter(filePath);
	//				sw.Write(serializedData);
	//				sw.Close();
	//			}
	//			catch
	//			{
	//				// Console Info about failure to write to cache
	//			}
	//		}
	//		public virtual TimeSerie<double> GetPrice(DateTime start, DateTime end)
	//		{
	//			return new TimeSerie<double>(
	//				GetPrice()
	//				.Where(pair => pair.timeStamp >= start && pair.timeStamp <= end)
	//				.ToList(), $"assetID {assetId}"
	//			);
	//		}

	//		public override bool Equals(object obj)
	//		{
	//			var other = obj as Asset_OLD;
	//			if (other == null) return false;
	//			else return this.AssetId == other.AssetId;
	//		}

	//		public override int GetHashCode()
	//		{
	//			return AssetId;
	//		}
	//	}

}
