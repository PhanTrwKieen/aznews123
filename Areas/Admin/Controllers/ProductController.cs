using aznews.Models;
using aznews.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PagedList.Core;

namespace aznews.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class ProductController : Controller
    {
        private readonly DataContext _context;

        private static readonly string[] AllowedExt =
        {
            ".jpg", ".jpeg", ".png", ".gif", ".webp"
        };

        private const long MaxFileSize = 2 * 1024 * 1024;

        public ProductController(DataContext context)
        {
            _context = context;
        }

        // ===== Danh sách + phân trang =====
        [Route("Admin/Product/Index")]
        [Route("Admin/Product")]
        [Route("Admin/product-index{page:int}.html", Name = "ProductIndex")]
        public IActionResult Index(int page = 1)
        {
            if (!Functions.IsLogin())
                return RedirectToAction("Index", "Login");

            var query = _context.Products
                .AsNoTracking()
                .OrderByDescending(p => p.ProductID);

            return View(
                new PagedList<tblProduct>(query, Math.Max(1, page), 10)
            );
        }

        // ===== Thêm mới =====
        public IActionResult Create()
        {
            if (!Functions.IsLogin())
                return RedirectToAction("Index", "Login");

            return View(new tblProduct());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("ProductName,Description,Price,Stock,IsActive")]
            tblProduct product,
            IFormFile? imageFile)
        {
            if (!Functions.IsLogin())
                return RedirectToAction("Index", "Login");

            if (!ModelState.IsValid)
                return View(product);

            if (imageFile is { Length: > 0 })
            {
                var url = await SaveImage(imageFile);

                if (url == null)
                {
                    ModelState.AddModelError(
                        "",
                        "Ảnh không hợp lệ (jpg, png, gif, webp; tối đa 2 MB)."
                    );

                    return View(product);
                }

                product.Image = url;
            }

            product.CreatedDate = DateTime.Now;

            _context.Products.Add(product);

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // ===== Sửa =====
        public async Task<IActionResult> Edit(long? id)
        {
            if (!Functions.IsLogin())
                return RedirectToAction("Index", "Login");

            if (id == null)
                return NotFound();

            var product = await _context.Products.FindAsync(id);

            if (product == null)
                return NotFound();

            return View(product);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            [Bind("ProductID,ProductName,Description,Price,Stock,IsActive")]
            tblProduct product,
            IFormFile? imageFile)
        {
            if (!Functions.IsLogin())
                return RedirectToAction("Index", "Login");

            var entity = await _context.Products.FindAsync(
                product.ProductID
            );

            if (entity == null)
                return NotFound();

            if (!ModelState.IsValid)
            {
                product.Image = entity.Image;
                return View(product);
            }

            if (imageFile is { Length: > 0 })
            {
                var url = await SaveImage(imageFile);

                if (url == null)
                {
                    ModelState.AddModelError(
                        "",
                        "Ảnh không hợp lệ (jpg, png, gif, webp; tối đa 2 MB)."
                    );

                    product.Image = entity.Image;

                    return View(product);
                }

                entity.Image = url;
            }

            entity.ProductName = product.ProductName;
            entity.Description = product.Description;
            entity.Price = product.Price;
            entity.Stock = product.Stock;
            entity.IsActive = product.IsActive;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // ===== Xóa =====
        public async Task<IActionResult> Delete(long? id)
        {
            if (!Functions.IsLogin())
                return RedirectToAction("Index", "Login");

            if (id == null)
                return NotFound();

            var product = await _context.Products.FindAsync(id);

            if (product == null)
                return NotFound();

            return View(product);
        }

        [HttpPost]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            if (!Functions.IsLogin())
                return RedirectToAction("Index", "Login");

            var product = await _context.Products.FindAsync(id);

            if (product == null)
                return NotFound();

            if (await _context.OrderDetails.AnyAsync(
                d => d.ProductID == id))
            {
                product.IsActive = false;

                TempData["Message"] =
                    "Sản phẩm đã có trong đơn hàng nên được chuyển sang trạng thái ẩn.";
            }
            else
            {
                _context.Products.Remove(product);

                TempData["Message"] = "Đã xóa sản phẩm.";
            }

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // ===== Lưu ảnh vào thư mục uploads/products =====
        private async Task<string?> SaveImage(IFormFile file)
        {
            var ext = Path.GetExtension(file.FileName)
                .ToLowerInvariant();

            if (!AllowedExt.Contains(ext) || file.Length > MaxFileSize)
                return null;

            var folder = Path.Combine(
                Directory.GetCurrentDirectory(),
                "uploads",
                "products"
            );

            Directory.CreateDirectory(folder);

            var fileName = Guid.NewGuid().ToString("N") + ext;

            await using var fs = new FileStream(
                Path.Combine(folder, fileName),
                FileMode.Create
            );

            await file.CopyToAsync(fs);

            return "/files/products/" + fileName;
        }
    }
}