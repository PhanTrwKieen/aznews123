namespace aznews.Models
{
public class CartItem
{
public long ProductID { get; set; }
public string ProductName { get; set; } = string.Empty;
public string? Image { get; set; }
public decimal Price { get; set; }
public int Quantity { get; set; }
public decimal Total => Price * Quantity;
}
}