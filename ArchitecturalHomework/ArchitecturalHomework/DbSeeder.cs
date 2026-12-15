using ArchitecturalHomework.Models;
using Microsoft.EntityFrameworkCore;

namespace ArchitecturalHomework;

public class DbSeeder
{
    public async Task Seed(StoreDbContext context)
    {
        if(await context.Customers.AnyAsync())
            return;
        
        Random random = new Random();
        
        List<Customer> customers = Enumerable.Range(1,50).Select(i => new Customer
            {
                CustomerId = Guid.NewGuid(),
                FirstName = $"FirstName_{i}",
                LastName = $"LastName_{i}",
                Email = $"Email_{i}@mail.com",
                Balance =  random.Next(1, 1000000000)
            }
        ).ToList();
        
        List<Product> products = Enumerable.Range(1, 20).Select(i => new Product
        {
            ProductId = Guid.NewGuid(),
            Name = $"Product_{i}",
            Price = random.Next(1, 1000),
            Quantity = (uint)random.Next(1, 1000),
            
        }).ToList();
        
        DateTimeOffset startDate = new DateTimeOffset(2020,1,1,0,0,0,TimeSpan.Zero);
        DateTimeOffset endDate = new DateTimeOffset(2026,1,1,0,0,0,TimeSpan.Zero);
        
        long totalSecond = (long)(endDate - startDate).TotalSeconds;

        List<Order> orders = new List<Order>(200);

        for (int i = 0; i < orders.Capacity; i++)
        {
            Customer customer = customers[random.Next(0, customers.Count)];

            Order order = new Order
            {
                CustomerId = customer.CustomerId,
                OrderId = Guid.NewGuid(),
                OrderDate = startDate.AddSeconds(random.NextInt64(totalSecond))
            };
            
            orders.Add(order);
        }
        
        List<OrderItem> orderItems = new List<OrderItem>(400);

        foreach (Order order in orders)
        {
            HashSet<int> usedProductIndexes = new HashSet<int>();

            while (usedProductIndexes.Count < 3)
            {
                usedProductIndexes.Add(random.Next(products.Count));
            }

            foreach (int productIndex in usedProductIndexes)
            {
                Product product = products[productIndex];

                OrderItem orderItem = new OrderItem
                {
                    OrderId = order.OrderId,
                    ProductId = product.ProductId,
                    Quantity = random.Next(1, 10),
                    Price = product.Price
                };

                orderItems.Add(orderItem);
            }
        }

        await context.Customers.AddRangeAsync(customers);
        await context.Products.AddRangeAsync(products);
        await context.Orders.AddRangeAsync(orders);
        await context.OrderItems.AddRangeAsync(orderItems);

        await context.SaveChangesAsync();

    }
}