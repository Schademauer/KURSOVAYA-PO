using CoffeeKurs.BLL.Models;
using CoffeeKurs.BLL.Services;
using CoffeeKurs.PL.Base;
using CoffeeKurs.PL.Commands;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;
namespace CoffeeKurs.PL.ViewModels
{
    public class MainWindowViewModel : ViewModelBase
    {
        // ====================== ПРОФИЛЬ ======================
        private string _profileFullName = string.Empty;
        public string ProfileFullName
        {
            get => _profileFullName;
            set => SetProperty(ref _profileFullName, value);
        }

        private string _profileLogin = string.Empty;
        public string ProfileLogin
        {
            get => _profileLogin;
            set => SetProperty(ref _profileLogin, value);
        }

        private int _profileBonusPoints;
        public int ProfileBonusPoints
        {
            get => _profileBonusPoints;
            set => SetProperty(ref _profileBonusPoints, value);
        }

        public ObservableCollection<OrderHistoryDto> OrderHistory { get; } = new();

        // ====================== СЕРВИСЫ ======================
        private readonly ProductService _productService = new();
        private readonly OrderService _orderService = new();
        private readonly AuthService _authService = new();
        private readonly CartService _cartService = new();

        public Action<CartItem>? OpenIngredientsWindow { get; set; }

        // ====================== БОНУСЫ ======================
        private bool _useBonuses;
        public bool UseBonuses
        {
            get => _useBonuses;
            set
            {
                if (SetProperty(ref _useBonuses, value))
                    UpdateBonusValues();
            }
        }
        public int AvailableBonuses => CurrentUser?.BonusPoints ?? 0;

        private int _bonusToUse;
        public int BonusToUse
        {
            get => _bonusToUse;
            set => SetProperty(ref _bonusToUse, value);
        }

        public string AvailableBonusesText => $"Доступно бонусов: {AvailableBonuses}";
        public string BonusToUseText => UseBonuses
            ? $"Будет списано: {BonusToUse} ₽"
            : "Бонусы не используются";

        // ====================== НАВИГАЦИЯ ======================
        private string _currentView = "Menu";
        public string CurrentView
        {
            get => _currentView;
            set => SetProperty(ref _currentView, value);
        }

        // ====================== ДАННЫЕ ======================
        public ObservableCollection<ProductDto> Products { get; } = new();
        public ObservableCollection<CartItem> Cart => _cartService.Cart;

        public string CartTotalText => $"Итого: {_cartService.GetCartTotal():0} ₽";
        public string PaymentTotalText => $"{_cartService.GetCartTotal():0} ₽";

     
        public string FinalPaymentText
        {
            get
            {
                var total = _cartService.GetCartTotal();
                var toPay = UseBonuses ? Math.Max(0, total - BonusToUse) : total;
                return $"{toPay:0} ₽";
            }
        }

        private string _commentInput = string.Empty;
        public string CommentInput
        {
            get => _commentInput;
            set => SetProperty(ref _commentInput, value);
        }

        private string _loginInput = string.Empty;
        public string LoginInput
        {
            get => _loginInput;
            set => SetProperty(ref _loginInput, value);
        }

        private string _passwordInput = string.Empty;
        public string PasswordInput
        {
            get => _passwordInput;
            set => SetProperty(ref _passwordInput, value);
        }

        private UserDto? _currentUser;
        public UserDto? CurrentUser
        {
            get => _currentUser;
            set
            {
                SetProperty(ref _currentUser, value);
                OnPropertyChanged(nameof(UserDisplayName));
                OnPropertyChanged(nameof(LoginButtonText));
                OnPropertyChanged(nameof(IsAdmin));
                OnPropertyChanged(nameof(CanUseCart));
                OnPropertyChanged(nameof(AvailableBonuses));
                OnPropertyChanged(nameof(AvailableBonusesText));
            }
        }

        public string UserDisplayName => CurrentUser != null ? CurrentUser.DisplayName : "Гость";
        public string LoginButtonText => CurrentUser != null ? "Выйти" : "Войти";
        public bool IsAdmin => CurrentUser?.IsAdmin == true;
        public bool CanUseCart => CurrentUser != null && !CurrentUser.IsAdmin;
        // ===== ОТЧЁТ =====
        public decimal ReportTotalRevenue { get; set; }
        public int ReportOrdersCount { get; set; }
        public ObservableCollection<ProductSalesDto> ReportProducts { get; } = new();

        public string ReportTotalRevenueText => $"Общая выручка: {ReportTotalRevenue:0} ₽";
        public string ReportOrdersCountText => $"Количество заказов: {ReportOrdersCount}";
        public RelayCommand CancelOrderHistoryCommand { get; }

        public RelayCommand LoadReportCommand { get; }
        public RelayCommand ExportReportCommand { get; }
        public ICommand ShowReportChartCommand { get; }

