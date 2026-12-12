using NUnit.Framework;
using CoffeeKurs.BLL.Models;
using CoffeeKurs.BLL.Services;
using CoffeeKurs.DAL;
using System.Collections.Generic;
using System.Linq;

namespace CoffeeKurs.Tests
{
    [TestFixture]
    public class CoffeeShopTests
    {
        private CartService _cartService;

        [SetUp]
        public void Setup()
        {
            _cartService = new CartService();
        }

        //Расчёт суммы пустой корзины
        [Test]
        public void GetCartTotal_EmptyCart_ReturnsZero()
        {
            // Act
            decimal total = _cartService.GetCartTotal();

            // Assert
            Assert.That(total, Is.EqualTo(0m));
        }

        //Расчёт стоимости нескольких напитков с добавками и количеством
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

        //Проверка максимального списания бонусов (ограничение суммой заказа)
        [Test]
        public void GetMaxAvailableBonus_UserHasMoreBonusesThanTotal_CapsAtOrderTotal()
        {
            _cartService.AddToCart(new ProductDto { ProductId = 3, Name = "Латте", Price = 250m });
            var user = new UserDto { UserId = 1, BonusPoints = 500 };

            // Act
            int bonusToUse = _cartService.GetMaxAvailableBonus(user);

            // Assert
            Assert.That(bonusToUse, Is.EqualTo(250));
        }

        //Проверка списания бонусов, когда у клиента меньше бонусов, чем сумма заказа
        [Test]
        public void GetMaxAvailableBonus_UserHasLessBonusesThanTotal_ReturnsAllUserBonuses()
        {
            _cartService.AddToCart(new ProductDto { ProductId = 3, Name = "Латте", Price = 250m });
            var user = new UserDto { UserId = 1, BonusPoints = 80 };

            // Act
            int bonusToUse = _cartService.GetMaxAvailableBonus(user);

            // Assert
            Assert.That(bonusToUse, Is.EqualTo(80));
        }

        //Проверка русского названия статуса в истории заказов клиента
        [Test]
        public void OrderHistoryDto_StatusReady_ReturnsRussianStatusName()
        {
            // Arrange
            var historyItem = new OrderHistoryDto
            {
                OrderId = 5,
                Status = OrderStatusEnum.Ready
            };

            // Act & Assert
            Assert.That(historyItem.StatusName, Is.EqualTo("Готов к выдаче"));
        }
    }
}