using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace CoffeeKurs.BLL.Models
{
    public class OrderHistoryDto
    {
        public int OrderId { get; set; }
        public DateOnly CreatedDate { get; set; }
        public TimeOnly CreatedTime { get; set; }
        public decimal FinalAmount { get; set; }
        public OrderStatusEnum Status { get; set; }
        public string Comment { get; set; } = string.Empty;
        public bool CanCancel => Status == OrderStatusEnum.Created;

        public string DateText => $"{CreatedDate:dd.MM.yyyy} {CreatedTime:HH:mm}";

        public string StatusName => Status switch
        {
            OrderStatusEnum.Created => "Оформлен",
            OrderStatusEnum.Preparing => "Готовится",
            OrderStatusEnum.Ready => "Готов к выдаче",
            OrderStatusEnum.Completed => "Выдан",
            OrderStatusEnum.Cancelled => "Отменён",
            _ => "Неизвестно"
        };
    }

    public class AdminOrderDto : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

        public int OrderId { get; set; }
        public string ClientName { get; set; } = string.Empty;
        public DateOnly CreatedDate { get; set; }
        public TimeOnly CreatedTime { get; set; }
        public decimal FinalAmount { get; set; }
        public string Comment { get; set; } = string.Empty;
        public string Composition { get; set; } = string.Empty;

        private OrderStatusEnum _status;
        public OrderStatusEnum Status
        {
            get => _status;
            set
            {
                if (_status == value) return;
                _status = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(StatusButtonText));
                OnPropertyChanged(nameof(StatusButtonColor));
                OnPropertyChanged(nameof(CanAdvanceStatus));
                OnPropertyChanged(nameof(IsActive));
            }
        }

        private bool _isUrgent;
        public bool IsUrgent
        {
            get => _isUrgent;
            set
            {
                if (_isUrgent == value) return;
                _isUrgent = value;
                OnPropertyChanged();
            }
        }

        public string DateText => $"{CreatedDate:dd.MM.yyyy} {CreatedTime:HH:mm}";

        public bool IsActive => Status is OrderStatusEnum.Created or OrderStatusEnum.Preparing or OrderStatusEnum.Ready;

        public bool CanAdvanceStatus => Status is OrderStatusEnum.Created or OrderStatusEnum.Preparing or OrderStatusEnum.Ready;


        public string StatusButtonText => Status switch
        {
            OrderStatusEnum.Created => "Оформлен → Готовить",
            OrderStatusEnum.Preparing => "Готовится → Готов",
            OrderStatusEnum.Ready => "Готов → Выдать",
            OrderStatusEnum.Completed => "✓ Выдан",
            OrderStatusEnum.Cancelled => "✕ Отменён",
            _ => "Неизвестно"
        };


        public string StatusButtonColor => Status switch
        {
            OrderStatusEnum.Created => "#D97706",   // Рыжий (новый заказ)
            OrderStatusEnum.Preparing => "#2563EB", // Синий (в работе)
            OrderStatusEnum.Ready => "#16A34A",     // Зелёный (можно забирать)
            OrderStatusEnum.Completed => "#9CA3AF", // Серый (завершён)
            OrderStatusEnum.Cancelled => "#DC2626", // Красный (отменён)
            _ => "#4A3728"
        };
    }
}