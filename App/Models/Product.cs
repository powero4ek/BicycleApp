using System;
using System.Windows;
using System.Windows.Media;
using VeloDrive.Services;

namespace VeloDrive.Models
{
    public class Product
    {
        private const int HighDiscountThreshold = 15;

        private static readonly Brush whiteBrush = CreateBrush("#FFFFFF");
        private static readonly Brush blackBrush = CreateBrush("#000000");
        private static readonly Brush highDiscountBrush = CreateBrush("#483D8B");
        private static readonly Brush lightRedBrush = CreateBrush("#FFB3B3");
        private static readonly Brush redBrush = CreateBrush("#D32F2F");

        public int ProductId { get; set; }

        public string Article { get; set; }

        public string Name { get; set; }

        public int UnitId { get; set; }

        public string UnitName { get; set; }

        public decimal Price { get; set; }

        public int SupplierId { get; set; }

        public string SupplierName { get; set; }

        public int ManufacturerId { get; set; }

        public string ManufacturerName { get; set; }

        public int CategoryId { get; set; }

        public string CategoryName { get; set; }

        public int DiscountPercent { get; set; }

        public int StockQuantity { get; set; }

        public string Description { get; set; }

        public string PhotoFileName { get; set; }

        public decimal FinalPrice => Math.Round(Price * (100 - DiscountPercent) / 100m, 2);

        public bool HasDiscount => DiscountPercent > 0;

        public bool HasHighDiscount => DiscountPercent > HighDiscountThreshold;

        public string TitleText => CategoryName + " | " + Name;

        public string DescriptionText => "Описание товара: " + Description;

        public string ManufacturerText => "Производитель: " + ManufacturerName;

        public string SupplierText => "Поставщик: " + SupplierName;

        public string UnitText => "Единица измерения: " + UnitName;

        public string StockText => "Количество на складе: " + StockQuantity;

        public string OldPriceText => FormatMoney(Price);

        public string FinalPriceText => FormatMoney(FinalPrice);

        public string DiscountText => DiscountPercent + "%";

        public Visibility OldPriceVisibility => HasDiscount ? Visibility.Visible : Visibility.Collapsed;

        public Visibility AdminActionsVisibility =>
            SessionContext.IsAdministrator ? Visibility.Visible : Visibility.Collapsed;

        // Если скидка больше 15%, фон карточки #483D8B (по руководству по стилю)
        public Brush CardBackground => HasHighDiscount ? highDiscountBrush : whiteBrush;

        public Brush CardForeground => HasHighDiscount ? whiteBrush : blackBrush;

        public Brush OldPriceBrush => HasHighDiscount ? lightRedBrush : redBrush;

        public ImageSource Photo => ImageService.LoadProductImage(PhotoFileName, 300);

        private static string FormatMoney(decimal value)
        {
            return value.ToString("N2", AppCulture.Russian) + " руб.";
        }

        private static Brush CreateBrush(string colorCode)
        {
            SolidColorBrush brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(colorCode));
            brush.Freeze();
            return brush;
        }
    }
}
