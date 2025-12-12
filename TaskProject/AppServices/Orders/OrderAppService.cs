using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using TaskProject.AppServices.Cache;
using TaskProject.Dtos.Orders;
using TaskProject.Models.Orders;
using TaskProject.Repositories.Orders;

namespace TaskProject.AppServices.Orders
{
    public class OrderAppService : IOrderAppService
    {
        private readonly IOrderRepository _orderRepository;
        private readonly ICacheService _cacheService;
        private readonly ILogger<OrderAppService> _logger;
        private const int CacheTTLMinutes = 5;
        private const string OrderCachePrefix = "order:";

        public OrderAppService
        (
            IOrderRepository orderRepository,
            ICacheService cacheService,
            ILogger<OrderAppService> logger
        )
        {
            _orderRepository = orderRepository;
            _cacheService = cacheService;
            _logger = logger;
        }

        public async Task<OrderDto> CreateOrderAsync(CreateOrderDto input)
        {
            if (input == null)
            {
                _logger.LogWarning("CreateOrderAsync called with null input");
                throw new ArgumentNullException(nameof(input), "Order input cannot be null");
            }
            ValidateCreateOrderInput(input);
            try
            {
                var order = new Order
                {
                    OrderId = Guid.NewGuid(),
                    CustomerName = input.CustomerName.Trim(),
                    Product = input.Product.Trim(),
                    Amount = input.Amount,
                    CreatedAt = DateTime.UtcNow
                };

                var createdOrder = await _orderRepository.CreateAsync(order);
                _logger.LogInformation("Order created successfully with ID: {OrderId}", createdOrder.OrderId);

                var orderDto = MapToDto(createdOrder);
                await _cacheService.SetAsync(GetCacheKey(createdOrder.OrderId), orderDto, CacheTTLMinutes);
                _logger.LogDebug("Order {OrderId} cached with TTL {TTL} minutes", createdOrder.OrderId, CacheTTLMinutes);

                return orderDto;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating order for customer: {CustomerName}", input?.CustomerName);
                throw new ApplicationException("Failed to create order. Please try again later.", ex);
            }
        }

        public async Task<OrderDto> GetOrderByIdAsync(Guid id)
        {
            if (id == Guid.Empty)
            {
                _logger.LogWarning("GetOrderByIdAsync called with empty GUID");
                throw new ArgumentException("Order ID cannot be empty", nameof(id));
            }

            try
            {
                var cacheKey = GetCacheKey(id);
                var cachedOrder = await _cacheService.GetAsync<OrderDto>(cacheKey);
                if (cachedOrder != null)
                {
                    _logger.LogInformation("Order {OrderId} retrieved from cache", id);
                    return cachedOrder;
                }
                var order = await _orderRepository.GetByIdAsync(id);
                if (order == null)
                {
                    _logger.LogWarning("Order {OrderId} not found in database", id);
                    return null;
                }
                var orderDto = MapToDto(order);
                await _cacheService.SetAsync(cacheKey, orderDto, CacheTTLMinutes);
                _logger.LogInformation("Order {OrderId} retrieved from database and cached", id);

                return orderDto;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving order with ID: {OrderId}", id);
                throw new ApplicationException($"Failed to retrieve order {id}. Please try again later.", ex);
            }
        }

        public async Task<IEnumerable<OrderDto>> GetAllOrdersAsync()
        {
            try
            {
                var orders = await _orderRepository.GetAllAsync();
                if (orders == null || !orders.Any())
                {
                    _logger.LogInformation("No orders found in the database");
                    return Enumerable.Empty<OrderDto>();
                }
                var orderDtos = orders.Select(MapToDto).ToList();
                _logger.LogInformation("Retrieved {Count} orders from database", orderDtos.Count);
                return orderDtos;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving all orders");
                throw new ApplicationException("Failed to retrieve orders. Please try again later.", ex);
            }
        }

        public async Task<bool> DeleteOrderAsync(Guid id)
        {
            if (id == Guid.Empty)
            {
                _logger.LogWarning("DeleteOrderAsync called with empty GUID");
                throw new ArgumentException("Order ID cannot be empty", nameof(id));
            }

            try
            {
                var exists = await _orderRepository.ExistsAsync(id);
                if (!exists)
                {
                    _logger.LogWarning("Order {OrderId} not found for deletion", id);
                    return false;
                }
                var deleted = await _orderRepository.DeleteAsync(id);
                if (deleted)
                {
                    var cacheKey = GetCacheKey(id);
                    await _cacheService.RemoveAsync(cacheKey);
                    _logger.LogInformation("Order {OrderId} deleted from database and cache", id);
                }
                return deleted;
              
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting order with ID: {OrderId}", id);
                throw new ApplicationException($"Failed to delete order {id}. Please try again later.", ex);
            }
        }

        #region Helper Methods

        private static string GetCacheKey(Guid orderId)
            => $"{OrderCachePrefix}{orderId}";

        private static OrderDto MapToDto(Order order)
        {
            if (order == null) return null;

            return new OrderDto
            {
                OrderId = order.OrderId,
                CustomerName = order.CustomerName,
                Product = order.Product,
                Amount = order.Amount,
                CreatedAt = order.CreatedAt
            };
        }

        private void ValidateCreateOrderInput(CreateOrderDto input)
        {
            var errors = new List<string>();

            if (string.IsNullOrWhiteSpace(input.CustomerName))
                errors.Add("Customer name is required");
            else if (input.CustomerName.Length > 255)
                errors.Add("Customer name cannot exceed 255 characters");

            if (string.IsNullOrWhiteSpace(input.Product))
                errors.Add("Product name is required");
            else if (input.Product.Length > 255)
                errors.Add("Product name cannot exceed 255 characters");

            if (input.Amount <= 0)
                errors.Add("Amount must be greater than zero");
            if (errors.Any())
            {
                var errorMessage = string.Join("; ", errors);
                _logger.LogWarning("Validation failed for CreateOrderDto: {Errors}", errorMessage);
                throw new ArgumentException(errorMessage);
            }
        }
            
        #endregion
    }
}