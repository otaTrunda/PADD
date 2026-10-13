using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using Utils.Datastructures;
using Utils.ExtensionMethods;
using System.Net.Http;
using Newtonsoft.Json;
using Ai4Lab.Services.CompanyIfo.Dtos;

namespace Utils
{
	public interface IEntity
	{
		long EntityID { get; set; }
		int EntityTypeId { get; set; }
		long PermId { get; }
		string StandardName { get; set; }
		string Ticker { get; set; }

		bool Equals(object obj);
		IAsset GetDefaultAsset();
		int GetHashCode();
		string GetSymbol();
		string ToString();
	}

	public class Entity : IEntity
	{
		public long EntityID;
		public int EntityTypeId;
		public string StandardName;
		public string Ticker;
		public string Symbol;
		public long PermId;

		public string Sector;
		public string Industry;
		public IAsset DefaultAsset;
		public double LastMarketCap;
		public double LastVolume;
		public string Country;

		public Entity(string standardName, string ticker, string symbol, string sector,
			string industry, string Country, double marketCap, double volume)
		{
			StandardName = standardName;
			Ticker = ticker.Split('/', '^', '\\').First();
			Symbol = symbol;
			Sector = sector;
			Industry = industry;
			this.LastMarketCap = marketCap;
			this.LastVolume = volume;
			this.Country = Country;
		}

		int IEntity.EntityTypeId { get => EntityTypeId; set => EntityTypeId = value; }
		long IEntity.PermId => PermId;
		string IEntity.StandardName { get => StandardName; set => StandardName = value; }
		string IEntity.Ticker { get => Ticker; set => Ticker = value; }
		long IEntity.EntityID { get => EntityID; set => EntityID = value; }

		public IAsset GetDefaultAsset()
		{
			return DefaultAsset;
		}

		public string GetSymbol()
		{
			return Symbol;
		}

		public override string ToString()
		{
			return "[Entity]_" + this.Symbol;
		}
	}

	//public class Entity_OLD : Entity_OLD
	//{
	//	public static int CompanyEntityTypeId = 1;

	//	public int EntityTypeId { get; set; }
	//	public long EntityID { get; set; } // EntityId
	//	public string StandardName { get; set; }
	//	public string Ticker { get; set; }
	//	public long PermId => throw new NotImplementedException();

	//	private static EnvironmentVariable LanguageProcessingData = EnvironmentVariable.ByName("LanguageProcessingData");

	//	public string GetSymbol() => Ticker;

	//	//private static Dictionary<(int, long), Entity> knownEntitities = new Dictionary<(int, long), Entity>();
	//	private static Lazy<Dictionary<(int, long), Entity_OLD>> knownEntitities = new Lazy<Dictionary<(int, long), Entity_OLD>>(Initializer);
	//	private static Lazy<Dictionary<long, int>> _defaultAssetIds = new Lazy<Dictionary<long, int>>(loadDefaultAssetIdsLocalCache);
	//	static Dictionary<(int, long), Entity_OLD> Initializer()
	//	{
	//		return standardCompanies.Select(c => c.Value).ToDictionary(e => (1, e.EntityID));
	//	}

	//	static Dictionary<long, int> loadDefaultAssetIdsLocalCache()
	//	{
	//		// Load DefaultAssets from file. In case file does not exist create one for all entities in knownEntitities 
	//		string filePath = DefaultAssetIdsFilePath();
	//		FileInfo cachedFileInfo = new FileInfo(filePath);

	//		if (cachedFileInfo.Exists)
	//		{
	//			try
	//			{
	//				StreamReader sr = new StreamReader(filePath);
	//				string serializedData = sr.ReadToEnd();
	//				sr.Close();
	//				return JsonConvert.DeserializeObject<Dictionary<long, int>>(serializedData);
	//			}
	//			catch
	//			{
	//				// Console Info about failure to read from cache
	//			}
	//		}

	//		// Initialize cache file with 
	//		Dictionary<long, int> assetIds = new Dictionary<long, int>();
	//		foreach (KeyValuePair<(int, long), Entity_OLD> kv in knownEntitities.Value)
	//		{
	//			if (!assetIds.ContainsKey(kv.Key.Item2))
	//			{
	//				try
	//				{
	//					assetIds.Add(kv.Key.Item2, Entity_OLD.GetDefaultAssetId(kv.Key.Item2, false));
	//				}
	//				catch
	//				{
	//					// Console info. Some entities in knownEntitities have default asset Id isuue 
	//				}
	//			}
	//		}
	//		if (assetIds.Count > 0)
	//		{
	//			try
	//			{
	//				StreamWriter sr = new StreamWriter(filePath);
	//				sr.Write(JsonConvert.SerializeObject(assetIds));
	//				sr.Close();
	//			}
	//			catch (Exception e)
	//			{
	//				throw e;
	//			}
	//		}
	//		return assetIds;
	//	}

	//	private static string DefaultAssetIdsFilePath()
	//	{
	//		return $"{LanguageProcessingData.Value + @"\StockData\"}DefaultAssetIds.json";
	//	}

