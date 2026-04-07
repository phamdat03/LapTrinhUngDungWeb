using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020565.BusinessLayers;
using SV22T1020565.Models.Catalog;
using SV22T1020565.Models.Common;
using SV22T1020565.Models.Sales;
using SV22T1020565.Shop.Models;

namespace SV22T1020565.Shop.Controllers
{
    public class ProductController : Controller
    {
        private const string PRODUCT_SEARCH_CONDITION = "ProductSearchConditionShop";

        
        private const string SHOPPING_CART = "ShoppingCart";

        private List<OrderDetailViewInfo> GetShoppingCart()
        {
            var shoppingCart = ApplicationContext.GetSessionData<List<OrderDetailViewInfo>>(SHOPPING_CART);
            if (shoppingCart == null)
            {
                shoppingCart = new List<OrderDetailViewInfo>();
                ApplicationContext.SetSessionData(SHOPPING_CART, shoppingCart);
            }
            return shoppingCart;
        }

        [AllowAnonymous]
        public IActionResult Index()
        {
            var condition = ApplicationContext.GetSessionData<ProductSearchInput>(PRODUCT_SEARCH_CONDITION);
            if (condition == null)
            {
                condition = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = 12,
                    SearchValue = "",
                    CategoryID = 0,
                    SupplierID = 0,
                    MinPrice = 0,
                    MaxPrice = 0,
                };
            }
            return View(condition);
        }

        [AllowAnonymous]
        public async Task<IActionResult> Search(ProductSearchInput condition)
        {
            condition.SearchValue ??= "";
            if (condition.Page <= 0) condition.Page = 1;

            var result = await CatalogDataService.ListProductsAsync(condition);
            ApplicationContext.SetSessionData(PRODUCT_SEARCH_CONDITION, condition);

            return PartialView(result);
        }

        [AllowAnonymous]
        public async Task<IActionResult> Detail(int id = 0)
        {
            var product = await CatalogDataService.GetProductAsync(id);
            if (product == null) return RedirectToAction("Index");

            var relatedInput = new ProductSearchInput()
            {
                Page = 1,
                PageSize = 4,
                CategoryID = product.CategoryID ?? 0
            };
            var relatedResult = await CatalogDataService.ListProductsAsync(relatedInput);

            var model = new ProductDetailResult()
            {
                Product = product,
                DataRelate = relatedResult.DataItems.ToList(),
                Photos = (await CatalogDataService.ListPhotosAsync(id)).ToList(),
                Attributes = (await CatalogDataService.ListAttributesAsync(id)).ToList()
            };

            return View(model);
        }

        /// <summary>
        /// Thêm vào giỏ hàng qua AJAX (Trả về JSON)
        /// </summary>
        [AllowAnonymous]
        [HttpPost] 
        public async Task<IActionResult> AddToCart(int id = 0, int quantity = 1)
        {
            if (quantity <= 0) return Json(new { code = 0, message = "Số lượng không hợp lệ" });

            var product = await CatalogDataService.GetProductAsync(id);
            if (product == null) return Json(new { code = 0, message = "Sản phẩm không tồn tại" });

            var shoppingCart = GetShoppingCart();
            var existsProduct = shoppingCart.FirstOrDefault(m => m.ProductID == id);

            if (existsProduct == null)
            {
                shoppingCart.Add(new OrderDetailViewInfo()
                {
                    ProductID = product.ProductID,
                    ProductName = product.ProductName,
                    Photo = product.Photo ?? "demo.png",
                    Unit = product.Unit,
                    SalePrice = product.Price,
                    Quantity = quantity
                });
            }
            else
            {
                existsProduct.Quantity += quantity;
            }

            ApplicationContext.SetSessionData(SHOPPING_CART, shoppingCart);

            return Json(new
            {
                code = 1,
                message = $"Đã thêm {product.ProductName} vào giỏ hàng",
            
                cartCount = shoppingCart.Sum(i => i.Quantity)
            });
        }

        /// <summary>
        /// Xử lý Form POST từ trang Detail (Chuyển hướng trang)
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        [AllowAnonymous]
        public async Task<IActionResult> AddToCartDetail(int productID, int quantity)
        {
           
            var product = await CatalogDataService.GetProductAsync(productID);
            if (product != null && quantity > 0)
            {
                var shoppingCart = GetShoppingCart();
                var existsProduct = shoppingCart.FirstOrDefault(m => m.ProductID == productID);

                if (existsProduct == null)
                {
                    shoppingCart.Add(new OrderDetailViewInfo()
                    {
                        ProductID = product.ProductID,
                        ProductName = product.ProductName,
                        Photo = product.Photo ?? "demo.png",
                        Unit = product.Unit,
                        SalePrice = product.Price,
                        Quantity = quantity
                    });
                }
                else
                {
                    existsProduct.Quantity += quantity;
                }
                ApplicationContext.SetSessionData(SHOPPING_CART, shoppingCart);
            }

            return RedirectToAction("ShowCart", "Order");
        }
    }
}