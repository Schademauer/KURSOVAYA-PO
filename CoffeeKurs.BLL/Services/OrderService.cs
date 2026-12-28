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
                    Status = (OrderStatusEnum)(o.StatusId ?? 1)
                })
                .ToList();
        }
        public void CancelOrder(int orderId, int userId)
        {
            using var context = new AppDbContext();
            using var transaction = context.Database.BeginTransaction();

            var order = context.Orders.FirstOrDefault(o => o.OrderId == orderId && o.ClientId == userId);
            if (order == null)
                throw new InvalidOperationException("Заказ не найден.");

            if (order.StatusId != (int)OrderStatusEnum.Created)
                throw new InvalidOperationException("Отменить можно только заказ в статусе «Оформлен».");

            order.StatusId = (int)OrderStatusEnum.Cancelled;

            var user = context.Users.FirstOrDefault(u => u.UserId == userId);
            if (user != null)
            {
                user.BonusPoints = Math.Max(0, user.BonusPoints + order.BonusPointsUsed - order.BonusPointsEarned);
            }

            context.SaveChanges();
            transaction.Commit();
        }
        public List<AdminOrderDto> GetAllOrdersForAdmin()
        {
            using var context = new AppDbContext();

            var orders = context.Orders
                .Include(o => o.Client)
                .Include(o => o.OrderProducts)
                    .ThenInclude(op => op.Product)
                .Include(o => o.OrderProducts)
                    .ThenInclude(op => op.OrderItemIngredients)
                        .ThenInclude(oii => oii.Ingredient)
                .ToList();

            var result = orders.Select(o =>
            {
                var itemsText = o.OrderProducts.Select(op =>
                {
                    var prodName = op.Product?.Name ?? "Товар";
                    var baseStr = $"{prodName} ×{op.Quantity}";

                    var ings = op.OrderItemIngredients
                        .Where(i => i.Quantity > 0)
                        .Select(i => $"{i.Ingredient?.Name} ×{i.Quantity}")
                        .ToList();

                    return ings.Count > 0
                        ? $"{baseStr} ({string.Join(", ", ings)})"
                        : baseStr;
                });

                return new AdminOrderDto
                {
                    OrderId = o.OrderId,
                    ClientName = o.Client != null
                        ? $"{o.Client.FirstName} {o.Client.LastName}".Trim()
                        : "Гость",
                    CreatedDate = o.CreatedDate,
                    CreatedTime = o.CreatedTime,
                    FinalAmount = o.FinalAmount,
                    Comment = o.Comment ?? "",
                    Status = (OrderStatusEnum)(o.StatusId ?? 1),
                    Composition = string.Join("; ", itemsText)
                };
            })

            .OrderByDescending(x => x.IsActive)
            .ThenBy(x => x.IsActive ? x.CreatedDate : DateOnly.MaxValue)
            .ThenBy(x => x.IsActive ? x.CreatedTime : TimeOnly.MaxValue)
            .ThenByDescending(x => x.CreatedDate)
            .ThenByDescending(x => x.CreatedTime)
            .ToList();


            var firstUrgent = result.FirstOrDefault(x => x.IsActive);
            if (firstUrgent != null)
                firstUrgent.IsUrgent = true;

            return result;
        }

        public OrderStatusEnum AdvanceOrderStatus(int orderId)
        {
            using var context = new AppDbContext();
            var order = context.Orders.Find(orderId);
            if (order == null)
                throw new Exception("Заказ не найден.");

            var currentStatus = (OrderStatusEnum)(order.StatusId ?? 1);


            var nextStatus = currentStatus switch
            {
                OrderStatusEnum.Created => OrderStatusEnum.Preparing,
                OrderStatusEnum.Preparing => OrderStatusEnum.Ready,
                OrderStatusEnum.Ready => OrderStatusEnum.Completed,
                _ => currentStatus
            };

            if (nextStatus != currentStatus)
            {
                order.StatusId = (int)nextStatus;
                context.SaveChanges();
            }

            return nextStatus;
        }

       

       
        public void UpdateOrderStatus(int orderId, int newStatusId)
        {
            using var context = new AppDbContext();
            var order = context.Orders.Find(orderId);
            if (order == null) return;

            order.StatusId = newStatusId;
            context.SaveChanges();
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

                if (currentUser != null)
                {
                    dbUser = context.Users.Find(currentUser.UserId);

                    if (dbUser != null && bonusPointsToUse > 0)
                    {
                        if (dbUser.BonusPoints < bonusPointsToUse)
                            throw new InvalidOperationException("Недостаточно бонусных баллов для списания.");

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

                if (dbUser != null)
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