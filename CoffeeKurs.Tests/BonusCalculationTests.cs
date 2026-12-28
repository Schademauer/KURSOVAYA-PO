using NUnit.Framework;
using CoffeeKurs.BLL.Models;
using CoffeeKurs.BLL.Services;

namespace CoffeeKurs.Tests
{
    [TestFixture]
    public class BonusCalculationTests
    {
        private CartService _cartService;

        [SetUp]
        public void Setup()
        {
            _cartService = new CartService();
        }

        [Test]
        public void GetMaxAvailableBonus_UserHasMoreBonusesThanTotal_CapsAtOrderTotal()
        {
            // Arrange
            _cartService.AddToCart(new ProductDto { ProductId = 3, Name = "Латте", Price = 250m });
            var user = new UserDto { UserId = 1, BonusPoints = 500 };

            // Act
            int bonusToUse = _cartService.GetMaxAvailableBonus(user);

            // Assert
            Assert.That(bonusToUse, Is.EqualTo(250));
        }


        [Test]
        public void GetMaxAvailableBonus_UserHasLessBonusesThanTotal_ReturnsAllUserBonuses()
        {
            // Arrange
            _cartService.AddToCart(new ProductDto { ProductId = 3, Name = "Латте", Price = 250m });
            var user = new UserDto { UserId = 1, BonusPoints = 80 };

            // Act
            int bonusToUse = _cartService.GetMaxAvailableBonus(user);

            // Assert
            Assert.That(bonusToUse, Is.EqualTo(80));
        }
    }
}