        // ====================== КОМАНДЫ ======================
        public RelayCommand ShowLoginViewCommand { get; }
        public RelayCommand ShowMenuViewCommand { get; }
        public RelayCommand ShowCartViewCommand { get; }
        public RelayCommand ShowPaymentViewCommand { get; }
        public RelayCommand ShowProfileCommand { get; }
        public RelayCommand LogoutCommand { get; }
        public RelayCommand LoginCommand { get; }
        public RelayCommand AddToCartCommand { get; }
        public RelayCommand RemoveFromCartCommand { get; }
        public RelayCommand IncreaseQuantityCommand { get; }
        public RelayCommand DecreaseQuantityCommand { get; }
        public RelayCommand EditIngredientsCommand { get; }
        public RelayCommand PayCommand { get; }
        public RelayCommand CancelOrderCommand { get; }
        public RelayCommand ResetOrdersSortCommand { get; }
        // Для админки
        public ObservableCollection<ProductDto> AdminProducts { get; } = new();

        public RelayCommand LoadAdminProductsCommand { get; }
        public RelayCommand ToggleAvailabilityCommand { get; }
        public RelayCommand DeleteProductCommand { get; }

        public RelayCommand AddProductCommand { get; }
        public RelayCommand EditProductCommand { get; }
        public ObservableCollection<AdminOrderDto> AdminOrders { get; } = new();
        public RelayCommand LoadAdminOrdersCommand { get; }
        public RelayCommand AdvanceOrderStatusCommand { get; }

        public MainWindowViewModel()
        {
            LoadProducts();
            ShowReportChartCommand = new RelayCommand(_ => ShowReportChart());
            ShowProfileCommand = new RelayCommand(_ => ShowProfile(), _ => CurrentUser != null);
            ShowLoginViewCommand = new RelayCommand(_ => CurrentView = "Login");
            ShowMenuViewCommand = new RelayCommand(_ => { LoadProducts(); CurrentView = "Menu"; });
            ShowCartViewCommand = new RelayCommand(_ =>
            {
                if (CanUseCart) CurrentView = "Cart";
            });
            LoadAdminOrdersCommand = new RelayCommand(_ => LoadAdminOrders());
            ShowPaymentViewCommand = new RelayCommand(_ =>
            {
                if (!CanUseCart) return;
                UpdateBonusValues();
                CurrentView = "Payment";
            });
            CancelOrderHistoryCommand = new RelayCommand(param =>
            {
                if (param is OrderHistoryDto order)
                    CancelUserOrder(order);
            });
            LogoutCommand = new RelayCommand(_ =>
            {
                CurrentUser = null;
                UseBonuses = false;
                LoadProducts();
                CurrentView = "Menu";
                MessageBox.Show("Вы вышли из аккаунта.");
            });

            LoginCommand = new RelayCommand(_ => DoLogin());
            //------------------------------------
            AddToCartCommand = new RelayCommand(param => AddToCart(param as ProductDto));
            RemoveFromCartCommand = new RelayCommand(param =>
            {
                if (param is CartItem item)
                {
                    _cartService.RemoveFromCart(item);
                    RefreshCart();
                }
            });
            //-------------------------------
            IncreaseQuantityCommand = new RelayCommand(param =>
            {
                if (param is CartItem item)
                {
                    item.Quantity++;
                    RefreshCart();
                }
            });

            DecreaseQuantityCommand = new RelayCommand(param =>
            {
                if (param is CartItem item)
                {
                    if (item.Quantity > 1)
                        item.Quantity--;
                    else
                        _cartService.RemoveFromCart(item);

                    RefreshCart();
                }
            });

            EditIngredientsCommand = new RelayCommand(param =>
            {
                if (param is CartItem item)
                    OpenIngredientsWindow?.Invoke(item);
            });

            PayCommand = new RelayCommand(_ => Pay());
            CancelOrderCommand = new RelayCommand(_ =>
            {
                _cartService.ClearCart();
                RefreshCart();
                LoadProducts();          
                CurrentView = "Menu";
            });
            LoadAdminProductsCommand = new RelayCommand(_ => LoadAdminProducts());
            ToggleAvailabilityCommand = new RelayCommand(param =>
            {
                if (param is ProductDto p)
                {
                    _productService.ToggleProductAvailability(p.ProductId);
                    LoadAdminProducts();
                    LoadProducts(); 
                }
            });
            LoadAdminOrdersCommand = new RelayCommand(_ => LoadAdminOrders());
            AdvanceOrderStatusCommand = new RelayCommand(param =>
            {
                if (param is AdminOrderDto order)
                    AdvanceOrderStatus(order);
            });
            DeleteProductCommand = new RelayCommand(param =>
            {
                if (param is ProductDto p)
                {
                    var result = MessageBox.Show($"Удалить продукт «{p.Name}»?", "Подтверждение",
                        MessageBoxButton.YesNo, MessageBoxImage.Warning);
                    if (result == MessageBoxResult.Yes)
                    {
                        _productService.DeleteProduct(p.ProductId);
                        LoadAdminProducts();
                        LoadProducts();
                    }
                }
            });
            AddProductCommand = new RelayCommand(_ => OpenProductEditor(null));
            EditProductCommand = new RelayCommand(param =>
            {
                if (param is ProductDto p)
                    OpenProductEditor(p);
            });
            LoadReportCommand = new RelayCommand(_ => LoadSalesReport());
            ExportReportCommand = new RelayCommand(_ => ExportReportToExcel());
            ResetOrdersSortCommand = new RelayCommand(_ => ResetOrdersSort());
        }

