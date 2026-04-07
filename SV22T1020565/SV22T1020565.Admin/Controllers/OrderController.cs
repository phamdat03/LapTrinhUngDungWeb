using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SV22T1020565.BusinessLayers;
using SV22T1020565.Models.Catalog;
using SV22T1020565.Models.Sales;
using System.Buffers;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Threading.Tasks;

namespace SV22T1020565.Admin.Controllers
{
    /// <summary>
    /// Các chức năng liên quan đến nghiệp vụ bán hàng
    /// </summary>
    //[Authorize(Roles = $"{WebUserRoles.Sales},{WebUserRoles.Administrator}")] //[Authorize(Roles = "sales,admin")]
    public class OrderController : Controller
    {
        private const String PRODUCT_SEARCH = "SearchProductToSale";

        /// <summary>
        /// Giao diện danh sách đơn hàng
        /// </summary>
        /// 
        private const int PAGESIZE = 10;
        private const string ORDER_SEARCH = "OrderSearchInput";

 
        public int PageSize { get; private set; } = 10;
        public string SearchValue { get; private set; } = string.Empty;

        /// <summary>
        /// Giao diện danh sách đơn hàng
        /// </summary>
        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<OrderSearchInput>(ORDER_SEARCH);
            if (input == null)
            {
                input = new OrderSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = "",
                    Status = 0, // 0 đại diện cho trạng thái "Tất cả"
                    DateFrom = null,
                    DateTo = null
                };
            }
            return View(input);
        }


        /// <summary>
        /// Tìm kiếm, lọc và phân trang đơn hàng
        /// </summary>
        /// <summary>
        /// Tìm kiếm, lọc và phân trang đơn hàng
        /// </summary>
        public async Task<IActionResult> Search(OrderSearchInput input, string dateRange)
        {
            input.SearchValue ??= "";

            // Xử lý DateFrom và DateTo từ chuỗi (vì date-picker gửi dạng dd/MM/yyyy)
            if (!string.IsNullOrWhiteSpace(Request.Query["DateFrom"]))
            {
                if (DateTime.TryParseExact(Request.Query["DateFrom"], "dd/MM/yyyy",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime fromDate))
                {
                    input.DateFrom = fromDate.Date;
                }
            }

            if (!string.IsNullOrWhiteSpace(Request.Query["DateTo"]))
            {
                if (DateTime.TryParseExact(Request.Query["DateTo"], "dd/MM/yyyy",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime toDate))
                {
                    input.DateTo = toDate.Date;   // Repository sẽ xử lý thành cuối ngày
                }
            }

            var result = await SalesDataService.ListOrdersAsync(input);

            ApplicationContext.SetSessionData(ORDER_SEARCH, input);
            return PartialView(result);
        }
        public IActionResult Create()
        {
            var input = ApplicationContext.GetSessionData<ProductSearchInput>(PRODUCT_SEARCH);
            if (input == null)
            {
                input = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = 3,
                    SearchValue = "",
                    CategoryID = 0,
                    SupplierID = 0,
                    MinPrice = 0,
                    MaxPrice = 0
                };
            }
            return View(input);
        }
        public async Task<IActionResult> SearchProduct(ProductSearchInput input)
        {
            var result = await CatalogDataService.ListProductsAsync(input);
            ApplicationContext.SetSessionData(PRODUCT_SEARCH, input);
            return View(result);
        }

        public IActionResult ShowCart()
        {
            var cart = ShoppingCartService.GetShoppingCart();
            return View(cart);
        }
        /// <summary>
        /// Hiển thị thông tin của 1 đơn hàng và điều hướng đến các chức năng xử lý đơn hàng
        /// </summary>
        /// <param name="id">Mã của đơn hàng</param>
        /// <returns></returns>
        public async Task<IActionResult> Detail(int id)
        {
            // 1. Lấy thông tin đơn hàng (trả về kiểu OrderViewInfo đã có đủ tên khách, nhân viên, shipper)
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null)
                return RedirectToAction("Index");

            // 2. Lấy danh sách mặt hàng của đơn hàng này
            var details = await SalesDataService.ListDetailsAsync(id);

            // 3. Truyền dữ liệu sang View thông qua một Tuple hoặc ViewModel
            // Ở đây tôi dùng Tuple cho nhanh: Item1 là Order, Item2 là List Details
            var model = new Tuple<OrderViewInfo, List<OrderDetailViewInfo>>(order, details);

            return View(model);
        }
        /// <summary>
        /// Thêm hàng vào giỏ hàng
        /// </summary>
        /// <param name="id"></param>
        /// <param name="productId"></param>
        /// <param name="quantity"></param>
        /// <param name="price"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> AddCartItem(int productId = 0, int quantity = 0, decimal price = 0)
        {
            //TODO: Kiểm tra dữ liệu (vd: quantity = 0, price âm)
            var product = await CatalogDataService.GetProductAsync(productId);
            if (product == null)
            {
                return Json(new ApiResult(0, "Mặt hàng không tồn tại"));
            }
            if (!product.IsSelling)
                return Json(new ApiResult(0, "Mặt hàng này đã nhưng bán"));

            //Thêm hàng vào giỏ
            var item = new OrderDetailViewInfo()
            {
                ProductID = productId,
                ProductName = product.ProductName,
                Unit = product.Unit,
                Photo = product.Photo ?? "demo.pnj",
                Quantity = quantity,
                SalePrice = price

            };
            ShoppingCartService.AddCartItem(item);
            return Json(new ApiResult(1, "Đã thêm vào giỏ hàng"));
        }
        /// <summary>
        /// xóa sản phẩm trong giỏ hàng
        /// </summary>
        /// <returns></returns>
        public IActionResult DeleteCartItem(int productId = 0)
        {
            //Post: Xóa hàng khỏi giỏ
            if (Request.Method == "POST")
            {
                ShoppingCartService.RemoveCartItem(productId);
                return Json(new ApiResult(1, ""));
            }
            //Get: Hiển thị giao diện để xác nhận
            ViewBag.ProductID = productId;
            return PartialView();
        }

        /// <summary>
        /// Xóa giỏ hàng
        /// </summary>
        /// <returns></returns>
        public IActionResult ClearCart()
        {
            //Post: Xóa giỏ hàng
            if (Request.Method == "POST")
            {
                ShoppingCartService.ClearCart();
                return Json(new ApiResult(1, ""));
            }
            //Get: 
            return PartialView();
        }

        /// <summary>
        /// Cập nhật thông tin của 1 mặt hàng trong giỏ hàng
        /// </summary>
        /// <param name="productId"></param>
        /// <returns></returns>
        public IActionResult EditCartItem(int productId)
        {
            var item = ShoppingCartService.GetCartItem(productId);
            return PartialView(item);
        }

        public IActionResult UpdateCartItem(int productID, int quantity, decimal salePrice)
        {
            //TODO: Ktra dl
            if (salePrice < 0)
                return Json(new ApiResult(1, "Giá phải lớn hơn 0"));
            //Update trong giỏ hàng
            ShoppingCartService.UpdateCartItem(productID, quantity, salePrice);
            return Json(new ApiResult(1, ""));
        }

        [HttpPost]
        public async Task<IActionResult> CreateOrder(int customerID = 0, string province = "", string address = "")
        {
            var cart = ShoppingCartService.GetShoppingCart();
            if (cart.Count == 0)
                return Json(new ApiResult(0, "Giỏ hàng trống"));

            var order = new Order()
            {
                CustomerID = customerID == 0 ? null : customerID,
                DeliveryProvince = province,
                DeliveryAddress = address

            };
            int orderID = SalesDataService.AddOrderAsync(order).Result;
            foreach (var item in cart)
            {

                await SalesDataService.AddDetailAsync(new OrderDetail()
                {
                    OrderID = orderID,
                    ProductID = item.ProductID,
                    Quantity = item.Quantity,
                    SalePrice = item.SalePrice
                });
            }
            ShoppingCartService.ClearCart();
            //Trả về kết quả thành công với code là mã đơn hàng mới
            return Json(new ApiResult(orderID));
        }
        /// <summary>
        /// Duyệt chấp nhận đơn hàng
        /// </summary>
        /// <param name="id">Mã đơn hàng cần duyệt</param>
        /// <returns></returns>
        public async Task<IActionResult> Accept(int id)
        {
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null) return NotFound();

            if (Request.Method == "POST")
            {
                if (order.Status != OrderStatusEnum.New)
                    return Json(new { code = 0, message = "Chỉ đơn hàng mới mới được phép duyệt." });

                bool result = await SalesDataService.AcceptOrderAsync(id, 1); // ID nhân viên tạm thời là 1
                return Json(result ? new { code = 1 } : new { code = 0, message = "Lỗi khi duyệt đơn." });
            }
            return View(order);
        }
        /// <summary>
        /// Chuyển hàng cho người giao hàng
        /// </summary>
        /// <param name="id">Mã đơn hàng cần chuyển</param>
        /// <returns></returns>
        public async Task<IActionResult> Shipping(int id, int shipperID = 0)
        {
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null) return NotFound();

            if (Request.Method == "POST")
            {
                if (order.Status != OrderStatusEnum.Accepted)
                    return Json(new { code = 0, message = "Đơn hàng phải được duyệt trước khi giao." });

                bool result = await SalesDataService.ShipOrderAsync(id, shipperID);
                return Json(result ? new { code = 1 } : new { code = 0, message = "Lỗi khi giao hàng." });
            }
            return View(order);
        }

        /// <summary>
        /// Kết thúc thành công đơn hàng
        /// </summary>
        /// <param name="id">Mã đơn hàng</param>
        /// <returns></returns>
        public async Task<IActionResult> Finish(int id)
        {
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null) return NotFound();

            if (Request.Method == "POST")
            {
                if ((int)order.Status != 3)
                    return Json(new { code = 0, message = "Đơn hàng phải ở trạng thái đang giao mới có thể hoàn tất" });

                bool result = await SalesDataService.CompleteOrderAsync(id);
                return Json(result ? new { code = 1 } : new { code = 0, message = "Lỗi khi hoàn tất đơn hàng" });
            }
            return View(order);
        }
        /// <summary>
        /// Từ chối đơn hàng
        /// </summary>
        /// <param name="id">Mã đơn hàng</param>
        /// <returns></returns>
        public async Task<IActionResult> Reject(int id)
        {
            if (Request.Method == "POST")
            {
                bool result = await SalesDataService.RejectOrderAsync(id, 1);
                return Json(result ? new { code = 1 } : new { code = 0, message = "Lỗi khi từ chối" });
            }
            var data = await SalesDataService.GetOrderAsync(id);
            return View(data);
        }
        /// <summary>
        /// Hủy đơn hàng
        /// </summary>
        /// <param name="id">Mã đơn hàng</param>
        /// <returns></returns>
        public async Task<IActionResult> Cancel(int id)
        {
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null) return NotFound();

            if (Request.Method == "POST")
            {
                // Không cho phép hủy nếu đã hoàn tất
                if (order.Status == OrderStatusEnum.Completed)
                    return Json(new { code = 0, message = "Đơn hàng đã hoàn tất, không thể hủy." });

                bool result = await SalesDataService.CancelOrderAsync(id);
                return Json(result ? new { code = 1 } : new { code = 0, message = "Lỗi khi hủy đơn." });
            }
            return View(order);
        }
        /// <summary>
        /// Xóa đơn hàng
        /// </summary>
        /// <param name="id">Mã đơn hàng cần xóa</param>
        /// <returns></returns>
        public async Task<IActionResult> Delete(int id)
        {
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null) return NotFound();

            if (Request.Method == "POST")
            {
                // Chỉ cho phép xóa nếu là Mới, Đã Hủy hoặc Bị Từ Chối
                if (order.Status == OrderStatusEnum.New ||
                    order.Status == OrderStatusEnum.Cancelled ||
                    order.Status == OrderStatusEnum.Rejected)
                {
                    bool result = await SalesDataService.DeleteOrderAsync(id);
                    return Json(result ? new { code = 1, url = "/Order" } : new { code = 0, message = "Lỗi khi xóa." });
                }
                return Json(new { code = 0, message = "Không được phép xóa đơn hàng đang xử lý." });
            }
            return View(order);
        }
    }
}
