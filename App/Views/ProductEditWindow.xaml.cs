using System;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using VeloDrive.Data;
using VeloDrive.Models;
using VeloDrive.Services;

namespace VeloDrive.Views
{
    public partial class ProductEditWindow : Window
    {
        private const decimal MaxPrice = 99999999.99m;
        private const long MaxPhotoBytes = 10 * 1024 * 1024;

        private readonly ProductRepository productRepository;
        private readonly Product editedProduct;
        private string currentPhotoFileName;
        private string newPhotoSourcePath;
        private bool hasUnsavedChanges;

        /// <summary>true, если данные были сохранены в базу (главное окно обновит список).</summary>
        public bool IsSaved { get; private set; }

        /// <param name="product">Редактируемый товар; null — режим добавления нового товара.</param>
        public ProductEditWindow(ProductRepository productRepository, ReferenceRepository referenceRepository, Product product)
        {
            InitializeComponent();

            this.productRepository = productRepository;
            editedProduct = product;

            if (product == null)
            {
                Title = "ВелосипедДрайв — Добавление товара";
                HeaderTextBlock.Text = "Добавление товара";
            }
            else
            {
                Title = "ВелосипедДрайв — Редактирование товара";
                HeaderTextBlock.Text = "Редактирование товара";
            }

            LoadReferences(referenceRepository);

            if (product != null)
            {
                FillForm(product);
            }

            ShowPhoto();

            // Заполнение полей программно не считается изменением со стороны пользователя
            hasUnsavedChanges = false;
        }

