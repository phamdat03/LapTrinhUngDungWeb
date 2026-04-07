using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020565.BusinessLayers;
using SV22T1020565.Models.Sales;
using SV22T1020565.Models; 
using System.Globalization;

namespace SV22T1020565.Shop.Controllers
{
    [Authorize(Roles = $"{WebUserRoles.Customer}")]
    public class OrderController : Controller
    {
        private const string ORDER_SEARCH_CONDITION = "OrderSearchConditionShop";

        /// <summary>
        /// Trang danh sách đơn hàng của khách hàng (Lịch sử mua hàng)
        /// </summary>
        public IActionResult Index()
        {
            // 1. Lấy điều kiện từ Session
            var condition = ApplicationContext.GetSessionData<OrderSearchInput>(ORDER_SEARCH_CONDITION);

            // 2. Nếu chưa có (lần đầu vào trang) thì khởi tạo mới
            if (condition == null)
            {
                condition = new OrderSearchInput()
                {
                    Page = 1,
                    PageSize = 10,
                    SearchValue = "",
                    // Ép kiểu 0 về OrderStatusEnum để đại diện cho "Tất cả"
                    Status = (OrderStatusEnum)0,
                    DateFrom = null,
                    DateTo = null
                };
            }

            // 3. Trả về View cùng với Model (Rất quan trọng để tránh lỗi Null trong JavaScript)
            return View(condition);
        }

