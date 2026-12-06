using System;
using System.Collections.Generic;
using System.Text;

namespace CoffeeKurs.BLL.Models
{
    public enum OrderStatusEnum
    {
        Created = 1,    // Оформлен
        Preparing = 2,  // Готовится
        Ready = 3,      // Готов к выдаче
        Completed = 4,  // Выдан
        Cancelled = 5   // Отменён
    }
}