	//	private static void SaveDefaultAssetIdsLocalCache()
	//	{
	//		string filePath = DefaultAssetIdsFilePath();
	//		try
	//		{
	//			StreamWriter sw = new StreamWriter(filePath);
	//			sw.Write(JsonConvert.SerializeObject(_defaultAssetIds));
	//			sw.Close();
	//		}
	//		catch
	//		{
	//			// Console Info about failure to write to cache
	//		}
	//	}
	//	protected Entity_OLD(int entityTypeId, long entityID, string ticker, string standardName)
	//	{
	//		EntityTypeId = entityTypeId;
	//		EntityID = entityID;
	//		Ticker = ticker;
	//		StandardName = standardName;
	//	}

	//	protected static Entity_OLD GetEntityFromDb(long entityId, int entityTypeId = 1)
	//	{
	//		if (entityTypeId != 1)
	//			throw new Exception("GetEntityFromDb - Not supported entity type");

	//		var client = new HttpClient();
	//		string server = Ai4Lab.Configuration.Services.Company.Server;
	//		string port = Ai4Lab.Configuration.Services.Company.Port;
	//		string callPrefix = Ai4Lab.Configuration.Services.Company.CallPrefix;

	//		var jsonTextResponse = client.MyGet($"{callPrefix}/GetCompany?companyId={entityId}");

	//		var jsonText = jsonTextResponse.Content.ReadAsStringAsync().Result;
	//		if (jsonText == "")
	//			throw new Exception("Trying to deserialize empty string");
	//		CompanyDto company = Newtonsoft.Json.JsonConvert.DeserializeObject<CompanyDto>(jsonText);
	//		AssetDto asset = GetDefaultAsset((long)company.Id);

	//		Entity_OLD e = new Entity_OLD(entityTypeId, entityId, asset.Symbol, company.Name);
	//		if (!knownEntitities.Value.ContainsKey((entityTypeId, entityId)))
	//		{
	//			knownEntitities.Value.Add((e.EntityTypeId, e.EntityID), e);
	//		}
	//		return e;
	//	}
	//	private static AssetDto GetDefaultAsset(long entityId)
	//	{
	//		var client = new HttpClient();
	//		string server = Ai4Lab.Configuration.Services.Company.Server;
	//		string port = Ai4Lab.Configuration.Services.Company.Port;
	//		string callPrefix = Ai4Lab.Configuration.Services.Company.CallPrefix;

	//		var jsonTextResponse = client.MyGet($"{callPrefix}/GetDefaultAsset?companyId={entityId}");

	//		var jsonText = jsonTextResponse.Content.ReadAsStringAsync().Result;
	//		if (jsonText == "")
	//			throw new Exception("Trying to deserialize empty string");
	//		// KRI: GetDefaultAsset webservice method returns list. Needs to be fixed on server side.
	//		AssetDto assetDto = Newtonsoft.Json.JsonConvert.DeserializeObject<List<AssetDto>>(jsonText).Single();
	//		return assetDto;
	//	}
	//	public static Entity_OLD GetById(int entityTypeId, long entityID)
	//	{
	//		var key = (entityTypeId, entityID);
	//		if (knownEntitities.Value.ContainsKey(key))
	//			return knownEntitities.Value[key];
	//		if (entityTypeId != 1)
	//			throw new NotImplementedException("Only entities of type 'Company' are supported.");
	//		return Entity_OLD.GetEntityFromDb(entityID);
	//	}
	//	[Obsolete]
	//	public static Entity_OLD GetCompanyById(long entityID)
	//	{
	//		return GetById(1, entityID);
	//	}
	//	public static Entity_OLD PFE => GetStandardCompanyBySymbol("PFE");
	//	public static Entity_OLD NVS => GetStandardCompanyBySymbol("NVS");
	//	public static Entity_OLD AZN => GetStandardCompanyBySymbol("AZN");
	//	public static Entity_OLD SNY => GetStandardCompanyBySymbol("SNY");
	//	public static Entity_OLD TEVA => GetStandardCompanyBySymbol("TEVA");
	//	public static Entity_OLD NTEC => GetStandardCompanyBySymbol("NTEC");
	//	public static Entity_OLD MRK => GetStandardCompanyBySymbol("MRK");

	//	public static Entity_OLD Create(string symbol, string name, long id)
	//	{
	//		var res = new Entity_OLD(CompanyEntityTypeId, id, symbol, name);
	//		return res;
	//	}
	//	int? defaultAssetId = null;
	//	/// <summary>
	//	/// This is not correct way to access prices. Asset should be used from elsewhere!!!
	//	/// Permisable use case for this method is usage from fake database to get access to prices.
	//	/// </summary>
	//	/// <returns></returns>
	//	public virtual IAsset GetDefaultAsset()
	//	{
	//		if (!defaultAssetId.HasValue)
	//		{
	//			defaultAssetId = GetDefaultAssetId(EntityID);
	//		}
	//		return AssetManager.GetAssetByID(defaultAssetId.Value);
	//	}
	//	private static int GetDefaultAssetId(long entityId, bool useCache = true)
	//	{
	//		if (useCache && _defaultAssetIds.Value.ContainsKey(entityId))
	//		{
	//			return _defaultAssetIds.Value[entityId];
	//		}
	//		var client = new HttpClient();
	//		string server = Ai4Lab.Configuration.Services.Company.Server;
	//		string port = Ai4Lab.Configuration.Services.Company.Port;
	//		string callPrefix = Ai4Lab.Configuration.Services.Company.CallPrefix;
	//		var jsonTextResponse = client.MyGet($"{callPrefix}/GetDefaultAsset?companyId={entityId}");
	//		var jsonText = jsonTextResponse.Content.ReadAsStringAsync().Result;
	//		if (jsonText == "")
	//			throw new Exception("Trying to deserialize empty string");
	//		int defaultAssetId = Newtonsoft.Json.JsonConvert.DeserializeObject<AssetDto[]>(jsonText).Single().Id;

