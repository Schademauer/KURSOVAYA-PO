using CoffeeKurs.BLL.Models;
using CoffeeKurs.BLL.Services;
using CoffeeKurs.PL.Base;
using CoffeeKurs.PL.Commands;
using System;
using System.Windows;

namespace CoffeeKurs.PL.ViewModels
{
    public class ProductEditViewModel : ViewModelBase
    {
        private readonly ProductService _productService = new();
        private readonly int? _productId;          // null = режим добавления

        public string Title { get; }

        private string _name = string.Empty;
        public string Name
        {
            get => _name;
            set => SetProperty(ref _name, value);
        }

        private string _priceText = "0";
        public string PriceText
        {
            get => _priceText;
            set => SetProperty(ref _priceText, value);
        }

        private string _description = string.Empty;
        public string Description
        {
            get => _description;
            set => SetProperty(ref _description, value);
        }

        private bool _isAvailable = true;
        public bool IsAvailable
        {
            get => _isAvailable;
            set => SetProperty(ref _isAvailable, value);
        }

        public RelayCommand SaveCommand { get; }

        public bool IsSaved { get; private set; } = false;

        public ProductEditViewModel(ProductDto? product = null)
        {
            if (product == null)
            {
                Title = "Добавление продукта";
                _productId = null;
            }
            else
            {
                Title = "Редактирование продукта";
                _productId = product.ProductId;
                Name = product.Name;
                PriceText = product.Price.ToString("0");
                Description = product.Description;
                IsAvailable = product.CanBuy;      // используем CanBuy как IsAvailable
            }

            SaveCommand = new RelayCommand(_ => Save());
        }

        private void Save()
        {
            if (string.IsNullOrWhiteSpace(Name))
            {
                MessageBox.Show("Введите название продукта");
                return;
            }

            if (!decimal.TryParse(PriceText.Replace(".", ","), out decimal price) || price < 0)
            {
                MessageBox.Show("Введите корректную цену");
                return;
            }

            try
            {
                if (_productId == null)
                {
                    // Добавление
                    _productService.AddProduct(Name.Trim(), Description.Trim(), price, IsAvailable);
                }
                else
                {
                    // Редактирование
                    _productService.UpdateProduct(_productId.Value, Name.Trim(), Description.Trim(), price, IsAvailable);
                }

                IsSaved = true;

                // Закрываем окно
                foreach (Window window in Application.Current.Windows)
                {
                    if (window.DataContext == this)
                    {
                        window.DialogResult = true;
                        window.Close();
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при сохранении:\n" + ex.Message);
            }
        }
    }
}