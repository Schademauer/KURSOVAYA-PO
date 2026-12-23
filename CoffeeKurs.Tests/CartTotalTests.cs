using NUnit.Framework;
using CoffeeKurs.BLL.Models;
using CoffeeKurs.BLL.Services;
using CoffeeKurs.DAL;
using System.Collections.Generic;
using System.Linq;

namespace CoffeeKurs.Tests
{
    [TestFixture]
    public class CartTotalTests
    {
        private CartService _cartService;

        [SetUp]
        public void Setup()
        {
            _cartService = new CartService();
        }

        [Test]
        public void GetCartTotal_EmptyCart_ReturnsZero()
        {
            // Act
            decimal total = _cartService.GetCartTotal();

            // Assert
            Assert.That(total, Is.EqualTo(0m));
        }

        [Test]
        public void GetCartTotal_MultipleItemsWithIngredients_ReturnsCorrectSum()
        {
            // Arrange
            var cappuccino = new ProductDto { ProductId = 1, Name = "Капучино", Price = 220m };
            var espresso = new ProductDto { ProductId = 2, Name = "Эспрессо", Price = 150m };
            var caramelSyrup = new SelectedIngredient
            {
                Ingredient = new Ingredient { IngredientId = 1, Name = "Сироп Карамель", Price = 30m },
                Count = 1
            };

            _cartService.AddToCart(cappuccino);
            _cartService.Cart.First().Quantity = 2;

            _cartService.AddToCart(espresso, new List<SelectedIngredient> { caramelSyrup });

            // Act
            decimal total = _cartService.GetCartTotal();

            // Assert
            Assert.That(total, Is.EqualTo(620m));
        }

        [Test]
        public void RemoveFromCart_ExistingItem_RemovesItemAndUpdatesTotal()
        {
            // Arrange
            var cappuccino = new ProductDto { ProductId = 1, Name = "Капучино", Price = 220m };
            var latte = new ProductDto { ProductId = 2, Name = "Латте", Price = 250m };

            _cartService.AddToCart(cappuccino);
            _cartService.AddToCart(latte);
            var itemToRemove = _cartService.Cart.First(c => c.Product.ProductId == 1);

            // Act
            _cartService.RemoveFromCart(itemToRemove);

            // Assert
            Assert.That(_cartService.Cart.Count, Is.EqualTo(1));
            Assert.That(_cartService.GetCartTotal(), Is.EqualTo(250m));
        }
    }
}