        private void LoadReferences(ReferenceRepository referenceRepository)
        {
            try
            {
                CategoryComboBox.ItemsSource = referenceRepository.GetCategories();
                ManufacturerComboBox.ItemsSource = referenceRepository.GetManufacturers();
                SupplierComboBox.ItemsSource = referenceRepository.GetSuppliers();
                UnitComboBox.ItemsSource = referenceRepository.GetUnits();
            }
            catch (Exception exception)
            {
                MessageBox.Show(
                    "Не удалось загрузить справочники из базы данных. Вернитесь назад и повторите попытку.\n\n" +
                    "Подробности: " + exception.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void FillForm(Product product)
        {
            ArticleTextBox.Text = product.Article;
            NameTextBox.Text = product.Name;
            CategoryComboBox.SelectedValue = product.CategoryId;
            ManufacturerComboBox.SelectedValue = product.ManufacturerId;
            SupplierComboBox.SelectedValue = product.SupplierId;
            PriceTextBox.Text = product.Price.ToString("0.00", AppCulture.Russian);
            UnitComboBox.SelectedValue = product.UnitId;
            DiscountTextBox.Text = product.DiscountPercent.ToString(CultureInfo.InvariantCulture);
            StockTextBox.Text = product.StockQuantity.ToString(CultureInfo.InvariantCulture);
            DescriptionTextBox.Text = product.Description;
            currentPhotoFileName = product.PhotoFileName;
        }

        private void ShowPhoto()
        {
            if (newPhotoSourcePath != null)
            {
                PhotoImage.Source = ImageService.LoadImageFromPath(newPhotoSourcePath, 400);
            }
            else
            {
                PhotoImage.Source = ImageService.LoadProductImage(currentPhotoFileName, 400);
            }
        }

        private void ChoosePhotoButton_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Title = "Выберите фото товара";
            dialog.Filter = "Изображения (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp";

            if (dialog.ShowDialog(this) != true)
            {
                return;
            }

            try
            {
                if (new FileInfo(dialog.FileName).Length > MaxPhotoBytes)
                {
                    MessageService.ShowWarning(this, "Файл слишком большой. Выберите изображение размером не более 10 МБ.");
                    return;
                }
            }
            catch (Exception exception)
            {
                MessageService.ShowError(this, "Не удалось прочитать выбранный файл.\n\nПодробности: " + exception.Message);
                return;
            }

            if (ImageService.LoadImageFromPath(dialog.FileName, 400) == null)
            {
                MessageService.ShowWarning(this, "Не удалось открыть выбранный файл как изображение. Выберите файл JPG, PNG или BMP.");
                return;
            }

            newPhotoSourcePath = dialog.FileName;
            hasUnsavedChanges = true;
            ShowPhoto();
        }

        private void RemovePhotoButton_Click(object sender, RoutedEventArgs e)
        {
            newPhotoSourcePath = null;
            currentPhotoFileName = null;
            hasUnsavedChanges = true;
            ShowPhoto();
        }

        private void TextField_TextChanged(object sender, TextChangedEventArgs e)
        {
            hasUnsavedChanges = true;
        }

        private void ComboField_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            hasUnsavedChanges = true;
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Window_Closing(object sender, CancelEventArgs e)
        {
            if (IsSaved || !hasUnsavedChanges)
            {
                return;
            }

            bool closeWithoutSaving = MessageService.Confirm(
                this,
                "Внесённые изменения не сохранены и будут потеряны. Вернуться к списку без сохранения?");

            if (!closeWithoutSaving)
            {
                e.Cancel = true;
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            Product product;

            if (!TryReadForm(out product))
            {
                return;
            }

            if (editedProduct != null)
            {
                bool confirmed = MessageService.Confirm(
                    this,
                    "Данные товара «" + editedProduct.Name + "» будут перезаписаны без возможности отмены. Сохранить изменения?");

                if (!confirmed)
                {
                    return;
                }

                product.ProductId = editedProduct.ProductId;
            }

            try
            {
                if (productRepository.IsArticleTaken(product.Article, product.ProductId))
                {
                    Fail("Товар с артикулом «" + product.Article + "» уже существует. Артикул должен быть уникальным.", ArticleTextBox);
                    return;
                }

                if (newPhotoSourcePath != null)
                {
                    product.PhotoFileName = ImageService.CopyToImagesDirectory(newPhotoSourcePath);
                }
                else
                {
                    product.PhotoFileName = currentPhotoFileName;
                }

                if (editedProduct == null)
                {
                    productRepository.AddProduct(product);
                }
                else
                {
                    productRepository.UpdateProduct(product);
                }
            }
            catch (Exception exception)
            {
                MessageService.ShowError(
                    this,
                    "Не удалось сохранить данные. Проверьте введённые значения и повторите попытку.\n\n" +
                    "Подробности: " + exception.Message);
                return;
            }

            IsSaved = true;
            MessageService.ShowInformation(this, "Данные о товаре успешно сохранены.");
            DialogResult = true;
        }

        /// <summary>Проверяет поля формы; при ошибке показывает понятное сообщение и ставит курсор в нужное поле.</summary>
        private bool TryReadForm(out Product product)
        {
            product = null;

            string article = ArticleTextBox.Text.Trim();

            if (article.Length == 0)
            {
                return Fail("Не заполнен артикул. Введите артикул товара, например A112T4.", ArticleTextBox);
            }

            string name = NameTextBox.Text.Trim();

            if (name.Length == 0)
            {
                return Fail("Не заполнено наименование товара.", NameTextBox);
            }

            if (CategoryComboBox.SelectedValue == null)
            {
                return Fail("Не выбрана категория товара. Выберите значение из списка.", CategoryComboBox);
            }

            if (ManufacturerComboBox.SelectedValue == null)
            {
                return Fail("Не выбран производитель. Выберите значение из списка.", ManufacturerComboBox);
            }

            if (SupplierComboBox.SelectedValue == null)
            {
                return Fail("Не выбран поставщик. Выберите значение из списка.", SupplierComboBox);
            }

            decimal price;
            string priceError = ValidatePrice(PriceTextBox.Text, out price);

            if (priceError != null)
            {
                return Fail(priceError, PriceTextBox);
            }

            if (UnitComboBox.SelectedValue == null)
            {
                return Fail("Не выбрана единица измерения. Выберите значение из списка.", UnitComboBox);
            }

            int discount;
            string discountError = ValidateWholeNumber(DiscountTextBox.Text, "Скидка", 100, out discount);

            if (discountError != null)
            {
                return Fail(discountError, DiscountTextBox);
            }

            int stock;
            string stockError = ValidateWholeNumber(StockTextBox.Text, "Количество на складе", int.MaxValue, out stock);

            if (stockError != null)
            {
                return Fail(stockError, StockTextBox);
            }

            product = new Product();
            product.Article = article;
            product.Name = name;
            product.CategoryId = (int)CategoryComboBox.SelectedValue;
            product.ManufacturerId = (int)ManufacturerComboBox.SelectedValue;
            product.SupplierId = (int)SupplierComboBox.SelectedValue;
            product.Price = price;
            product.UnitId = (int)UnitComboBox.SelectedValue;
            product.DiscountPercent = discount;
            product.StockQuantity = stock;
            product.Description = DescriptionTextBox.Text.Trim();

            return true;
        }

        /// <summary>Возвращает текст ошибки или null, если цена корректна.</summary>
        private static string ValidatePrice(string priceText, out decimal price)
        {
            price = 0;
            string text = priceText.Trim();

            if (text.Length == 0)
            {
                return "Не заполнена цена. Введите число, например 12500,50.";
            }

            if (text.StartsWith("-"))
            {
                return "Цена не может быть отрицательной. Введите значение 0 или больше.";
            }

            // Допускаем и запятую, и точку; не более двух знаков после разделителя
            if (!Regex.IsMatch(text, @"^\d+([.,]\d{1,2})?$"))
            {
                return "Цена указана неверно. Используйте только цифры и не более двух знаков после запятой, например 12500,50.";
            }

            string normalized = text.Replace(',', '.');

            if (!decimal.TryParse(normalized, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out price) || price > MaxPrice)
            {
                return "Цена слишком велика. Максимально допустимое значение — 99 999 999,99 руб.";
            }

            return null;
        }

        /// <summary>Проверка целого неотрицательного числа не больше maxValue; возвращает текст ошибки или null.</summary>
        private static string ValidateWholeNumber(string valueText, string fieldName, int maxValue, out int value)
        {
            value = 0;
            string text = valueText.Trim();

            if (text.Length == 0)
            {
                return "Не заполнено поле «" + fieldName + "». Введите целое число.";
            }

            if (text.StartsWith("-"))
            {
                return "Поле «" + fieldName + "» не может быть отрицательным. Введите значение 0 или больше.";
            }

            if (!Regex.IsMatch(text, @"^\d+$") || !int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value))
            {
                return "Поле «" + fieldName + "» должно быть целым числом (только цифры).";
            }

            if (value > maxValue)
            {
                if (maxValue == 100)
                {
                    return "Скидка не может быть больше 100%. Введите число от 0 до 100.";
                }

                return "Значение поля «" + fieldName + "» слишком велико.";
            }

            return null;
        }

        private bool Fail(string message, Control fieldToFocus)
        {
            MessageService.ShowWarning(this, message);
            fieldToFocus.Focus();
            return false;
        }
    }
}
