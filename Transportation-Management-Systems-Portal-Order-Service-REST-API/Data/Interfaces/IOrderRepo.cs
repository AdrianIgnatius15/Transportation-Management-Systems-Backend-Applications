using Transportation_Management_Systems_Portal_Order_Service_REST_API.DTOs.Pagination;
using Transportation_Management_Systems_Portal_Order_Service_REST_API.Models;
using Transportation_Management_Systems_Portal_Order_Service_REST_API.Models.Enums;

namespace Transportation_Management_Systems_Portal_Order_Service_REST_API.Data.Interfaces
{
    public interface IOrderRepo
    {
        Task<bool> SaveChangesAsync();

        Task<IEnumerable<Order>> GetAllOrders();

        Task<PaginatedResult<Order>> GetAllOrdersWithPagination(PaginationParameters parameters);

        Task<PaginatedResult<Order>> GetAllOrdersByClientIdWithPagination(Guid clientId, PaginationOrderSearchParameters parameters);

        Task<PaginatedResult<Order>> GetAllOrdersByClientEmailWithPagination(string email, PaginationOrderSearchParameters paginationParameters);

        Task<Order?> GetOrderById(Guid id);

        Task UpdateOrderStatusById(Guid id, OrderStatus orderStatus);

        Task CreateOrder(Order order);

        void UpdateOrder(Order order);

        void DeleteOrder(Order order);
    }
}