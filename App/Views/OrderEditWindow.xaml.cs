using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using VeloDrive.Data;
using VeloDrive.Models;
using VeloDrive.Services;

namespace VeloDrive.Views
{
    public partial class OrderEditWindow : Window
    {
        private readonly OrderRepository orderRepository;
        private readonly OrderInfo editedOrder;
        private readonly ObservableCollection<OrderItemRow> items = new ObservableCollection<OrderItemRow>();
        private readonly Dictionary<int, Product> productsById = new Dictionary<int, Product>();
        private bool hasUnsavedChanges;

        /// <summary>true, если данные были сохранены в базу (окно заказов обновит список).</summary>
        public bool IsSaved { get; private set; }

        /// <param name="order">Редактируемый заказ; null — режим добавления нового заказа.</param>
        public OrderEditWindow(
            OrderRepository orderRepository,
            ReferenceRepository referenceRepository,
            ProductRepository productRepository,
            OrderInfo order)
        {
            InitializeComponent();

            this.orderRepository = orderRepository;
            editedOrder = order;
            ItemsDataGrid.ItemsSource = items;

            LoadReferences(referenceRepository, productRepository);

            if (order == null)
            {
                Title = "ВелосипедДрайв — Добавление заказа";
                HeaderTextBlock.Text = "Добавление заказа";
                OrderDatePicker.SelectedDate = DateTime.Today;
                DeliveryDatePicker.SelectedDate = DateTime.Today.AddDays(7);
                StatusComboBox.SelectedIndex = 0;
            }
            else
            {
                Title = "ВелосипедДрайв — Редактирование заказа";
                HeaderTextBlock.Text = "Редактирование заказа № " + order.OrderId;
                FillForm(order);
            }

            // Заполнение полей программно не считается изменением со стороны пользователя
            hasUnsavedChanges = false;
        }

        private void LoadReferences(ReferenceRepository referenceRepository, ProductRepository productRepository)
        {
            try
            {
                ClientComboBox.ItemsSource = referenceRepository.GetUsers();
                StatusComboBox.ItemsSource = referenceRepository.GetOrderStatuses();
                PickupComboBox.ItemsSource = referenceRepository.GetPickupPoints();

                List<ReferenceItem> productItems = new List<ReferenceItem>();

                foreach (Product product in productRepository.GetProducts())
                {
                    productsById[product.ProductId] = product;

                    ReferenceItem item = new ReferenceItem();
                    item.Id = product.ProductId;
                    item.Name = product.Article + " — " + product.Name;
                    productItems.Add(item);
                }

                ProductComboBox.ItemsSource = productItems;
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

        private void FillForm(OrderInfo order)
        {
            ClientComboBox.SelectedValue = order.UserId;
            StatusComboBox.SelectedValue = order.StatusId;
            PickupComboBox.SelectedValue = order.PickupPointId;
            CodeTextBox.Text = order.ReceiveCode;
            OrderDatePicker.SelectedDate = order.OrderDate;
            DeliveryDatePicker.SelectedDate = order.DeliveryDate;

            foreach (OrderItemRow item in order.Items)
            {
                items.Add(item);
            }
        }

        private void AddItemButton_Click(object sender, RoutedEventArgs e)
        {
            if (ProductComboBox.SelectedValue == null)
            {
                MessageService.ShowWarning(this, "Выберите товар из списка, чтобы добавить его в заказ.");
                ProductComboBox.Focus();
                return;
            }

            int quantity;
            string quantityText = QuantityTextBox.Text.Trim();

            if (!Regex.IsMatch(quantityText, @"^\d+$")
                || !int.TryParse(quantityText, NumberStyles.None, CultureInfo.InvariantCulture, out quantity)
                || quantity <= 0)
            {
                MessageService.ShowWarning(this, "Количество должно быть целым числом больше нуля.");
                QuantityTextBox.Focus();
                return;
            }

            int productId = (int)ProductComboBox.SelectedValue;
            OrderItemRow existingItem = null;

            foreach (OrderItemRow item in items)
            {
                if (item.ProductId == productId)
                {
                    existingItem = item;
                }
            }

            if (existingItem != null)
            {
                // Один и тот же товар в заказе не дублируется: количество суммируется
                long total = (long)existingItem.Quantity + quantity;

                if (total > 100000)
                {
                    MessageService.ShowWarning(this, "Суммарное количество одного товара в заказе не может превышать 100 000.");
                    return;
                }

                existingItem.Quantity = (int)total;
                ItemsDataGrid.Items.Refresh();
            }
            else
            {
                Product product = productsById[productId];

                OrderItemRow newItem = new OrderItemRow();
                newItem.ProductId = productId;
                newItem.Article = product.Article;
                newItem.ProductName = product.Name;
                newItem.Quantity = quantity;
                items.Add(newItem);
            }

            hasUnsavedChanges = true;
            QuantityTextBox.Text = "1";
        }

        private void RemoveItemButton_Click(object sender, RoutedEventArgs e)
        {
            OrderItemRow selectedItem = ItemsDataGrid.SelectedItem as OrderItemRow;

            if (selectedItem == null)
            {
                MessageService.ShowWarning(this, "Выберите в таблице позицию, которую нужно удалить из заказа.");
                return;
            }

            items.Remove(selectedItem);
            hasUnsavedChanges = true;
        }

        private void TextField_TextChanged(object sender, TextChangedEventArgs e)
        {
            hasUnsavedChanges = true;
        }

        private void ComboField_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            hasUnsavedChanges = true;
        }

        private void DateField_Changed(object sender, SelectionChangedEventArgs e)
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
            OrderInfo order;

            if (!TryReadForm(out order))
            {
                return;
            }

            if (editedOrder != null)
            {
                bool confirmed = MessageService.Confirm(
                    this,
                    "Данные заказа № " + editedOrder.OrderId + " будут перезаписаны без возможности отмены. Сохранить изменения?");

                if (!confirmed)
                {
                    return;
                }

                order.OrderId = editedOrder.OrderId;
            }

            try
            {
                if (editedOrder == null)
                {
                    orderRepository.AddOrder(order);
                }
                else
                {
                    orderRepository.UpdateOrder(order);
                }
            }
            catch (Exception exception)
            {
                MessageService.ShowError(
                    this,
                    "Не удалось сохранить заказ. Проверьте введённые значения и повторите попытку.\n\n" +
                    "Подробности: " + exception.Message);
                return;
            }

            IsSaved = true;
            MessageService.ShowInformation(this, "Данные о заказе успешно сохранены.");
            DialogResult = true;
        }

