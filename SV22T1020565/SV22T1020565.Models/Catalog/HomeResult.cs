
using SV22T1020565.Models.Catalog;

namespace SV22T1020565.Shop.Models
{
    public class HomeResult
    {
        public required List<Product> DataLatest { get; set; }
        public required List<Product> DataBest { get; set; }
        public required List<Product> DataFeatured { get; set; }

        public int Page { get; set; } = 1;
    }
}
