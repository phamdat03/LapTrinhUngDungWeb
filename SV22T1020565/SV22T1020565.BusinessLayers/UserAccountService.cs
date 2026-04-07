using SV22T1020565.DataLayers;
using SV22T1020565.DataLayers.Interfaces;
using SV22T1020565.DataLayers.SQLServer;
using SV22T1020565.Models.Security;

namespace SV22T1020565.BusinessLayers
{
    public static class UserAccountService
    {
        // Thay đổi kiểu từ UserAccountDAL sang IUserAccountRepository
        private static readonly IUserAccountRepository EmployeeAccountDB;
        private static readonly IUserAccountRepository CustomerAccountDB;

        static UserAccountService()
        {
            // Khởi tạo bằng lớp Repository mới
            EmployeeAccountDB = new EmployeeRepository(Configuration.ConnectionString);
            CustomerAccountDB = new CustomerRepository(Configuration.ConnectionString);
        }

        public static async Task<UserAccount?> AuthorizeAsync(UserTypes userType, string username, string password)
        {
            if (userType == UserTypes.Employee)
            {
                return await EmployeeAccountDB.AuthorizeAsync(username, password);
            }
            else
            {
                return await CustomerAccountDB.AuthorizeAsync(username, password);
            }
        }

        // Kiểm tra Email tồn tại
        public static async Task<bool> CheckEmailExistsAsync(string email, UserTypes userType)
        {
            if (userType == UserTypes.Employee)
            {
                return await EmployeeAccountDB.CheckEmailExistsAsync(email);
            }
            else
            {
                return await CustomerAccountDB.CheckEmailExistsAsync(email);
            }
        }


        public static async Task<bool> RegisterAsync(UserAccount user, string password, UserTypes userType)
        {
            if (userType == UserTypes.Employee)
            {
                return await EmployeeAccountDB.RegisterAsync(user, password);
            }
            else
            {
                return await CustomerAccountDB.RegisterAsync(user, password);
            }
        }

        // Đổi mật khẩu
        public static async Task<bool> ChangePasswordAsync(string username, string newPassword, UserTypes userType = UserTypes.Employee)
        {
            if (userType == UserTypes.Employee)
                return await EmployeeAccountDB.ChangePasswordAsync(username, newPassword);
            return await CustomerAccountDB.ChangePasswordAsync(username, newPassword);
        }

    }

    public enum UserTypes
    {
        Employee,
        Customer
    }
}