        /// <summary>Проверяет поля формы; при ошибке показывает понятное сообщение и ставит курсор в нужное поле.</summary>
        private bool TryReadForm(out OrderInfo order)
        {
            order = null;

            if (ClientComboBox.SelectedValue == null)
            {
                return Fail("Не выбран клиент. Выберите значение из списка.", ClientComboBox);
            }

            if (StatusComboBox.SelectedValue == null)
            {
                return Fail("Не выбран статус заказа. Выберите значение из списка.", StatusComboBox);
            }

            string code = CodeTextBox.Text.Trim();

            if (code.Length == 0)
            {
                return Fail("Не заполнен код для получения. Введите код — только цифры, например 901.", CodeTextBox);
            }

            if (!Regex.IsMatch(code, @"^\d+$"))
            {
                return Fail("Код для получения должен состоять только из цифр.", CodeTextBox);
            }

            if (PickupComboBox.SelectedValue == null)
            {
                return Fail("Не выбран адрес пункта выдачи. Выберите значение из списка.", PickupComboBox);
            }

            DateTime? orderDate = OrderDatePicker.SelectedDate;

            if (!orderDate.HasValue)
            {
                return Fail("Не указана дата заказа. Выберите дату в календаре.", OrderDatePicker);
            }

            DateTime? deliveryDate = DeliveryDatePicker.SelectedDate;

            if (!deliveryDate.HasValue)
            {
                return Fail("Не указана дата доставки. Выберите дату в календаре.", DeliveryDatePicker);
            }

            if (deliveryDate.Value.Date < orderDate.Value.Date)
            {
                return Fail("Дата доставки не может быть раньше даты заказа.", DeliveryDatePicker);
            }

            if (items.Count == 0)
            {
                return Fail("В заказе нет ни одной позиции. Добавьте хотя бы один товар.", ProductComboBox);
            }

            order = new OrderInfo();
            order.UserId = (int)ClientComboBox.SelectedValue;
            order.StatusId = (int)StatusComboBox.SelectedValue;
            order.PickupPointId = (int)PickupComboBox.SelectedValue;
            order.ReceiveCode = code;
            order.OrderDate = orderDate.Value.Date;
            order.DeliveryDate = deliveryDate.Value.Date;
            order.Items = new List<OrderItemRow>(items);

            return true;
        }

        private bool Fail(string message, Control fieldToFocus)
        {
            MessageService.ShowWarning(this, message);
            fieldToFocus.Focus();
            return false;
        }
    }
}
