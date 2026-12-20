using Microsoft.EntityFrameworkCore;
using Transportation_Management_Systems_Portal_Order_Service_REST_API.Data.Interfaces;
using Transportation_Management_Systems_Portal_Order_Service_REST_API.DTOs.Pagination;
using Transportation_Management_Systems_Portal_Order_Service_REST_API.Models;
using Transportation_Management_Systems_Portal_Order_Service_REST_API.Models.Enums;

namespace Transportation_Management_Systems_Portal_Order_Service_REST_API.Data.Repositories
{
    public class OrderRepo : IOrderRepo
    {
        private readonly TMSDbContext _dbContext;
        private readonly ILogger<OrderRepo> _logger;

        public OrderRepo(TMSDbContext dbContext, ILogger<OrderRepo> logger)
        {
            _dbContext = dbContext;
            _logger = logger;
        }

        public async Task CreateOrder(Order order)
        {
            await _dbContext.Orders.AddAsync(order);
        }

        public void DeleteOrder(Order order)
        {
            _dbContext.Orders.Remove(order);
        }

        public async Task<IEnumerable<Order>> GetAllOrders()
            => await _dbContext.Orders.ToListAsync();

        public async Task<PaginatedResult<Order>> GetAllOrdersWithPagination(PaginationParameters parameters)
        {
            var orders = await _dbContext.Orders
                    .Include(order => order.OriginAddress)
                    .Include(order => order.DestinationAddress)
                .Skip((parameters.PageNumber - 1) * parameters.PageSize)
                .Take(parameters.PageSize)
                .ToListAsync();

            return new PaginatedResult<Order>(orders, orders.Count, parameters.PageNumber, parameters.PageSize);
        }

        public async Task<PaginatedResult<Order>> GetAllOrdersByClientIdWithPagination(Guid clientId, PaginationOrderSearchParameters parameters)
        {
            var orders = await _dbContext.Orders
                    .Include(order => order.Client)
                    .Include(order => order.DestinationAddress)
                    .Include(order => order.OriginAddress)
                .Where(order => order.ClientId == clientId)
                .Skip((parameters.PageNumber - 1) * parameters.PageSize)
                .Take(parameters.PageSize)
                .Distinct()
                .OrderBy(order => order.OrderNumber)
                .ToListAsync();

            return new PaginatedResult<Order>(orders, orders.Count, parameters.PageNumber, parameters.PageSize);
        }

        public async Task<Order?> GetOrderById(Guid id)
            => await _dbContext.Orders
                .Include(order => order.Client)
                .Include(order => order.OriginAddress)
                .Include(order => order.DestinationAddress)
                .Include(order => order.Shipments)
                    .ThenInclude(shipment => shipment.Pieces)
            .FirstOrDefaultAsync(order => order.Id == id);

        public async Task<bool> SaveChangesAsync()
            => await _dbContext.SaveChangesAsync() > 0;

        public void UpdateOrder(Order order)
        {
            _dbContext.Orders.Update(order);
        }

        public async Task<PaginatedResult<Order>> GetAllOrdersByClientEmailWithPagination(string email, PaginationOrderSearchParameters paginationParameters)
        {
            var orders = await _dbContext.Orders
                .Where(orders => orders.Client.ContactEmail.ToLower() == email)
                .Distinct()
                .OrderBy(order => order.ClientId)
                .Skip((paginationParameters.PageNumber - 1) * paginationParameters.PageSize)
                .Take(paginationParameters.PageSize)
                .ToListAsync();

            return new PaginatedResult<Order>(orders, orders.Count, paginationParameters.PageNumber, paginationParameters.PageSize);
        }

        public async Task UpdateOrderStatusById(Guid id, OrderStatus orderStatus)
        {
            var order = await _dbContext.Orders
                .FirstOrDefaultAsync(order => order.Id.Equals(id));

            if (order is not null)
            {
                order.Status = orderStatus;
                await _dbContext.SaveChangesAsync();
            }
            else
            {
                _logger.LogInformation("The searched order shipment does not exists");
            }
        }
    }
}