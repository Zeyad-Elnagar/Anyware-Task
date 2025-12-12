using TaskProject.Dtos.Orders;

namespace TaskProject.AppServices.Orders
{
    public interface IOrderAppService
    {
        Task<OrderDto> CreateOrderAsync(CreateOrderDto input);
        Task<OrderDto> GetOrderByIdAsync(Guid id);
        Task<IEnumerable<OrderDto>> GetAllOrdersAsync();
        Task<bool> DeleteOrderAsync(Guid id);
    }
}