        /// <summary>
        /// Tìm kiếm đơn hàng (AJAX)
        /// </summary>
        public async Task<IActionResult> Search(OrderSearchInput condition, string dateRange)
        {
            // Lấy ID của khách hàng đang đăng nhập
            int customerId = Convert.ToInt32(User.GetUserData()?.UserId);
            condition.CustomerID = customerId;

            if (!string.IsNullOrEmpty(dateRange))
            {
                var dates = dateRange.Split(" - ");
                if (dates.Length == 2)
                {
                    // Sửa lỗi: M hoa là Tháng, m thường là Phút. Thêm .Trim() để sạch dữ liệu.
                    if (DateTime.TryParseExact(dates[0].Trim(), "d/M/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime from))
                        condition.DateFrom = from;
                    if (DateTime.TryParseExact(dates[1].Trim(), "d/M/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime to))
                        condition.DateTo = to;
                }
            }

            var result = await SalesDataService.ListOrdersAsync(condition);
            ApplicationContext.SetSessionData(ORDER_SEARCH_CONDITION, condition);

            return PartialView(result);
        }

        /// <summary>
        /// Chi tiết đơn hàng
        /// </summary>
        public async Task<IActionResult> Detail(int id)
        {
            int customerId = Convert.ToInt32(User.GetUserData()?.UserId);
            var order = await SalesDataService.GetOrderAsync(id);

            if (order == null || order.CustomerID != customerId)
                return RedirectToAction("Index");

            var details = await SalesDataService.ListDetailsAsync(id);
            ViewBag.Details = details;

            return View(order);
        }

        /// <summary>
        /// Hiển thị giỏ hàng hiện tại
        /// </summary>
        [AllowAnonymous]
        public IActionResult ShowCart()
        {
            var cart = ShoppingCartService.GetShoppingCart();
            return View(cart);
        }

        /// <summary>
        /// Hiển thị trang xác nhận đơn hàng và nhập thông tin giao hàng
        /// </summary>
        public IActionResult Checkout()
        {
            // 1. Lấy giỏ hàng hiện tại
            var cart = ShoppingCartService.GetShoppingCart();

            // 2. Nếu giỏ hàng trống thì không cho vào trang checkout, quay lại trang giỏ hàng
            if (cart == null || cart.Count == 0)
            {
                return RedirectToAction("ShowCart");
            }

            // 3. Trả về View Checkout.cshtml (Cái file đầu tiên bạn gửi ở trên)
            // Truyền Model là danh sách các mặt hàng trong giỏ
            return View(cart);
        }


        /// <summary>
        /// Xử lý đặt hàng
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> CreateOrder(string deliveryProvince, string deliveryAddress)
        {
            var userData = User.GetUserData();
            int customerId = Convert.ToInt32(userData?.UserId);
            var cart = ShoppingCartService.GetShoppingCart();

            if (cart == null || cart.Count == 0)
                return Json(new ApiResult(0, "Giỏ hàng đang trống"));

            if (string.IsNullOrWhiteSpace(deliveryProvince) || string.IsNullOrWhiteSpace(deliveryAddress))
                return Json(new ApiResult(0, "Vui lòng nhập đầy đủ thông tin giao hàng"));

            var order = new Order()
            {
                CustomerID = customerId,
                DeliveryProvince = deliveryProvince,
                DeliveryAddress = deliveryAddress,
                OrderTime = DateTime.Now,
                Status = OrderStatusEnum.New,
                EmployeeID = null
            };

            int orderID = await SalesDataService.AddOrderAsync(order);

            if (orderID > 0)
            {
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
                return Json(new ApiResult(1, "Đặt hàng thành công! Mã đơn hàng của bạn là: " + orderID));
            }

            return Json(new ApiResult(0, "Đặt hàng thất bại, vui lòng thử lại sau."));
        }

        /// <summary>
        /// Thêm vào giỏ hàng (Dùng ApiResult)
        /// </summary>
        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> AddCartItem(int productId = 0, int quantity = 1)
        {
            if (quantity <= 0)
                return Json(new { code = 0, message = "Số lượng không hợp lệ" });

            var product = await CatalogDataService.GetProductAsync(productId);
            if (product == null || !product.IsSelling)
                return Json(new { code = 0, message = "Sản phẩm không tồn tại hoặc đã ngừng bán" });

            var item = new OrderDetailViewInfo()
            {
                ProductID = productId,
                ProductName = product.ProductName,
                Unit = product.Unit,
                Photo = product.Photo ?? "nophoto.png",
                Quantity = quantity,
                SalePrice = product.Price
            };

            ShoppingCartService.AddCartItem(item);

            // LẤY TỔNG SỐ LƯỢNG MỚI NHẤT
            var cart = ShoppingCartService.GetShoppingCart();
            int totalCount = cart.Sum(x => x.Quantity);

            // Trả về object chứa thêm cartCount
            return Json(new
            {
                code = 1,
                message = "Đã thêm vào giỏ hàng",
                cartCount = totalCount
            });
        }

        /// <summary>
        /// Cập nhật số lượng mặt hàng (Dùng ApiResult)
        /// </summary>
        [HttpPost]
        [AllowAnonymous]
        public IActionResult UpdateCartItem(int productID, int quantity)
        {
            if (quantity <= 0)
                return Json(new ApiResult(0, "Số lượng phải lớn hơn 0"));

            var cart = ShoppingCartService.GetShoppingCart();
            var item = cart.FirstOrDefault(x => x.ProductID == productID);

            if (item == null)
                return Json(new ApiResult(0, "Sản phẩm không tồn tại trong giỏ"));

            // Cập nhật vào Session
            ShoppingCartService.UpdateCartItem(productID, quantity, item.SalePrice);

            // Lấy lại giỏ hàng mới để trả về thông số cập nhật UI
            var updatedCart = ShoppingCartService.GetShoppingCart();
            return Json(new
            {
                code = 1,
                message = "Cập nhật thành công",
                itemTotal = (quantity * item.SalePrice).ToString("N0"),
                cartTotal = updatedCart.Sum(x => x.Quantity * x.SalePrice).ToString("N0"),
                cartCount = updatedCart.Sum(x => x.Quantity)
            });
        }

        /// <summary>
        /// Xóa một mặt hàng khỏi giỏ
        /// </summary>
        [HttpPost]
        [AllowAnonymous]
        public IActionResult DeleteCartItem(int productID)
        {
            ShoppingCartService.RemoveCartItem(productID);
            return Json(new ApiResult(1, "Đã xóa sản phẩm"));
        }

        /// <summary>
        /// Xóa sạch giỏ hàng
        /// </summary>
        // Action để hiển thị Modal xác nhận (copy logic từ Admin)
        [AllowAnonymous]
        public IActionResult ClearCart()
        {
            // Nếu là GET: Trả về cái sườn Modal
            if (Request.Method == "GET")
                return PartialView();

            // Nếu là POST: Thực hiện xóa
            ShoppingCartService.ClearCart();
            return Json(new ApiResult(1, "Thành công"));
        }

        
        /// <summary>
        /// Khách hàng tự hủy đơn hàng
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Cancel(int id)
        {
            int customerId = Convert.ToInt32(User.GetUserData()?.UserId);
            var order = await SalesDataService.GetOrderAsync(id);

            if (order == null || order.CustomerID != customerId)
                return Json(new ApiResult(0, "Đơn hàng không hợp lệ"));

            if (order.Status == OrderStatusEnum.New)
            {
                bool result = await SalesDataService.CancelOrderAsync(id);
                if (result)
                    return Json(new ApiResult(1, "Đã hủy đơn hàng thành công"));
            }

            return Json(new ApiResult(0, "Đơn hàng đã được xác nhận, không thể tự hủy"));
        }
    }
}