using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020565.DataLayers.Interfaces;
using SV22T1020565.Models.Common;
using SV22T1020565.Models.HR;
using SV22T1020565.Models.Security;
using System.Data;

namespace SV22T1020565.DataLayers.SQLServer
{
    /// <summary>
    /// Cài đặt các phép xử lý dữ liệu cho nhân viên (Employee) trên SQL Server
    /// </summary>
    public class EmployeeRepository : IEmployeeRepository, IUserAccountRepository
    {
        private readonly string _connectionString;

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối đến CSDL</param>
        public EmployeeRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Thêm một nhân viên mới. Trả về ID của nhân viên vừa tạo.
        /// </summary>
        public async Task<int> AddAsync(Employee data)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var sql = @"INSERT INTO Employees(FullName, BirthDate, Address, Phone, Email, Photo, IsWorking)
                            VALUES(@FullName, @BirthDate, @Address, @Phone, @Email, @Photo, @IsWorking);
                            SELECT SCOPE_IDENTITY();";
                var id = await connection.ExecuteScalarAsync<int>(sql, data);
                return id;
            }
        }

        /// <summary>
        /// Xóa nhân viên dựa trên mã ID
        /// </summary>
        public async Task<bool> DeleteAsync(int id)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var sql = @"DELETE FROM Employees WHERE EmployeeID = @EmployeeID";
                var rowsAffected = await connection.ExecuteAsync(sql, new { EmployeeID = id });
                return rowsAffected > 0;
            }
        }

        /// <summary>
        /// Lấy thông tin chi tiết của một nhân viên
        /// </summary>
        public async Task<Employee?> GetAsync(int id)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var sql = @"SELECT * FROM Employees WHERE EmployeeID = @EmployeeID";
                return await connection.QueryFirstOrDefaultAsync<Employee>(sql, new { EmployeeID = id });
            }
        }

        /// <summary>
        /// Kiểm tra xem nhân viên có dữ liệu liên quan (ví dụ: đã từng lập đơn hàng) hay không
        /// </summary>
        public async Task<bool> IsUsedAsync(int id)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var sql = @"IF EXISTS (SELECT 1 FROM Orders WHERE EmployeeID = @EmployeeID)
                                SELECT 1
                            ELSE
                                SELECT 0";
                var result = await connection.ExecuteScalarAsync<int>(sql, new { EmployeeID = id });
                return result == 1;
            }
        }

        /// <summary>
        /// Tìm kiếm và phân trang danh sách nhân viên
        /// </summary>
        public async Task<PagedResult<Employee>> ListAsync(PaginationSearchInput input)
        {
            var result = new PagedResult<Employee>()
            {
                Page = input.Page,
                PageSize = input.PageSize
            };

            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                string searchValue = string.IsNullOrEmpty(input.SearchValue) ? "" : $"%{input.SearchValue}%";

                var sql = @"
                    SELECT COUNT(*) FROM Employees 
                    WHERE (@SearchValue = '') 
                       OR (FullName LIKE @SearchValue) 
                       OR (Phone LIKE @SearchValue)
                       OR (Email LIKE @SearchValue);

                    SELECT * FROM Employees 
                    WHERE (@SearchValue = '') 
                       OR (FullName LIKE @SearchValue) 
                       OR (Phone LIKE @SearchValue)
                       OR (Email LIKE @SearchValue)
                    ORDER BY FullName
                    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";

                using (var multi = await connection.QueryMultipleAsync(sql, new
                {
                    SearchValue = searchValue,
                    Offset = input.Offset,
                    PageSize = input.PageSize
                }))
                {
                    result.RowCount = await multi.ReadFirstAsync<int>();
                    result.DataItems = (await multi.ReadAsync<Employee>()).ToList();
                }
            }
            return result;
        }

        /// <summary>
        /// Cập nhật thông tin nhân viên
        /// </summary>
        public async Task<bool> UpdateAsync(Employee data)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var sql = @"UPDATE Employees 
                            SET FullName = @FullName, 
                                BirthDate = @BirthDate, 
                                Address = @Address, 
                                Phone = @Phone, 
                                Email = @Email,
                                Photo = @Photo,
                                IsWorking = @IsWorking
                            WHERE EmployeeID = @EmployeeID";
                var rowsAffected = await connection.ExecuteAsync(sql, data);
                return rowsAffected > 0;
            }
        }

        /// <summary>
        /// Kiểm tra email nhân viên có trùng với người khác không
        /// </summary>
        public async Task<bool> ValidateEmailAsync(string email, int id = 0)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var sql = @"IF EXISTS (SELECT 1 FROM Employees WHERE Email = @Email AND EmployeeID <> @EmployeeID)
                                SELECT 0
                            ELSE
                                SELECT 1";
                var result = await connection.ExecuteScalarAsync<int>(sql, new { Email = email, EmployeeID = id });
                return result == 1;
            }
        }

        public async Task<UserAccount?> AuthorizeAsync(string userName, string password)
        {
            using var connection = new SqlConnection(_connectionString);
            // Lưu ý: Tùy vào cấu trúc bảng Employees của bạn mà chọn các cột tương ứng
            string sql = @"SELECT EmployeeID AS UserId, Email AS UserName, FullName AS DisplayName, Photo, RoleNames
                   FROM Employees
                   WHERE Email = @Email AND Password = @Password AND IsWorking = 1";

            return await connection.QueryFirstOrDefaultAsync<UserAccount>(sql, new { Email = userName, Password = password });
        }

        public async Task<bool> ChangePasswordAsync(string userName, string password)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"UPDATE Employees SET Password = @Password WHERE Email = @Email";
            int rows = await connection.ExecuteAsync(sql, new { Email = userName, Password = password });
            return rows > 0;
        }

        /// <summary>
        /// Kiểm tra xem Email của nhân viên đã tồn tại trong hệ thống chưa
        /// </summary>
        public async Task<bool> CheckEmailExistsAsync(string email)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var sql = @"SELECT COUNT(*) FROM Employees WHERE Email = @Email";
                int count = await connection.ExecuteScalarAsync<int>(sql, new { Email = email });
                return count > 0;
            }
        }

        /// <summary>
        /// Đăng ký tài khoản nhân viên mới
        /// </summary>
        public async Task<bool> RegisterAsync(UserAccount user, string password)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                // Ánh xạ các trường từ UserAccount sang bảng Employees
                var sql = @"INSERT INTO Employees (FullName, Email, Password, Photo, IsWorking, RoleNames)
                            VALUES (@DisplayName, @Email, @Password, @Photo, 1, @RoleNames)";

                var parameters = new
                {
                    user.DisplayName,
                    user.Email,
                    Password = password,
                    Photo = user.Photo ?? "user.png",
                    RoleNames = user.RoleNames ?? "employee"
                };

                int rowsAffected = await connection.ExecuteAsync(sql, parameters);
                return rowsAffected > 0;
            }
        }
    }
}