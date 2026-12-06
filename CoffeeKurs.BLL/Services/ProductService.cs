using CoffeeKurs.BLL.Models;
using CoffeeKurs.DAL;
using Microsoft.EntityFrameworkCore;

namespace CoffeeKurs.BLL.Services
{
    public class ProductService
    {
        public List<ProductDto> GetAllAvailableProducts(bool isGuest)
        {
            using var context = new AppDbContext();

            var topProductIds = context.OrderProducts
                .Where(op => op.ProductId != null && op.Order != null && op.Order.StatusId != (int)OrderStatusEnum.Cancelled)
                .GroupBy(op => op.ProductId!.Value)
                .OrderByDescending(g => g.Sum(x => x.Quantity))
                .Take(3)
                .Select(g => g.Key)
                .ToHashSet();

            return context.Products
                .Where(p => p.IsAvailable == true)
                .OrderBy(p => p.ProductId)
                .Select(p => new ProductDto
                {
                    ProductId = p.ProductId,
                    Name = p.Name,
                    Price = p.Price,
                    Description = p.Description,
                    CanBuy = !isGuest,
                    IsPopular = topProductIds.Contains(p.ProductId),
                    ImagePath = $"pack://application:,,,/CoffeeKurs.PL;component/Images/{p.ProductId}.jpg"
                })
                .ToList();
        }
        public List<ProductIngredient> GetIngredientsForProduct(int productId)
        {
            using var context = new AppDbContext();

            return context.ProductIngredients
                .Include(pi => pi.Ingredient)
                .Where(pi => pi.ProductId == productId && pi.Ingredient!.IsAvailable == true)
                .OrderBy(pi => pi.Ingredient!.Name) 
                .ToList();
        }
       
        public List<ProductDto> GetAllProductsForAdmin()
        {
            using var context = new AppDbContext();

            return context.Products
                .OrderBy(p => p.ProductId)
                .Select(p => new ProductDto
                {
                    ProductId = p.ProductId,
                    Name = p.Name,
                    Price = p.Price,
                    Description = p.Description,
                    CanBuy = p.IsAvailable,          
                                                     
                })
                .ToList();
        }

        public void AddProduct(string name, string description, decimal price, bool isAvailable = true)
        {
            using var context = new AppDbContext();
            var product = new Product
            {
                Name = name,
                Description = description,
                Price = price,
                IsAvailable = isAvailable,
                CategoryId = 1                    
            };
            context.Products.Add(product);
            context.SaveChanges();
        }

        public void UpdateProduct(int productId, string name, string description, decimal price, bool isAvailable)
        {
            using var context = new AppDbContext();
            var product = context.Products.Find(productId);
            if (product == null) return;
            if (product == null) return;

            product.Name = name;
            product.Description = description;
            product.Price = price;
            product.IsAvailable = isAvailable;
            context.SaveChanges();
        }

        public void DeleteProduct(int productId)
        {
            using var context = new AppDbContext();
            var product = context.Products.Find(productId);
            if (product == null) return;

            context.Products.Remove(product);
            context.SaveChanges();
        }

        public void ToggleProductAvailability(int productId)
        {
            using var context = new AppDbContext();
            var product = context.Products.Find(productId);
            if (product == null) return;

            product.IsAvailable = !product.IsAvailable;
            context.SaveChanges();
        }
    }
}