	//		if (useCache)
	//		{
	//			// Update the memory and file cache  only in case it has been already initialized
	//			_defaultAssetIds.Value.Add(entityId, (int)defaultAssetId);
	//			SaveDefaultAssetIdsLocalCache();
	//		}
	//		return (int)defaultAssetId;
	//	}
	//	public static List<Entity_OLD> GetTop10Companies()
	//	{
	//		return new List<Entity_OLD>()
	//		{
	//			standardCompanies["PFE"],
	//			standardCompanies["MRK"],
	//			standardCompanies["BMY"],
	//			standardCompanies["JNJ"],
	//			standardCompanies["GSK"],
	//			standardCompanies["AZN"],
	//			standardCompanies["TEVA"],
	//			standardCompanies["GILD"],
	//			standardCompanies["AMGN"],
	//		};
	//	}

	//	public static List<Entity_OLD> GetStandardCompanies()
	//	{
	//		return standardCompanies.Values.ToList();
	//	}

	//	private static Dictionary<string, Entity_OLD> standardCompanies = new Dictionary<string, Entity_OLD>
	//	{
	//		{"NVS", Entity_OLD.Create("NVS", "Novartis", 4550) },
	//		{"PFE", Entity_OLD.Create("PFE", "Pfizer", 4721) },
	//		{"AZN", Entity_OLD.Create("AZN", "AstraZeneca", 3140) },
	//		{"MRK", Entity_OLD.Create("MRK", "Merck & Company", 4387) },
	//		//{"SNY", Entity.Create("SNY", "Sanofi", 3220) }, // DeafultAsset Issue
	//		{"TEVA", Entity_OLD.Create("TEVA", "Teva", 5140) },
	//		//{"NTEC", Entity.Create("NTEC", "Intec", 1364) }, // DeafultAsset Issue
	//		//{"NBI", Entity.Create("NBI", "NASDAQ Biotechnology Index", 6547) }, // DeafultAsset Issue

	//		{"JNJ", Entity_OLD.Create("JNJ", "Johnson & Johnson", 4199) },

	//		{"GSK", Entity_OLD.Create("GSK", "GlaxoSmithKline PLC", 3966) },
	//		{"BMY", Entity_OLD.Create("BMY", "Bristol-Myers Squibb Company", 3325) },
	//		{"AMGN", Entity_OLD.Create("AMGN", "Amgen Inc.", 158) },
	//		{"AGN", Entity_OLD.Create("AGN", "Allergan plc.", 3018) },
	//		{"ABBV", Entity_OLD.Create("ABBV", "AbbVie Inc.", 2957) },
	//		{"BIIB", Entity_OLD.Create("BIIB", "Biogen Inc.", 341) },
	//		{"LLY", Entity_OLD.Create("LLY", "Eli Lilly and Company", 3738) },
	//		{"REGN", Entity_OLD.Create("REGN", "Regeneron Pharmaceuticals, Inc.", 2247) },
	//		{"GILD", Entity_OLD.Create("GILD", "Gilead Sciences, Inc.", 1132) },
	//		{"CELG", Entity_OLD.Create("CELG", "Celgene Corporation", 485) },

	//	};

	//	public static Entity_OLD GetStandardCompanyBySymbol(string symbol)
	//	{
	//		return standardCompanies[symbol];
	//	}

	//	public static bool tryParse(string s, out Entity_OLD c)
	//	{
	//		c = null;
	//		return false;
	//		/*var candidates = standardCompanies.Where(comp => comp.Value.nameVariants.Any(n => s.Contains(string.Join(" ",n))));
	//		if (candidates.Any())
	//		{
	//			if (candidates.Count() > 1)
	//				return false;
	//			c = candidates.Single().Value;
	//			return true;
	//		}*/
	//		return false;
	//	}

	//	public override int GetHashCode()
	//	{
	//		return (int)(EntityTypeId.GetHashCode() * 7919 + EntityID);
	//	}

	//	public override bool Equals(object obj)
	//	{
	//		var other = obj as Entity_OLD;
	//		if (other == null) return false;
	//		else return EntityID == other.EntityID && EntityTypeId == other.EntityTypeId;
	//	}

	//	public override string ToString()
	//	{
	//		return StandardName;
	//	}
	//}

}
