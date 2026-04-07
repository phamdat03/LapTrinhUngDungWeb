using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020565.BusinessLayers;
using SV22T1020565.Models.Catalog;
using SV22T1020565.Models.Common;
using SV22T1020565.Models.Sales; 
using SV22T1020565.Shop.Models;
using System.Diagnostics;

namespace SV22T1020565.Shop.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        // Th?ng nh?t tên Session v?i ProductController
        private const string SHOPPING_CART = "ShoppingCartShop";

        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// L?y gi? hàng t? Session s? d?ng OrderDetailViewInfo
        /// </summary>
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

        public async Task<IActionResult> Index(int page = 1) // Nh?n tham s? page
        {
            var latestInput = new ProductSearchInput() { Page = 1, PageSize = 4, SearchValue = "" };
            var bestInput = new ProductSearchInput() { Page = 1, PageSize = 6, SearchValue = "" };
            var featuredInput = new ProductSearchInput() { Page = 1, PageSize = 4, SearchValue = "" };

            var model = new HomeResult()
            {
                DataLatest = (await CatalogDataService.ListProductsAsync(latestInput)).DataItems,
                DataBest = (await CatalogDataService.ListProductsAsync(bestInput)).DataItems,
                DataFeatured = (await CatalogDataService.ListProductsAsync(featuredInput)).DataItems,
                Page = page // Gán giá tr? vào ?ây
            };

            return View(model);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        /// <summary>
        /// Thêm vào gi? hàng s? d?ng Model OrderDetailViewInfo
        /// </summary>
        [Authorize(Roles = $"{WebUserRoles.Customer}")]
        public async Task<IActionResult> AddToCart(int id = 0)
        {
            var product = await CatalogDataService.GetProductAsync(id);
            if (product == null)
            {
                return View("Error");
            }

            var shoppingCart = GetShoppingCart();
            var existsProduct = shoppingCart.FirstOrDefault(m => m.ProductID == id);

            if (existsProduct == null)
            {
                // Thêm m?i b?ng OrderDetailViewInfo
                shoppingCart.Add(new OrderDetailViewInfo()
                {
                    ProductID = product.ProductID,
                    ProductName = product.ProductName ?? "Không có tên",
                    Photo = product.Photo ?? "demo.png",
                    Unit = product.Unit,
                    SalePrice = product.Price,
                    Quantity = 1
                });
            }
            else
            {
                // N?u s?n ph?m ?ã t?n t?i thì t?ng s? l??ng
                existsProduct.Quantity += 1;
            }

            ApplicationContext.SetSessionData(SHOPPING_CART, shoppingCart);
            return RedirectToAction("Index");
        }
    }
}