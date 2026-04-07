using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020565.BusinessLayers;
using SV22T1020565.Models.Security;
using SV22T1020565.Admin;

namespace SV22T1020565.Admin.Controllers
{
    [Authorize]
    public class AccountController : Controller
    {
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login() => View();

        /// <summary>
        /// Xử lý đăng nhập
        /// </summary>
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string username, string password)
        {
            ViewBag.Username = username;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("Error", "Vui lòng nhập Email và Mật khẩu");
                return View();
            }

           
            var userAccount = await UserAccountService.AuthorizeAsync(
                                    UserTypes.Employee,
                                    username,
                                    CryptHelper.HashMD5(password)
                                );

            if (userAccount != null)
            {
                var userData = new WebUserData()
                {
                    UserId = userAccount.UserId,
                    UserName = userAccount.UserName,
                    DisplayName = userAccount.DisplayName,
                    Email = userAccount.Email,
                    Photo = userAccount.Photo,
                    Roles = userAccount.RoleNames?.Split(',').Select(r => r.Trim()).ToList() ?? new List<string>()
                };

                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    userData.CreatePrincipal(),
                    new AuthenticationProperties { IsPersistent = true }
                );

                return RedirectToAction("Index", "Home");
            }

            ModelState.AddModelError("Error", "Tên đăng nhập hoặc mật khẩu không chính xác");
            return View();
        }

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Register() => View();

        /// <summary>
        /// Xử lý đăng ký tài khoản
        /// </summary>
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(string fullName, string email, string password, string confirmPassword)
        {
            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("Error", "Vui lòng nhập đầy đủ thông tin");
                return View();
            }

            if (password != confirmPassword)
            {
                ModelState.AddModelError("Error", "Xác nhận mật khẩu không khớp");
                return View();
            }

           
            if (await UserAccountService.CheckEmailExistsAsync(email, UserTypes.Customer))
            {
                ModelState.AddModelError("Error", "Email này đã được sử dụng bởi một tài khoản khác");
                return View();
            }

            var newUser = new UserAccount()
            {
                DisplayName = fullName,
                Email = email,
                UserName = email,
                Photo = "user.png",
                RoleNames = "customer"
            };

           
            bool result = await UserAccountService.RegisterAsync(newUser, CryptHelper.HashMD5(password), UserTypes.Employee);

            if (result)
            {
                TempData["Message"] = "Đăng ký thành công. Hãy đăng nhập!";
                return RedirectToAction("Login");
            }

            ModelState.AddModelError("Error", "Có lỗi xảy ra. Vui lòng thử lại.");
            return View();
        }

        [HttpGet]
        public IActionResult ChangePassword() => View();

        /// <summary>
        /// Xử lý đổi mật khẩu
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            if (string.IsNullOrWhiteSpace(oldPassword) || string.IsNullOrWhiteSpace(newPassword))
            {
                ModelState.AddModelError("Error", "Vui lòng nhập đầy đủ thông tin");
                return View();
            }

            if (newPassword != confirmPassword)
            {
                ModelState.AddModelError("Error", "Xác nhận mật khẩu mới không khớp");
                return View();
            }

            var userData = User.GetUserData();
            if (userData == null) return RedirectToAction("Login");

           
            var userAccount = await UserAccountService.AuthorizeAsync(
                                    UserTypes.Employee,
                                    userData.UserName!,
                                    CryptHelper.HashMD5(oldPassword)
                                );

            if (userAccount == null)
            {
                ModelState.AddModelError("Error", "Mật khẩu cũ không chính xác");
                return View();
            }

           
            bool result = await UserAccountService.ChangePasswordAsync(
                                    userData.UserName!,
                                    CryptHelper.HashMD5(newPassword),
                                    UserTypes.Employee
                                );

            if (result)
            {
                TempData["SuccessMessage"] = "Đổi mật khẩu thành công!";
                return View();
            }
            else
            {
                ModelState.AddModelError("Error", "Cập nhật thất bại.");
            }
            return View();
        }

        [AllowAnonymous]
        public IActionResult AccessDenied() => View();
    }
}