using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020565.DataLayers.Interfaces;
using SV22T1020565.Models.Common;
using SV22T1020565.Models.Partner;
using SV22T1020565.Models.Security;

namespace SV22T1020565.DataLayers.SQLServer
{
    /// <summary>
    /// Lớp thực hiện các thao tác truy xuất dữ liệu đối với bảng Customers
    /// trong cơ sở dữ liệu SQL Server
    /// </summary>
    public class CustomerRepository : ICustomerRepository, IUserAccountRepository
    {
        /// <summary>
        /// Chuỗi kết nối đến cơ sở dữ liệu
        /// </summary>
        private readonly string _connectionString;

        /// <summary>
        /// Constructor của lớp CustomerRepository
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối đến SQL Server</param>
        public CustomerRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Thêm mới khách hàng vào cơ sở dữ liệu
        /// </summary>
        /// <param name="data">Thông tin khách hàng</param>
        /// <returns>Mã CustomerID của khách hàng vừa được thêm</returns>
        public async Task<int> AddAsync(Customer data)
        {
            using var connection = new SqlConnection(_connectionString);

            // Bổ sung Password vào câu lệnh SQL
            string sql = @"INSERT INTO Customers
                   (CustomerName, ContactName, Province, Address, Phone, Email, Password, IsLocked)
                   VALUES
                   (@CustomerName, @ContactName, @Province, @Address, @Phone, @Email, @Password, @IsLocked);
                   SELECT SCOPE_IDENTITY();";

            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        /// <summary>
        /// Xóa khách hàng theo mã CustomerID
        /// </summary>
        /// <param name="id">Mã khách hàng</param>
        /// <returns>True nếu xóa thành công</returns>
        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"DELETE FROM Customers
                           WHERE CustomerID = @CustomerID";

            int rows = await connection.ExecuteAsync(sql, new { CustomerID = id });

            return rows > 0;
        }

        /// <summary>
        /// Lấy thông tin khách hàng theo CustomerID
        /// </summary>
        /// <param name="id">Mã khách hàng</param>
        /// <returns>Đối tượng Customer nếu tồn tại, ngược lại null</returns>
        public async Task<Customer?> GetAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);

            // BỔ SUNG: Thêm Password vào danh sách SELECT
            string sql = @"SELECT CustomerID, CustomerName, ContactName, Province,
                          Address, Phone, Email, Password, IsLocked
                   FROM Customers
                   WHERE CustomerID = @CustomerID";

