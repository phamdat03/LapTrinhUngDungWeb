using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020565.DataLayers.Interfaces;
using SV22T1020565.Models.Common;
using SV22T1020565.Models.Partner;

namespace SV22T1020565.DataLayers.SQLServer
{
    /// <summary>
    /// Lớp thực hiện các thao tác truy xuất dữ liệu đối với bảng Suppliers
    /// trong cơ sở dữ liệu SQL Server
    /// </summary>
    public class SupplierRepository : IGenericRepository<Supplier>
    {
        /// <summary>
        /// Chuỗi kết nối đến cơ sở dữ liệu
        /// </summary>
        private readonly string _connectionString;

        /// <summary>
        /// Constructor của lớp SupplierRepository
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối đến SQL Server</param>
        public SupplierRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Thêm một nhà cung cấp mới vào cơ sở dữ liệu
        /// </summary>
        /// <param name="data">Thông tin nhà cung cấp cần thêm</param>
        /// <returns>Mã SupplierID của nhà cung cấp vừa được thêm</returns>
        public async Task<int> AddAsync(Supplier data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"INSERT INTO Suppliers
                          (SupplierName, ContactName, Province, Address, Phone, Email)
                           VALUES
                          (@SupplierName, @ContactName, @Province, @Address, @Phone, @Email);
                           SELECT SCOPE_IDENTITY();";

            int id = await connection.ExecuteScalarAsync<int>(sql, data);
            return id;
        }

        /// <summary>
        /// Xóa nhà cung cấp theo mã SupplierID
        /// </summary>
        /// <param name="id">Mã nhà cung cấp cần xóa</param>
        /// <returns>True nếu xóa thành công, ngược lại False</returns>
        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"DELETE FROM Suppliers WHERE SupplierID = @SupplierID";

            int rows = await connection.ExecuteAsync(sql, new { SupplierID = id });

            return rows > 0;
        }

        /// <summary>
        /// Lấy thông tin nhà cung cấp theo SupplierID
        /// </summary>
        /// <param name="id">Mã nhà cung cấp</param>
        /// <returns>Đối tượng Supplier nếu tồn tại, ngược lại trả về null</returns>
        public async Task<Supplier?> GetAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT *
                           FROM Suppliers
                           WHERE SupplierID = @SupplierID";

            return await connection.QueryFirstOrDefaultAsync<Supplier>(sql, new { SupplierID = id });
        }

        /// <summary>
        /// Kiểm tra nhà cung cấp có đang được sử dụng trong bảng Products hay không
        /// </summary>
        /// <param name="id">Mã nhà cung cấp</param>
        /// <returns>True nếu có dữ liệu liên quan, False nếu không</returns>
        public async Task<bool> IsUsedAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT COUNT(*)
                           FROM Products
                           WHERE SupplierID = @SupplierID";

            int count = await connection.ExecuteScalarAsync<int>(sql, new { SupplierID = id });

            return count > 0;
        }

        /// <summary>
        /// Truy vấn danh sách nhà cung cấp theo điều kiện tìm kiếm và phân trang
        /// </summary>
        /// <param name="input">Thông tin tìm kiếm và phân trang</param>
        /// <returns>Kết quả dạng PagedResult chứa danh sách nhà cung cấp</returns>
        public async Task<PagedResult<Supplier>> ListAsync(PaginationSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);

            var result = new PagedResult<Supplier>()
            {
                Page = input.Page,
                PageSize = input.PageSize
            };

            string searchValue = $"%{input.SearchValue}%";

            string countSql = @"SELECT COUNT(*)
                                FROM Suppliers
                                WHERE (@SearchValue = '' 
                                OR SupplierName LIKE @SearchValue
                                OR ContactName LIKE @SearchValue)";

            result.RowCount = await connection.ExecuteScalarAsync<int>(countSql,
                new { SearchValue = searchValue });

            if (result.RowCount > 0)
            {
                string querySql = @"SELECT *
                                    FROM Suppliers
                                    WHERE (@SearchValue = ''
                                    OR SupplierName LIKE @SearchValue
                                    OR ContactName LIKE @SearchValue)
                                    ORDER BY SupplierName
                                    OFFSET @Offset ROWS
                                    FETCH NEXT @PageSize ROWS ONLY";

                result.DataItems = (await connection.QueryAsync<Supplier>(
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
        /// Cập nhật thông tin nhà cung cấp
        /// </summary>
        /// <param name="data">Thông tin nhà cung cấp cần cập nhật</param>
        /// <returns>True nếu cập nhật thành công, ngược lại False</returns>
        public async Task<bool> UpdateAsync(Supplier data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"UPDATE Suppliers
                           SET SupplierName = @SupplierName,
                               ContactName = @ContactName,
                               Province = @Province,
                               Address = @Address,
                               Phone = @Phone,
                               Email = @Email
                           WHERE SupplierID = @SupplierID";

            int rows = await connection.ExecuteAsync(sql, data);

            return rows > 0;
        }
    }
}