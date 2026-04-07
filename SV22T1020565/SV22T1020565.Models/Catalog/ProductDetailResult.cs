using SV22T1020565.Models.Catalog;

namespace SV22T1020565.Shop.Models
{
    public class ProductDetailResult
    {
        public required List<Product> DataRelate { get; set; }
        public required Product Product { get; set; }
        public required List<ProductPhoto> Photos { get; set; }
        public required List<ProductAttribute> Attributes { get; set; }

    }
}
