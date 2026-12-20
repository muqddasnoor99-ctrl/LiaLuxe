namespace LiaLuxe.Models
{
    public class CheckoutRequest
    {
        public string CustomerName { get; set; } = "";
        public string Email { get; set; } = "";
        public string Phone { get; set; } = "";
        public string Address { get; set; } = "";
        public string PaymentMethod { get; set; } = "Cash on Delivery";

        public List<CheckoutCartItem> Items { get; set; } = new();
    }

    public class CheckoutCartItem
    {
        public int Id { get; set; }
        public int Quantity { get; set; }
    }
}