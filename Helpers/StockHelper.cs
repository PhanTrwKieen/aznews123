
using aznew.Models;
using aznews.Models;

namespace aznews.Helpers
{
    public static class StockHelper
    {
        // Trả hàng của một đơn về kho
        public static void Restore(DataContext ctx, long orderId)
        {
            var lines = ctx.OrderDetails
                .Where(d => d.OrderID == orderId)
                .ToList();

            foreach (var l in lines)
            {
                var product = ctx.Products.Find(l.ProductID);

                if (product != null)
                {
                    product.Stock += l.Quantity;
                }
            }
        }
    }
}
