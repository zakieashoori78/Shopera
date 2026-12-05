namespace Shopera.Application.DTOs.Checkout
{
    public class CheckoutResultDto
    {
        public int OrderId { get; set; }
        public int InvoiceId { get; set; }
        public decimal TotalPrice { get; set; }
    }
}