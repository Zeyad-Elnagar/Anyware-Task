namespace TaskProject.Dtos.Orders
{
    public class CreateOrderDto
    {
        public string CustomerName { get; set; }
        public string Product { get; set; }
        public decimal Amount { get; set; }
    }
}
