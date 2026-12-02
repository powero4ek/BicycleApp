using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using VeloDrive.Data;
using VeloDrive.Models;
using VeloDrive.Services;

namespace VeloDrive.Views
{
    public partial class ProductsWindow : Window
    {
        private readonly ProductRepository productRepository = new ProductRepository();
        private readonly ReferenceRepository referenceRepository = new ReferenceRepository();
        private List<Product> allProducts = new List<Product>();
        private bool isReady;

        public ProductsWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            ConfigureForRole();
            LoadSuppliers();
            isReady = true;
            LoadProducts();
        }

        private void ConfigureForRole()
        {
            UserTextBlock.Text = SessionContext.DisplayName;
            ToolsPanel.Visibility = ToVisibility(SessionContext.CanUseProductTools);
            OrdersButton.Visibility = ToVisibility(SessionContext.CanViewOrders);
            AddButton.Visibility = ToVisibility(SessionContext.IsAdministrator);
            AdminHintTextBlock.Visibility = ToVisibility(SessionContext.IsAdministrator);
        }

        private void LoadSuppliers()
        {
            if (!SessionContext.CanUseProductTools)
            {
                return;
            }

            try
            {
                List<ReferenceItem> suppliers = referenceRepository.GetSuppliers();

                ReferenceItem allSuppliers = new ReferenceItem();
                allSuppliers.Id = 0;
                allSuppliers.Name = "Все поставщики";
                suppliers.Insert(0, allSuppliers);

                SupplierComboBox.ItemsSource = suppliers;
                SupplierComboBox.SelectedIndex = 0;
            }
            catch (Exception exception)
            {
                MessageService.ShowError(
                    this,
                    "Не удалось загрузить список поставщиков для фильтра.\n\nПодробности: " + exception.Message);
            }
        }

        private void LoadProducts()
        {
            try
            {
                allProducts = productRepository.GetProducts();
            }
            catch (Exception exception)
            {
                MessageService.ShowError(
                    this,
                    "Не удалось загрузить список товаров из базы данных. " +
                    "Убедитесь, что файл Data\\VeloDrive.db находится рядом с программой, и перезапустите приложение.\n\n" +
                    "Подробности: " + exception.Message);
                return;
            }

            ApplyView();
        }

        /// <summary>Применяет поиск, фильтр и сортировку (только для менеджера и администратора).</summary>
        private void ApplyView()
        {
            if (!isReady)
            {
                return;
            }

            IEnumerable<Product> query = allProducts;

            if (SessionContext.CanUseProductTools)
            {
                string searchText = SearchTextBox.Text.Trim();

                if (searchText.Length > 0)
                {
                    query = query.Where(product => MatchesSearch(product, searchText));
                }

                int supplierId = 0;

                if (SupplierComboBox.SelectedValue is int)
                {
                    supplierId = (int)SupplierComboBox.SelectedValue;
                }

                if (supplierId != 0)
                {
                    query = query.Where(product => product.SupplierId == supplierId);
                }

                if (SortComboBox.SelectedIndex == 1)
                {
                    query = query.OrderBy(product => product.StockQuantity);
                }
                else if (SortComboBox.SelectedIndex == 2)
                {
                    query = query.OrderByDescending(product => product.StockQuantity);
                }
            }

            List<Product> shownProducts = query.ToList();
            ProductsItemsControl.ItemsSource = shownProducts;
            EmptyTextBlock.Visibility = ToVisibility(shownProducts.Count == 0);
            CountTextBlock.Text = "Показано: " + shownProducts.Count + " из " + allProducts.Count;
        }

        private static bool MatchesSearch(Product product, string searchText)
        {
            string[] fields =
            {
                product.Article,
                product.Name,
                product.CategoryName,
                product.ManufacturerName,
                product.SupplierName,
                product.Description
            };

            foreach (string field in fields)
            {
                if (field != null && field.IndexOf(searchText, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyView();
        }

        private void FilterOrSort_Changed(object sender, SelectionChangedEventArgs e)
        {
            ApplyView();
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            OpenEditWindow(null);
        }

        private void ProductCard_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            // Редактировать товары может только администратор; клик по кнопке «Удалить» карточку не открывает
            if (!SessionContext.IsAdministrator || UiHelper.IsInsideButton(e.OriginalSource as DependencyObject))
            {
                return;
            }

            FrameworkElement card = sender as FrameworkElement;
            Product product = card == null ? null : card.DataContext as Product;

            if (product != null)
            {
                OpenEditWindow(product);
            }
        }

        private void OpenEditWindow(Product listProduct)
        {
            Product productToEdit = null;

            if (listProduct != null)
            {
                try
                {
                    // Данные для редактирования берём из БД заново, а не из списка на экране
                    productToEdit = productRepository.GetProductById(listProduct.ProductId);
                }
                catch (Exception exception)
                {
                    MessageService.ShowError(
                        this,
                        "Не удалось загрузить данные товара из базы данных. Повторите попытку.\n\n" +
                        "Подробности: " + exception.Message);
                    return;
                }

                if (productToEdit == null)
                {
                    MessageService.ShowWarning(
                        this,
                        "Выбранный товар больше не существует в базе данных. Список товаров будет обновлён.");
                    LoadProducts();
                    return;
                }
            }

            ProductEditWindow editWindow = new ProductEditWindow(productRepository, referenceRepository, productToEdit);
            editWindow.Owner = this;
            editWindow.ShowDialog();

            if (editWindow.IsSaved)
            {
                LoadProducts();
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            FrameworkElement button = sender as FrameworkElement;
            Product product = button == null ? null : button.DataContext as Product;

            if (product == null || !SessionContext.IsAdministrator)
            {
                return;
            }

            try
            {
                if (productRepository.IsProductInOrders(product.ProductId))
                {
                    MessageService.ShowWarning(
                        this,
                        "Товар «" + product.Name + "» нельзя удалить: он входит в состав заказов. " +
                        "Сначала удалите или измените эти заказы.");
                    return;
                }

                bool confirmed = MessageService.Confirm(
                    this,
                    "Товар «" + product.Name + "» будет удалён без возможности восстановления. Продолжить?");

                if (!confirmed)
                {
                    return;
                }

                productRepository.DeleteProduct(product.ProductId);
            }
            catch (Exception exception)
            {
                MessageService.ShowError(
                    this,
                    "Не удалось удалить товар. Повторите попытку.\n\nПодробности: " + exception.Message);
                return;
            }

            LoadProducts();
        }

        private void OrdersButton_Click(object sender, RoutedEventArgs e)
        {
            OrdersWindow ordersWindow = new OrdersWindow();
            ordersWindow.Owner = this;
            ordersWindow.ShowDialog();
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            SessionContext.SignOut();

            LoginWindow loginWindow = new LoginWindow();
            loginWindow.Show();
            Close();
        }

        private static Visibility ToVisibility(bool isVisible)
        {
            return isVisible ? Visibility.Visible : Visibility.Collapsed;
        }
    }
}
