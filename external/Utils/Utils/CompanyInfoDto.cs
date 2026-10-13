using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

// Temporary file to be later replaced with Ai4Lab.Services.CompanyIfo.Dtos nuget library
namespace Ai4Lab.Services.CompanyIfo.Dtos
{
    public class CompanyDto
    {
        public int Id { get; set; }
        public string Name { get; set; }

        public string IpoYear { get; set; }

        public string PermId { get; set; }
        public SectorDto Sector { get; set; }
        public IndustryDto Industry { get; set; }

    }

    public class SectorDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }

    public class IndustryDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }

    public class AssetDto
    {
        public int Id { get; set; }
        public string Symbol { get; set; }
        public string AssetTypeName { get; set; }
        public string ExchangeName { get; set; }
    }
}
