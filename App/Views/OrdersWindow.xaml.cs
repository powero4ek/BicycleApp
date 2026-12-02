using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using VeloDrive.Data;
using VeloDrive.Models;
using VeloDrive.Services;

namespace VeloDrive.Views
{
    public partial class OrdersWindow : Window
    {
        private readonly OrderRepository orderRepository = new OrderRepository();
        private readonly ProductRepository productRepository = new ProductRepository();
        private readonly ReferenceRepository referenceRepository = new ReferenceRepository();

        public OrdersWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            if (SessionContext.IsAdministrator)
            {
                AddButton.Visibility = Visibility.Visible;
                HintTextBlock.Text = "Нажмите на карточку заказа, чтобы изменить его.";
            }
            else
            {
                HintTextBlock.Text = "Просмотр заказов.";
            }

            LoadOrders();
        }

        private void LoadOrders()
        {
            try
            {
                List<OrderInfo> orders = orderRepository.GetOrders();
                OrdersItemsControl.ItemsSource = orders;

                if (orders.Count == 0)
                {
                    EmptyTextBlock.Visibility = Visibility.Visible;
                }
                else
                {
                    EmptyTextBlock.Visibility = Visibility.Collapsed;
                }
            }
            catch (Exception exception)
            {
                MessageService.ShowError(
                    this,
                    "Не удалось загрузить список заказов из базы данных.\n\nПодробности: " + exception.Message);
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            OpenEditWindow(null);
        }

        private void OrderCard_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            // Редактировать заказы может только администратор; клик по кнопке «Удалить» карточку не открывает
            if (!SessionContext.IsAdministrator || UiHelper.IsInsideButton(e.OriginalSource as DependencyObject))
            {
                return;
            }

            FrameworkElement card = sender as FrameworkElement;
            OrderInfo order = card == null ? null : card.DataContext as OrderInfo;

            if (order != null)
            {
                OpenEditWindow(order);
            }
        }

        private void OpenEditWindow(OrderInfo listOrder)
        {
            OrderInfo orderToEdit = null;

            if (listOrder != null)
            {
                try
                {
                    // Данные для редактирования берём из БД заново, а не из списка на экране
                    orderToEdit = orderRepository.GetOrderById(listOrder.OrderId);
                }
                catch (Exception exception)
                {
                    MessageService.ShowError(
                        this,
                        "Не удалось загрузить данные заказа из базы данных. Повторите попытку.\n\n" +
                        "Подробности: " + exception.Message);
                    return;
                }

                if (orderToEdit == null)
                {
                    MessageService.ShowWarning(
                        this,
                        "Выбранный заказ больше не существует в базе данных. Список заказов будет обновлён.");
                    LoadOrders();
                    return;
                }
            }

            OrderEditWindow editWindow = new OrderEditWindow(orderRepository, referenceRepository, productRepository, orderToEdit);
            editWindow.Owner = this;
            editWindow.ShowDialog();

            if (editWindow.IsSaved)
            {
                LoadOrders();
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            FrameworkElement button = sender as FrameworkElement;
            OrderInfo order = button == null ? null : button.DataContext as OrderInfo;

            if (order == null || !SessionContext.IsAdministrator)
            {
                return;
            }

            bool confirmed = MessageService.Confirm(
                this,
                "Заказ № " + order.OrderId + " будет удалён без возможности восстановления. Продолжить?");

            if (!confirmed)
            {
                return;
            }

            try
            {
                orderRepository.DeleteOrder(order.OrderId);
            }
            catch (Exception exception)
            {
                MessageService.ShowError(
                    this,
                    "Не удалось удалить заказ. Повторите попытку.\n\nПодробности: " + exception.Message);
                return;
            }

            LoadOrders();
        }
    }
}
