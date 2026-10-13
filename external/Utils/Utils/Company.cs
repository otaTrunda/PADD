using System;
using System.Collections;
using System.Text;
using System.Threading.Tasks;
using Utils;

namespace Utils
{
	class CompanyRemoteModel
	{
		public int id = 0;
		public string name = null;
		public string exchange = null;
		public string ticker = null;
		public long permId = 0;
	}

	class AssetRemoteModel
	{
		public int id = 0;
		public string symbol = null;
		public string assetType = null;
		public string exchange = null;
	}

	public class StockEodPriceDto
	{
		public DateTime TradingDay { get; set; }
		public float High { get; set; }
		public float Low { get; set; }
		public float Open { get; set; }
		public float Close { get; set; }
		public int Volume { get; set; }
		public float Value { get; set; }
	}

	class AssetDto
	{
		public int Id { get; set; }
		public string Symbol { get; set; }
		public string AssetTypeName { get; set; }
		public string ExchangeName { get; set; }
	}

	public class EntityAndAsset
	{
		public IEntity Company { get; set; }
		public double Relevance { get; set; }
		public IAsset Asset { get; set; }

		public EntityAndAsset(IEntity company, double relevance, IAsset asset)
		{
			Company = company;
			Relevance = relevance;
			Asset = asset;
		}

		public static EntityAndAsset GetStandardCompany(int id, double relevance)
		{
			var entity = AssetManager.GetCompanyByID(id);
			return new EntityAndAsset(entity, relevance, entity.GetDefaultAsset());
		}

		public static EntityAndAsset GetStandardCompany(string symbolOrTicker, double relevance)
		{
			var entity = AssetManager.GetStandardCompanyBySymbol(symbolOrTicker);
			return new EntityAndAsset(entity, relevance, entity.GetDefaultAsset());
		}

		public static EntityAndAsset GetStandardCompany(IEntity entity, double relevance)
		{
			return new EntityAndAsset(entity, relevance, entity.GetDefaultAsset());
		}

		public override int GetHashCode()
		{
			return Company.GetHashCode() * 13 + Asset.GetHashCode() + Relevance.GetHashCode();
		}

		public override bool Equals(object obj)
		{
			var other = obj as EntityAndAsset;
			if (other == null) return false;
			else
				return this.Relevance == other.Relevance &&
					this.Company.Equals(other.Company) &&
					this.Asset.Equals(other.Asset);
		}

		public EntityAndAsset(IEntity ent)
		{
			Company = ent;
			Relevance = 1d;
			Asset = ent.GetDefaultAsset();
		}

		public override string ToString()
		{
			return Asset.ToString();
		}
	}

	public enum CompanyBranch
	{
		biotechnology,
		technology,
	}
}
