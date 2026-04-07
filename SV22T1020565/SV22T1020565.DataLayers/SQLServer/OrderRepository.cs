using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020565.DataLayers.Interfaces;
using SV22T1020565.Models.Common;
using SV22T1020565.Models.Sales;
using System.Data;

namespace SV22T1020565.DataLayers.SQLServer
{
    public class OrderRepository : IOrderRepository
    {
        private readonly string _connectionString;

        public OrderRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        #region Quản lý Đơn hàng (Orders)

        public async Task<int> AddAsync(Order data)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var sql = @"INSERT INTO Orders(CustomerID, OrderTime, DeliveryProvince, DeliveryAddress, 
                                               EmployeeID, AcceptTime, ShipperID, ShippedTime, FinishedTime, Status)
                            VALUES(@CustomerID, @OrderTime, @DeliveryProvince, @DeliveryAddress, 
                                   @EmployeeID, @AcceptTime, @ShipperID, @ShippedTime, @FinishedTime, @Status);
                            SELECT SCOPE_IDENTITY();";
                return await connection.ExecuteScalarAsync<int>(sql, data);
            }
        }

        public async Task<bool> UpdateAsync(Order data)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var sql = @"UPDATE Orders 
                            SET CustomerID = @CustomerID,
                                OrderTime = @OrderTime,
                                DeliveryProvince = @DeliveryProvince,
                                DeliveryAddress = @DeliveryAddress,
                                EmployeeID = @EmployeeID,
                                AcceptTime = @AcceptTime,
                                ShipperID = @ShipperID,
                                ShippedTime = @ShippedTime,
                                FinishedTime = @FinishedTime,
                                Status = @Status
                            WHERE OrderID = @OrderID";
                return await connection.ExecuteAsync(sql, data) > 0;
            }
        }

        public async Task<bool> DeleteAsync(int orderID)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                // Xóa chi tiết đơn hàng trước khi xóa đơn hàng chính
                var sql = @"DELETE FROM OrderDetails WHERE OrderID = @OrderID;
                            DELETE FROM Orders WHERE OrderID = @OrderID;";
                return await connection.ExecuteAsync(sql, new { OrderID = orderID }) > 0;
            }
        }

        public async Task<OrderViewInfo?> GetAsync(int orderID)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var sql = @"SELECT o.*, 
                           c.CustomerName, c.ContactName as CustomerContact, c.Phone as CustomerPhone, c.Email as CustomerEmail,
                           e.FullName as EmployeeName,
                           s.ShipperName, s.Phone as ShipperPhone
                    FROM Orders as o
                    LEFT JOIN Customers as c ON o.CustomerID = c.CustomerID
                    LEFT JOIN Employees as e ON o.EmployeeID = e.EmployeeID
                    LEFT JOIN Shippers as s ON o.ShipperID = s.ShipperID
                    WHERE o.OrderID = @OrderID";

                // Dapper sẽ tự động map o.Status (int trong DB) vào OrderViewInfo.Status (Enum) 
                // nếu tên cột và kiểu dữ liệu tương thích.
                return await connection.QueryFirstOrDefaultAsync<OrderViewInfo>(sql, new { OrderID = orderID });
            }
        }

        public async Task<PagedResult<OrderViewInfo>> ListAsync(OrderSearchInput input)
        {
            var result = new PagedResult<OrderViewInfo>()
            {
                Page = input.Page,
                PageSize = input.PageSize
            };

            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                string searchValue = string.IsNullOrEmpty(input.SearchValue)
                    ? ""
                    : $"%{input.SearchValue}%";

                DateTime? fromTime = input.DateFrom?.Date;                    // Từ 00:00:00
                DateTime? toTime = null;

                if (input.DateTo.HasValue)
                {
                    toTime = input.DateTo.Value.Date.AddDays(1).AddTicks(-1); // Đến 23:59:59 của ngày DateTo
                }

                var sql = @"
            SELECT COUNT(*)
            FROM Orders AS o
            LEFT JOIN Customers AS c ON o.CustomerID = c.CustomerID
            LEFT JOIN Employees AS e ON o.EmployeeID = e.EmployeeID
            LEFT JOIN Shippers AS s ON o.ShipperID = s.ShipperID
            WHERE (@CustomerID = 0 OR o.CustomerID = @CustomerID)
               AND(@Status = 0 OR o.Status = @Status)
              AND (@FromTime IS NULL OR o.OrderTime >= @FromTime)
              AND (@ToTime IS NULL OR o.OrderTime <= @ToTime)
              AND (@SearchValue = '' OR c.CustomerName LIKE @SearchValue 
                                   OR ISNULL(s.ShipperName, '') LIKE @SearchValue);

            SELECT o.*,
                   c.CustomerName,
                   e.FullName AS EmployeeName,
                   s.ShipperName
            FROM Orders AS o
            LEFT JOIN Customers AS c ON o.CustomerID = c.CustomerID
            LEFT JOIN Employees AS e ON o.EmployeeID = e.EmployeeID
            LEFT JOIN Shippers AS s ON o.ShipperID = s.ShipperID
            WHERE (@CustomerID = 0 OR o.CustomerID = @CustomerID)
               AND(@Status = 0 OR o.Status = @Status)
              AND (@FromTime IS NULL OR o.OrderTime >= @FromTime)
              AND (@ToTime IS NULL OR o.OrderTime <= @ToTime)
              AND (@SearchValue = '' OR c.CustomerName LIKE @SearchValue 
                                   OR ISNULL(s.ShipperName, '') LIKE @SearchValue)
            ORDER BY o.OrderID DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";

                var parameters = new
                {
                    CustomerID = input.CustomerID,
                    Status = (int)input.Status,
                    FromTime = fromTime,
                    ToTime = toTime,
                    SearchValue = searchValue,
                    Offset = (input.Page - 1) * input.PageSize,
                    PageSize = input.PageSize
                };

                using (var multi = await connection.QueryMultipleAsync(sql, parameters))
                {
                    result.RowCount = await multi.ReadFirstAsync<int>();
                    result.DataItems = (await multi.ReadAsync<OrderViewInfo>()).ToList();
                }
            }

            return result;
        }

        #endregion

        #region Quản lý Chi tiết đơn hàng (OrderDetails)

        public async Task<List<OrderDetailViewInfo>> ListDetailsAsync(int orderID)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var sql = @"SELECT od.*, p.ProductName, p.Photo, p.Unit
                            FROM OrderDetails as od
                            JOIN Products as p ON od.ProductID = p.ProductID
                            WHERE od.OrderID = @OrderID";
                return (await connection.QueryAsync<OrderDetailViewInfo>(sql, new { OrderID = orderID })).ToList();
            }
        }

        public async Task<OrderDetailViewInfo?> GetDetailAsync(int orderID, int productID)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var sql = @"SELECT od.*, p.ProductName, p.Photo, p.Unit
                            FROM OrderDetails as od
                            JOIN Products as p ON od.ProductID = p.ProductID
                            WHERE od.OrderID = @OrderID AND od.ProductID = @ProductID";
                return await connection.QueryFirstOrDefaultAsync<OrderDetailViewInfo>(sql, new { OrderID = orderID, ProductID = productID });
            }
        }

        public async Task<bool> AddDetailAsync(OrderDetail data)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var sql = @"IF EXISTS (SELECT 1 FROM OrderDetails WHERE OrderID = @OrderID AND ProductID = @ProductID)
                                UPDATE OrderDetails 
                                SET Quantity = Quantity + @Quantity, SalePrice = @SalePrice
                                WHERE OrderID = @OrderID AND ProductID = @ProductID
                            ELSE
                                INSERT INTO OrderDetails(OrderID, ProductID, Quantity, SalePrice)
                                VALUES(@OrderID, @ProductID, @Quantity, @SalePrice)";
                return await connection.ExecuteAsync(sql, data) > 0;
            }
        }

        public async Task<bool> UpdateDetailAsync(OrderDetail data)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var sql = @"UPDATE OrderDetails 
                            SET Quantity = @Quantity, SalePrice = @SalePrice
                            WHERE OrderID = @OrderID AND ProductID = @ProductID";
                return await connection.ExecuteAsync(sql, data) > 0;
            }
        }

        public async Task<bool> DeleteDetailAsync(int orderID, int productID)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var sql = "DELETE FROM OrderDetails WHERE OrderID = @OrderID AND ProductID = @ProductID";
                return await connection.ExecuteAsync(sql, new { OrderID = orderID, ProductID = productID }) > 0;
            }
        }

        #endregion
    }
}