namespace VeloDrive.Models
{
    /// <summary>Позиция заказа: товар и количество.</summary>
    public class OrderItemRow
    {
        public int ProductId { get; set; }

        public string Article { get; set; }

        public string ProductName { get; set; }

        public int Quantity { get; set; }
    }
}
