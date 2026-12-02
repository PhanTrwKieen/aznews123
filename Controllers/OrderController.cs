
using aznew.Models;
using aznews.Helpers;
using aznews.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace aznews.Controllers
{
    public class OrderController : Controller
    {
        private readonly DataContext _context;

        public OrderController(DataContext context)
        {
            _context = context;
        }

        // GET: Hiển thị form tra cứu đơn hàng
        // Có thể điền sẵn mã đơn bằng đường dẫn ?id=15
        [HttpGet("/order-lookup.html")]
        public IActionResult Lookup(long? id)
        {
            return View(new OrderLookupViewModel
            {
                OrderID = id
            });
        }

        // POST: Xử lý tra cứu đơn hàng
        [HttpPost("/order-lookup.html")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Lookup(
            OrderLookupViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            // Chuẩn hóa số điện thoại
            string phone = PhoneHelper.Normalize(model.Phone);

            // Tìm đơn hàng theo mã đơn và số điện thoại
            var order = await _context.Orders
                .AsNoTracking()
                .Include(o => o.Details)
                .ThenInclude(d => d.Product)
                .FirstOrDefaultAsync(o =>
                    o.OrderID == model.OrderID &&
                    o.Phone == phone
                );

            // Không tìm thấy đơn hàng phù hợp
            if (order == null)
            {
                ModelState.AddModelError(
                    "",
                    "Không tìm thấy đơn hàng phù hợp. Vui lòng kiểm tra lại mã đơn và số điện thoại."
                );

                return View(model);
            }

            // Hiển thị chi tiết đơn hàng
            return View("Detail", order);
        }
    }
}
