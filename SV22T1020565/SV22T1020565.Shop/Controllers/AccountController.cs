using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020565.BusinessLayers;
using SV22T1020565.Models.Partner;
using SV22T1020565.Shop;
using System.Security.Claims;

namespace SV22T1020565.Shop.Controllers
{
    [Authorize]
    public class AccountController : Controller
    {
        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login() => View();

        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        [HttpPost]
        public async Task<IActionResult> Login(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("Error", "Vui lòng nhập tên đăng nhập và mật khẩu");
                return View();
            }

            string hashedPassword = CryptHelper.HashMD5(password).ToLower();
            var userAccount = await UserAccountService.AuthorizeAsync(UserTypes.Customer, username, hashedPassword);

            if (userAccount == null)
            {
                ModelState.AddModelError("Error", "Tên đăng nhập hoặc mật khẩu không chính xác");
                return View();
            }

            var userData = new WebUserData()
            {
                UserId = userAccount.UserId,
                UserName = userAccount.UserName,
                DisplayName = userAccount.DisplayName,
                Email = userAccount.Email,
                Photo = userAccount.Photo,
                Roles = userAccount.RoleNames?.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                                             .Select(r => r.Trim().ToLower())
                                             .ToList() ?? new List<string>()
            };

            
            if (!userData.Roles.Contains(WebUserRoles.Customer))
            {
                userData.Roles.Add(WebUserRoles.Customer);
            }

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, userData.CreatePrincipal());

            return RedirectToAction("Index", "Home");
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> Register()
        {
            return await Task.FromResult(View(new Customer { CustomerID = 0 }));
        }

        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        [HttpPost]
        public async Task<IActionResult> Register(Customer data, string confirmPassword)
        {
            // Kiểm tra mật khẩu
            if (string.IsNullOrEmpty(data.Password))
                ModelState.AddModelError("Password", "Mật khẩu không được để trống");

            if (data.Password != confirmPassword)
                ModelState.AddModelError("confirmPassword", "Mật khẩu xác nhận không khớp");

            if (!ModelState.IsValid) return View(data);

            // Kiểm tra trùng Email
            bool isEmailValid = await PartnerDataService.ValidatelCustomerEmailAsync(data.Email, 0);
            if (!isEmailValid)
            {
                ModelState.AddModelError("Email", "Email này đã được đăng ký");
                return View(data);
            }

            // Chuẩn bị dữ liệu khách hàng
            if (string.IsNullOrEmpty(data.ContactName)) data.ContactName = data.CustomerName;
            data.IsLocked = false;
            data.Password = CryptHelper.HashMD5(data.Password).ToLower();

            // Lưu vào DB
            int customerId = await PartnerDataService.AddCustomerAsync(data);
            if (customerId > 0)
            {
                // LƯU Ý: Nếu DB của bạn có bảng phân quyền riêng, bạn nên gọi hàm gán quyền ở đây.
                // Nếu không, đoạn code gán quyền tự động trong hàm Login ở trên sẽ đảm nhận việc này.

                TempData["Message"] = "Đăng ký thành công! Vui lòng đăng nhập.";
                return RedirectToAction("Login");
            }

            ModelState.AddModelError("Error", "Lỗi hệ thống, vui lòng thử lại sau.");
            return View(data);
        }

      
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var userData = User.GetUserData();
            if (userData == null || string.IsNullOrEmpty(userData.UserId))
            {
                return RedirectToAction("Login");
            }

            // Sử dụng TryParse để kiểm tra an toàn
            if (int.TryParse(userData.UserId, out int userId))
            {
                var customer = await PartnerDataService.GetCustomerAsync(userId);
                return View(customer);
            }

            return RedirectToAction("Login");
        }

        [HttpPost]
        public async Task<IActionResult> UpdateProfile(Customer data)
        {
            ModelState.Remove("Password");
            if (!ModelState.IsValid) return View("Profile", data);

            bool result = await PartnerDataService.UpdateCustomerProfileAsync(data);

            if (result)
            {
                TempData["Message"] = "Cập nhật thông tin thành công!";
                return RedirectToAction("Profile");
            }

            ModelState.AddModelError("Error", "Cập nhật thất bại.");
            return View("Profile", data);
        }

        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            // 1. Kiểm tra dữ liệu đầu vào
            if (string.IsNullOrWhiteSpace(oldPassword) || string.IsNullOrWhiteSpace(newPassword))
            {
                ModelState.AddModelError("Error", "Vui lòng nhập đầy đủ thông tin.");
                return View();
            }

            if (newPassword != confirmPassword)
            {
                ModelState.AddModelError("confirmPassword", "Mật khẩu xác nhận không khớp.");
                return View();
            }

            // 2. Lấy UserID từ Identity (WebUserData)
            var userData = User.GetUserData();
            if (userData == null || !int.TryParse(userData.UserId, out int customerId))
            {
                return RedirectToAction("Login");
            }

            // 3. Kiểm tra mật khẩu cũ trong DB
            var currentCustomer = await PartnerDataService.GetCustomerAsync(customerId);
            if (currentCustomer == null) return RedirectToAction("Login");

            string hashedOldPassword = CryptHelper.HashMD5(oldPassword).ToLower();
            if (currentCustomer.Password != hashedOldPassword)
            {
                ModelState.AddModelError("oldPassword", "Mật khẩu cũ không chính xác.");
                return View();
            }

            // 4. Cập nhật mật khẩu mới
            currentCustomer.Password = CryptHelper.HashMD5(newPassword).ToLower();

            // Sử dụng UpdateCustomerAsync vì hàm này có cập nhật cột Password
            bool result = await PartnerDataService.UpdateCustomerAsync(currentCustomer);

            if (result)
            {
                TempData["Message"] = "Đổi mật khẩu thành công!";
                return RedirectToAction("Profile");
            }

            ModelState.AddModelError("Error", "Lỗi hệ thống, vui lòng thử lại sau.");
            return View();
        }

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }
    }
}