            return await connection.QueryFirstOrDefaultAsync<Customer>(sql, new { CustomerID = id });
        }

        /// <summary>
        /// Kiểm tra khách hàng có đang được sử dụng trong bảng Orders hay không
        /// </summary>
        /// <param name="id">Mã khách hàng</param>
        /// <returns>True nếu có dữ liệu liên quan</returns>
        public async Task<bool> IsUsedAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT COUNT(*)
                           FROM Orders
                           WHERE CustomerID = @CustomerID";

            int count = await connection.ExecuteScalarAsync<int>(sql, new { CustomerID = id });

            return count > 0;
        }

        /// <summary>
        /// Truy vấn danh sách khách hàng theo điều kiện tìm kiếm và phân trang
        /// </summary>
        /// <param name="input">Thông tin tìm kiếm và phân trang</param>
        /// <returns>Kết quả dạng PagedResult chứa danh sách khách hàng</returns>
        public async Task<PagedResult<Customer>> ListAsync(PaginationSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);

            var result = new PagedResult<Customer>()
            {
                Page = input.Page,
                PageSize = input.PageSize
            };

            string searchValue = $"%{input.SearchValue}%";

            string countSql = @"SELECT COUNT(*)
                                FROM Customers
                                WHERE (@SearchValue = ''
                                OR CustomerName LIKE @SearchValue
                                OR ContactName LIKE @SearchValue
                                OR Phone LIKE @SearchValue
                                OR Email LIKE @SearchValue)";

            result.RowCount = await connection.ExecuteScalarAsync<int>(countSql,
                new { SearchValue = searchValue });

            if (result.RowCount > 0)
            {
                string querySql = @"SELECT CustomerID, CustomerName, ContactName,
                                           Province, Address, Phone, Email, IsLocked
                                    FROM Customers
                                    WHERE (@SearchValue = ''
                                    OR CustomerName LIKE @SearchValue
                                    OR ContactName LIKE @SearchValue
                                    OR Phone LIKE @SearchValue
                                    OR Email LIKE @SearchValue)
                                    ORDER BY CustomerName
                                    OFFSET @Offset ROWS
                                    FETCH NEXT @PageSize ROWS ONLY";

                result.DataItems = (await connection.QueryAsync<Customer>(
                    querySql,
                    new
                    {
                        SearchValue = searchValue,
                        Offset = input.Offset,
                        PageSize = input.PageSize
                    })).ToList();
            }

            return result;
        }

        /// <summary>
        /// Cập nhật thông tin khách hàng
        /// </summary>
        /// <param name="data">Thông tin khách hàng cần cập nhật</param>
        /// <returns>True nếu cập nhật thành công</returns>
        public async Task<bool> UpdateAsync(Customer data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"UPDATE Customers
                   SET CustomerName = @CustomerName,
                       ContactName = @ContactName,
                       Province = @Province,
                       Address = @Address,
                       Phone = @Phone,
                       Email = @Email,
                       Password = @Password, -- Bổ sung cập nhật mật khẩu
                       IsLocked = @IsLocked
                   WHERE CustomerID = @CustomerID";

            int rows = await connection.ExecuteAsync(sql, data);

            return rows > 0;
        }

        public async Task<bool> UpdateProfileAsync(Customer data)
        {
            using var connection = new SqlConnection(_connectionString);
            // Bỏ cột Password ra khỏi câu lệnh SQL này
            string sql = @"UPDATE Customers
                   SET CustomerName = @CustomerName,
                       ContactName = @ContactName,
                       Province = @Province,
                       Address = @Address,
                       Phone = @Phone,
                       Email = @Email
                   WHERE CustomerID = @CustomerID";

            int rows = await connection.ExecuteAsync(sql, data);
            return rows > 0;
        }

        /// <summary>
        /// Kiểm tra tính hợp lệ của email khách hàng
        /// </summary>
        /// <param name="email">Email cần kiểm tra</param>
        /// <param name="id">
        /// Nếu id = 0: kiểm tra email của khách hàng mới
        /// Nếu id <> 0: kiểm tra email của khách hàng khi cập nhật
        /// </param>
        /// <returns>True nếu email hợp lệ (không trùng)</returns>
        public async Task<bool> ValidateEmailAsync(string email, int id = 0)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql;

            if (id == 0)
            {
                sql = @"SELECT COUNT(*)
                        FROM Customers
                        WHERE Email = @Email";
                int count = await connection.ExecuteScalarAsync<int>(sql, new { Email = email });
                return count == 0;
            }
            else
            {
                sql = @"SELECT COUNT(*)
                        FROM Customers
                        WHERE Email = @Email AND CustomerID <> @CustomerID";
                int count = await connection.ExecuteScalarAsync<int>(sql, new { Email = email, CustomerID = id });
                return count == 0;
            }
        }
        /// <summary>
        /// Xác thực người dùng (Khách hàng)
        /// </summary>
        public async Task<UserAccount?> AuthorizeAsync(string userName, string password)
        {
            using var connection = new SqlConnection(_connectionString);
            // Lưu ý: Password nên được so sánh khớp với CSDL, IsLocked phải bằng 0 (false)
            string sql = @"SELECT CAST(CustomerID AS NVARCHAR) AS UserId, 
                          Email AS UserName, 
                          CustomerName AS DisplayName, 
                          '' AS Photo, 
                          '' AS RoleNames
                   FROM Customers
                   WHERE Email = @Email AND Password = @Password AND IsLocked = 0";

            return await connection.QueryFirstOrDefaultAsync<UserAccount>(sql, new { Email = userName, Password = password });
        }

        /// <summary>
        /// Đổi mật khẩu cho Khách hàng
        /// </summary>
        public async Task<bool> ChangePasswordAsync(string userName, string password)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"UPDATE Customers 
                   SET Password = @Password 
                   WHERE Email = @Email";

            int rows = await connection.ExecuteAsync(sql, new { Email = userName, Password = password });
            return rows > 0;
        }

        /// <summary>
        /// Kiểm tra Email khách hàng đã tồn tại chưa
        /// </summary>
        public async Task<bool> CheckEmailExistsAsync(string email)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"SELECT COUNT(*) FROM Customers WHERE Email = @Email";
            int count = await connection.ExecuteScalarAsync<int>(sql, new { Email = email });
            return count > 0;
        }

        /// <summary>
        /// Đăng ký tài khoản khách hàng mới
        /// </summary>
        public async Task<bool> RegisterAsync(UserAccount user, string password)
        {
            using var connection = new SqlConnection(_connectionString);
            // Lưu ý: Tùy vào bảng Customers của bạn có các cột nào, 
            // ở đây tôi map DisplayName vào CustomerName và ContactName
            string sql = @"INSERT INTO Customers (CustomerName, ContactName, Email, Password, IsLocked)
                           VALUES (@DisplayName, @DisplayName, @Email, @Password, 0)";

            var parameters = new
            {
                user.DisplayName,
                user.Email,
                Password = password
            };

            int rows = await connection.ExecuteAsync(sql, parameters);
            return rows > 0;
        }
    }
}