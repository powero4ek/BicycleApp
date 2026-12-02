using System;
using System.Collections.Generic;
using System.Windows;
using VeloDrive.Services;

namespace VeloDrive.Models
{
    public class OrderInfo
    {
        public int OrderId { get; set; }

        public DateTime OrderDate { get; set; }

        public DateTime DeliveryDate { get; set; }

        public int PickupPointId { get; set; }

        public string PickupPointAddress { get; set; }

        public int UserId { get; set; }

        public string ClientName { get; set; }

        public string ReceiveCode { get; set; }

        public int StatusId { get; set; }

        public string StatusName { get; set; }

        public List<OrderItemRow> Items { get; set; } = new List<OrderItemRow>();

        public string TitleText => "Заказ № " + OrderId;

        public string ItemsText
        {
            get
            {
                List<string> parts = new List<string>();

                foreach (OrderItemRow item in Items)
                {
                    parts.Add(item.Article + " × " + item.Quantity);
                }

                return "Артикул заказа: " + string.Join("; ", parts);
            }
        }

        public string StatusText => "Статус заказа: " + StatusName;

        public string ClientText => "Клиент: " + ClientName;

        public string PickupText => "Адрес пункта выдачи: " + PickupPointAddress;

        public string CodeText => "Код для получения: " + ReceiveCode;

        public string OrderDateText => "Дата заказа: " + OrderDate.ToString("dd.MM.yyyy", AppCulture.Russian);

        public string DeliveryDateText => "Дата доставки: " + DeliveryDate.ToString("dd.MM.yyyy", AppCulture.Russian);

        public Visibility AdminActionsVisibility =>
            SessionContext.IsAdministrator ? Visibility.Visible : Visibility.Collapsed;
    }
}