        // ====================== МЕТОДЫ ======================
        private void CancelUserOrder(OrderHistoryDto order)
        {
            if (CurrentUser == null) return;

            var confirm = MessageBox.Show(
                $"Отменить заказ №{order.OrderId}?",
                "Подтверждение отмены",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes) return;

            try
            {
                _orderService.CancelOrder(order.OrderId, CurrentUser.UserId);

                var updatedUser = _authService.GetUserById(CurrentUser.UserId);
                if (updatedUser != null)
                {
                    CurrentUser = updatedUser;
                    ProfileBonusPoints = updatedUser.BonusPoints;
                }

                LoadOrderHistory();
                MessageBox.Show($"Заказ №{order.OrderId} отменён.", "Готово",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось отменить заказ:\n" + ex.Message, "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private void ShowReportChart()
        {
            if (ReportProducts == null || ReportProducts.Count == 0)
            {
                MessageBox.Show("Нет данных для построения диаграммы. Сначала обновите отчёт.",
                                "Диаграмма", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var chartWindow = new ReportChartWindow(ReportProducts)
            {
                Owner = Application.Current.MainWindow
            };
            chartWindow.ShowDialog();
        }
        public void ResetOrdersSort()
        {
            var view = CollectionViewSource.GetDefaultView(AdminOrders);
            if (view != null)
            {
                view.SortDescriptions.Clear();
                view.Refresh();
            }
        }
        private void LoadSalesReport()
        {
            try
            {
                var report = _orderService.GetSalesReport();

                ReportTotalRevenue = report.TotalRevenue;
                ReportOrdersCount = report.OrdersCount;

                ReportProducts.Clear();
                foreach (var p in report.Products)
                    ReportProducts.Add(p);

                OnPropertyChanged(nameof(ReportTotalRevenueText));
                OnPropertyChanged(nameof(ReportOrdersCountText));
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки отчёта: " + ex.Message);
            }
        }
        public void LoadAdminOrders()
        {
            try
            {
                AdminOrders.Clear();
                foreach (var order in _orderService.GetAllOrdersForAdmin())
                    AdminOrders.Add(order);

                ResetOrdersSort();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки заказов: " + ex.Message);
            }
        }

        private void AdvanceOrderStatus(AdminOrderDto order)
        {
            try
            {
                var newStatus = _orderService.AdvanceOrderStatus(order.OrderId);
                order.Status = newStatus;

                // Если заказ выдан - сортировка
                if (newStatus == OrderStatusEnum.Completed)
                    LoadAdminOrders();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при смене статуса: " + ex.Message);
            }
        }
        private void ExportReportToExcel()
        {
            try
            {
                if (ReportProducts.Count == 0)
                {
                    MessageBox.Show("Нет данных для экспорта. Сначала обновите отчёт.");
                    return;
                }

                var dialog = new Microsoft.Win32.SaveFileDialog
                {
                    Filter = "Excel файлы (*.csv)|*.csv",
                    FileName = $"Отчёт_по_продажам_{DateTime.Now:yyyy-MM-dd}.csv",
                    DefaultExt = ".csv"
                };

                if (dialog.ShowDialog() != true) return;

                var sb = new System.Text.StringBuilder();

                // Заголовок
                sb.AppendLine("Отчёт по продажам кофейни");
                sb.AppendLine($"Дата формирования;{DateTime.Now:dd.MM.yyyy HH:mm}");
                sb.AppendLine($"Общая выручка;{ReportTotalRevenue:0} руб.");
                sb.AppendLine($"Количество заказов;{ReportOrdersCount}");
                sb.AppendLine();

                // Шапка таблицы
                sb.AppendLine("Продукт;Продано шт.;Сумма руб.");

                // Данные
                foreach (var item in ReportProducts)
                {
                    sb.AppendLine($"{item.ProductName};{item.QuantitySold};{item.TotalSum:0}");
                }

                System.IO.File.WriteAllText(dialog.FileName, sb.ToString(), System.Text.Encoding.UTF8);

                MessageBox.Show($"Отчёт успешно сохранён:\n{dialog.FileName}", "Экспорт завершён",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при экспорте:\n" + ex.Message);
            }
        }
        private void OpenProductEditor(ProductDto? product)
        {
            var vm = new ProductEditViewModel(product);
            var window = new ProductEditWindow
            {
                DataContext = vm,
                Owner = Application.Current.MainWindow
            };

            if (window.ShowDialog() == true)
            {
                LoadAdminProducts();
                LoadProducts();     // j,yjdktybt меню клиентов
            }
        }
        public void LoadAdminProducts()
        {
            AdminProducts.Clear();
            foreach (var p in _productService.GetAllProductsForAdmin())
                AdminProducts.Add(p);
        }
        private void UpdateBonusValues()
        {
            var total = (int)_cartService.GetCartTotal();
            BonusToUse = UseBonuses ? Math.Min(AvailableBonuses, total) : 0;

            OnPropertyChanged(nameof(AvailableBonusesText));
            OnPropertyChanged(nameof(BonusToUseText));
            OnPropertyChanged(nameof(FinalPaymentText));
            OnPropertyChanged(nameof(PaymentTotalText));
        }

        public void RefreshCart()
        {
            OnPropertyChanged(nameof(CartTotalText));
            OnPropertyChanged(nameof(PaymentTotalText));
            UpdateBonusValues();
        }

        public void RefreshUIAfterIngredientsChanged()
        {
            foreach (var item in Cart)
                item.NotifyIngredientsChanged();

            RefreshCart();
            CurrentView = "Cart";
        }

        public void LoadProducts()
        {
            try
            {
                Products.Clear();
                bool canBuy = CurrentUser != null && !CurrentUser.IsAdmin;

                foreach (var p in _productService.GetAllAvailableProducts(isGuest: CurrentUser == null))
                {
                    p.CanBuy = canBuy;
                    Products.Add(p);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки товаров: " + ex.Message);
            }
        }

        private void AddToCart(ProductDto? product)
        {
            if (product == null) return;
            _cartService.AddToCart(product);
            product.CanBuy = false;
            RefreshCart();
        }

        private void DoLogin()
        {
            if (string.IsNullOrWhiteSpace(LoginInput) || string.IsNullOrWhiteSpace(PasswordInput))
            {
                MessageBox.Show("Пожалуйста, введите логин и пароль.");
                return;
            }

            var user = _authService.Login(LoginInput, PasswordInput);
            if (user != null)
            {
                CurrentUser = user;
                LoginInput = "";
                PasswordInput = "";
                MessageBox.Show($"Добро пожаловать, {user.FirstName}!");
                LoadProducts();
                CurrentView = user.IsAdmin ? "Admin" : "Menu";
                if (user.IsAdmin)
                {
                    LoadAdminProducts();
                    LoadSalesReport();
                    LoadAdminOrders();
                }
            }
            else
            {
                MessageBox.Show("Неверный логин или пароль.");
            }
        }
        
        private void Pay()
        {
            if (Cart.Count == 0)
            {
                MessageBox.Show("Корзина пуста.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                int bonusToSpend = UseBonuses ? BonusToUse : 0;

                int orderId = _orderService.CreateOrder(
                    Cart.ToList(),
                    CommentInput,
                    CurrentUser,
                    bonusToSpend);

                MessageBox.Show($"Заказ №{orderId} успешно оформлен!", "Успех",
                    MessageBoxButton.OK, MessageBoxImage.Information);


                if (CurrentUser != null)
                {
                    var updatedUser = _authService.GetUserById(CurrentUser.UserId);
                    if (updatedUser != null)
                    {
                        CurrentUser = updatedUser;   
                    }
                }

                _cartService.ClearCart();
                CommentInput = "";
                UseBonuses = false;
                RefreshCart();
                LoadProducts();
                CurrentView = "Menu";
            }
            catch (Exception ex)
            {
                string errorMsg = ex.InnerException?.Message ?? ex.Message;
                MessageBox.Show("Ошибка при оформлении заказа:\n" + errorMsg, "Ошибка БД",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ShowProfile()
        {
            if (CurrentUser == null) return;

            ProfileFullName = $"{CurrentUser.FirstName} {CurrentUser.LastName}".Trim();
            ProfileLogin = CurrentUser.Login ?? "";
            ProfileBonusPoints = CurrentUser.BonusPoints;

            LoadOrderHistory();
            CurrentView = "Profile";
        }

        private void LoadOrderHistory()
        {
            OrderHistory.Clear();
            if (CurrentUser == null) return;

            try
            {
                var orders = _orderService.GetOrdersByUser(CurrentUser.UserId);
                foreach (var order in orders)
                    OrderHistory.Add(order);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки истории заказов: " + ex.Message);
            }
        }
    }
}