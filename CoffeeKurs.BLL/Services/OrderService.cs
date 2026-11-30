using CoffeeKurs.DAL;
using CoffeeKurs.BLL.Models;
using Microsoft.EntityFrameworkCore;

namespace CoffeeKurs.BLL.Services
{
    public class OrderService
    {
        public List<OrderHistoryDto> GetOrdersByUser(int userId)
        {
            using var context = new AppDbContext();

            return context.Orders
                .Where(o => o.ClientId == userId)
                .OrderByDescending(o => o.CreatedDate)
                .ThenByDescending(o => o.CreatedTime)
                .Select(o => new OrderHistoryDto
                {
                    OrderId = o.OrderId,
                    CreatedDate = o.CreatedDate,
                    CreatedTime = o.CreatedTime,
                    FinalAmount = o.FinalAmount,
                    Comment = o.Comment ?? "",
                    StatusName = o.StatusId == 1 ? "Оформлен" : "В обработке" // можно расширить позже
                })
                .ToList();
        }
        public SalesReportDto GetSalesReport()
        {
            using var context = new AppDbContext();

            var orders = context.Orders.ToList();
            var orderProducts = context.OrderProducts
                .Include(op => op.Product)
                .ToList();

            var report = new SalesReportDto
            {
                OrdersCount = orders.Count,
                TotalRevenue = orders.Sum(o => o.FinalAmount)
            };

            report.Products = orderProducts
                .GroupBy(op => op.Product?.Name ?? "Неизвестный продукт")
                .Select(g => new ProductSalesDto
                {
                    ProductName = g.Key,
                    QuantitySold = g.Sum(x => x.Quantity),
                    TotalSum = g.Sum(x => x.Price * x.Quantity)
                })
                .OrderByDescending(x => x.TotalSum)
                .ToList();

            return report;
        }
        public int CreateOrder(List<CartItem> cart, string comment, UserDto? currentUser, int bonusPointsToUse)
        {
            if (cart == null || cart.Count == 0)
                throw new Exception("Корзина пуста.");

            using var context = new AppDbContext();
            using var transaction = context.Database.BeginTransaction();

            try
            {
                decimal totalAmount = cart.Sum(c => c.TotalPrice);
                totalAmount = Math.Round(totalAmount, 2);
                int actualBonusUsed = 0;
                User? dbUser = null;

                if (currentUser != null && bonusPointsToUse > 0)
                {
                    dbUser = context.Users.Find(currentUser.UserId);
                    if (dbUser != null && dbUser.BonusPoints >= bonusPointsToUse)
                    {
                        actualBonusUsed = bonusPointsToUse;
                        dbUser.BonusPoints -= actualBonusUsed;
                    }
                }

                decimal finalAmount = totalAmount - actualBonusUsed;
                if (finalAmount < 0) finalAmount = 0;
                finalAmount = Math.Round(finalAmount, 2);

                var order = new Order
                {
                    ClientId = currentUser?.UserId,
                    StatusId = 1,
                    TotalAmount = totalAmount,
                    Comment = comment,
                    CreatedDate = DateOnly.FromDateTime(DateTime.Now),
                    CreatedTime = TimeOnly.FromDateTime(DateTime.Now),
                    FinalAmount = finalAmount,
                    BonusPointsUsed = actualBonusUsed,
                    BonusPointsEarned = 0
                };

                context.Orders.Add(order);
                context.SaveChanges();

                foreach (var item in cart)
                {
                    var orderProduct = new OrderProduct
                    {
                        OrderId = order.OrderId,
                        ProductId = item.Product.ProductId,
                        Quantity = item.Quantity,
                        Price = Math.Round(item.UnitPrice, 2)
                    };

                    context.OrderProducts.Add(orderProduct);
                    context.SaveChanges();

                    foreach (var ing in item.Ingredients)
                    {
                        var orderItemIngredient = new OrderItemIngredient
                        {
                            OrderItemId = orderProduct.OrderItemId,
                            IngredientId = ing.Ingredient.IngredientId,
                            Quantity = ing.Count,
                            PriceAtPurchase = ing.Ingredient.Price
                        };
                        context.OrderItemIngredients.Add(orderItemIngredient);
                    }
                }

                if (currentUser != null && dbUser != null)
                {
                    int earned = (int)(finalAmount * 0.10m);
                    dbUser.BonusPoints += earned;
                    order.BonusPointsEarned = earned;
                    context.SaveChanges();
                }

                transaction.Commit();
                return order.OrderId;
            }
            catch (Exception)
            {
                transaction.Rollback();
                throw;
            }
        }
    }
}