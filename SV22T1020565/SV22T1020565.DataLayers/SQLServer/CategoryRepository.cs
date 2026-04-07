using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020565.DataLayers.Interfaces;
using SV22T1020565.Models.Common;
using SV22T1020565.Models.Catalog;

namespace SV22T1020565.DataLayers.SQLServer
{
    /// <summary>
    /// Lớp thực hiện các thao tác truy xuất dữ liệu đối với bảng Categories
    /// trong cơ sở dữ liệu SQL Server
    /// </summary>
    public class CategoryRepository : IGenericRepository<Category>
    {
        /// <summary>
        /// Chuỗi kết nối đến cơ sở dữ liệu
        /// </summary>
        private readonly string _connectionString;

        /// <summary>
        /// Constructor của lớp CategoryRepository
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối đến SQL Server</param>
        public CategoryRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Thêm mới một loại hàng vào cơ sở dữ liệu
        /// </summary>
        /// <param name="data">Thông tin loại hàng</param>
        /// <returns>Mã CategoryID của loại hàng vừa được thêm</returns>
        public async Task<int> AddAsync(Category data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"INSERT INTO Categories(CategoryName, Description)
                           VALUES(@CategoryName, @Description);
                           SELECT SCOPE_IDENTITY();";

            int id = await connection.ExecuteScalarAsync<int>(sql, data);
            return id;
        }

        /// <summary>
        /// Xóa loại hàng theo mã CategoryID
        /// </summary>
        /// <param name="id">Mã loại hàng</param>
        /// <returns>True nếu xóa thành công, ngược lại False</returns>
        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"DELETE FROM Categories
                           WHERE CategoryID = @CategoryID";

            int rows = await connection.ExecuteAsync(sql, new { CategoryID = id });

            return rows > 0;
        }

        /// <summary>
        /// Lấy thông tin loại hàng theo mã CategoryID
        /// </summary>
        /// <param name="id">Mã loại hàng</param>
        /// <returns>Đối tượng Category nếu tồn tại, ngược lại null</returns>
        public async Task<Category?> GetAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT *
                           FROM Categories
                           WHERE CategoryID = @CategoryID";

            return await connection.QueryFirstOrDefaultAsync<Category>(sql, new { CategoryID = id });
        }

        /// <summary>
        /// Kiểm tra loại hàng có đang được sử dụng trong bảng Products hay không
        /// </summary>
        /// <param name="id">Mã loại hàng</param>
        /// <returns>True nếu có dữ liệu liên quan, False nếu không</returns>
        public async Task<bool> IsUsedAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT COUNT(*)
                           FROM Products
                           WHERE CategoryID = @CategoryID";

            int count = await connection.ExecuteScalarAsync<int>(sql, new { CategoryID = id });

            return count > 0;
        }

        /// <summary>
        /// Truy vấn danh sách loại hàng theo điều kiện tìm kiếm và phân trang
        /// </summary>
        /// <param name="input">Thông tin tìm kiếm và phân trang</param>
        /// <returns>Kết quả dạng PagedResult chứa danh sách loại hàng</returns>
        public async Task<PagedResult<Category>> ListAsync(PaginationSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);

            var result = new PagedResult<Category>()
            {
                Page = input.Page,
                PageSize = input.PageSize
            };

            string searchValue = $"%{input.SearchValue}%";

            string countSql = @"SELECT COUNT(*)
                                FROM Categories
                                WHERE (@SearchValue = ''
                                OR CategoryName LIKE @SearchValue)";

            result.RowCount = await connection.ExecuteScalarAsync<int>(countSql,
                new { SearchValue = searchValue });

            if (result.RowCount > 0)
            {
                string querySql = @"SELECT *
                                    FROM Categories
                                    WHERE (@SearchValue = ''
                                    OR CategoryName LIKE @SearchValue)
                                    ORDER BY CategoryName
                                    OFFSET @Offset ROWS
                                    FETCH NEXT @PageSize ROWS ONLY";

                result.DataItems = (await connection.QueryAsync<Category>(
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
        /// Cập nhật thông tin loại hàng
        /// </summary>
        /// <param name="data">Thông tin loại hàng cần cập nhật</param>
        /// <returns>True nếu cập nhật thành công, ngược lại False</returns>
        public async Task<bool> UpdateAsync(Category data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"UPDATE Categories
                           SET CategoryName = @CategoryName,
                               Description = @Description
                           WHERE CategoryID = @CategoryID";

            int rows = await connection.ExecuteAsync(sql, data);

            return rows > 0;
        }
    }
}