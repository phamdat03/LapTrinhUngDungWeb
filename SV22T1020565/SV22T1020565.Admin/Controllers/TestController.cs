using Microsoft.AspNetCore.Mvc;
using SV22T1020565.DataLayers.SQLServer;
using SV22T1020565.Models.Common;
using System.Threading.Tasks;

namespace SV22T1020565.Admin.Controllers
{
    public class TestController : Controller
    {
        public async Task<IActionResult> Index(int page = 1, int pageSize = 10, string searchValue = "")
        {
            var input = new PaginationSearchInput()
            {
                Page = page,
                PageSize = pageSize,
                SearchValue = searchValue
            };

            string connectionString = "";
            var repo = new CustomerRepository(connectionString);
            var data = await repo.ListAsync(input);
            return View();
        }
    }
}
