using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Data.Sqlite;
using VeloDrive.Models;

namespace VeloDrive.Data
{
    public class OrderRepository
    {
        private const string DateFormat = "yyyy-MM-dd";

        private const string SelectOrderSql =
            @"SELECT o.order_id, o.order_date, o.delivery_date, o.pickup_point_id, pp.pickup_point_address,
                     o.user_id, u.full_name, o.receive_code, o.order_status_id, st.order_status_name
              FROM customer_order o
              JOIN pickup_point pp ON pp.pickup_point_id = o.pickup_point_id
              JOIN app_user u ON u.user_id = o.user_id
              JOIN order_status st ON st.order_status_id = o.order_status_id";

        public List<OrderInfo> GetOrders()
        {
            return ReadOrders(SelectOrderSql + " ORDER BY o.order_id", null);
        }

        /// <summary>Возвращает заказ из БД или null, если он не найден.</summary>
        public OrderInfo GetOrderById(int orderId)
        {
            List<OrderInfo> orders = ReadOrders(SelectOrderSql + " WHERE o.order_id = $id", orderId);

            if (orders.Count == 0)
            {
                return null;
            }

            return orders[0];
        }

        /// <summary>Добавляет заказ вместе с позициями в одной транзакции.</summary>
        public void AddOrder(OrderInfo order)
        {
            using (SqliteConnection connection = Db.OpenConnection())
            using (SqliteTransaction transaction = connection.BeginTransaction())
            {
                int newOrderId;

                using (SqliteCommand command = connection.CreateCommand())
                {
                    command.Transaction = transaction;
                    command.CommandText =
                        @"INSERT INTO customer_order
                            (order_date, delivery_date, pickup_point_id, user_id, receive_code, order_status_id)
                          VALUES
                            ($orderDate, $deliveryDate, $pickupPointId, $userId, $receiveCode, $statusId)";
                    FillOrderParameters(command, order);
                    command.ExecuteNonQuery();
                }

                using (SqliteCommand command = connection.CreateCommand())
                {
                    command.Transaction = transaction;
                    command.CommandText = "SELECT last_insert_rowid()";
                    newOrderId = Convert.ToInt32(command.ExecuteScalar());
                }

                InsertItems(connection, transaction, newOrderId, order.Items);
                transaction.Commit();
            }
        }

        /// <summary>Обновляет заказ и полностью заменяет его позиции в одной транзакции.</summary>
        public void UpdateOrder(OrderInfo order)
        {
            using (SqliteConnection connection = Db.OpenConnection())
            using (SqliteTransaction transaction = connection.BeginTransaction())
            {
                using (SqliteCommand command = connection.CreateCommand())
                {
                    command.Transaction = transaction;
                    command.CommandText =
                        @"UPDATE customer_order
                          SET order_date = $orderDate, delivery_date = $deliveryDate, pickup_point_id = $pickupPointId,
                              user_id = $userId, receive_code = $receiveCode, order_status_id = $statusId
                          WHERE order_id = $orderId";
                    FillOrderParameters(command, order);
                    command.Parameters.AddWithValue("$orderId", order.OrderId);

                    if (command.ExecuteNonQuery() == 0)
                    {
                        throw new InvalidOperationException("Редактируемый заказ не найден в базе данных.");
                    }
                }

                using (SqliteCommand command = connection.CreateCommand())
                {
                    command.Transaction = transaction;
                    command.CommandText = "DELETE FROM order_item WHERE order_id = $orderId";
                    command.Parameters.AddWithValue("$orderId", order.OrderId);
                    command.ExecuteNonQuery();
                }

                InsertItems(connection, transaction, order.OrderId, order.Items);
                transaction.Commit();
            }
        }

        public void DeleteOrder(int orderId)
        {
            // Позиции заказа удаляются каскадно (ON DELETE CASCADE)
            using (SqliteConnection connection = Db.OpenConnection())
            using (SqliteCommand command = connection.CreateCommand())
            {
                command.CommandText = "DELETE FROM customer_order WHERE order_id = $id";
                command.Parameters.AddWithValue("$id", orderId);
                command.ExecuteNonQuery();
            }
        }

        private static void InsertItems(
            SqliteConnection connection,
            SqliteTransaction transaction,
            int orderId,
            List<OrderItemRow> items)
        {
            foreach (OrderItemRow item in items)
            {
                using (SqliteCommand command = connection.CreateCommand())
                {
                    command.Transaction = transaction;
                    command.CommandText =
                        "INSERT INTO order_item (order_id, product_id, quantity) VALUES ($orderId, $productId, $quantity)";
                    command.Parameters.AddWithValue("$orderId", orderId);
                    command.Parameters.AddWithValue("$productId", item.ProductId);
                    command.Parameters.AddWithValue("$quantity", item.Quantity);
                    command.ExecuteNonQuery();
                }
            }
        }

        private static void FillOrderParameters(SqliteCommand command, OrderInfo order)
        {
            command.Parameters.AddWithValue("$orderDate", order.OrderDate.ToString(DateFormat, CultureInfo.InvariantCulture));
            command.Parameters.AddWithValue("$deliveryDate", order.DeliveryDate.ToString(DateFormat, CultureInfo.InvariantCulture));
            command.Parameters.AddWithValue("$pickupPointId", order.PickupPointId);
            command.Parameters.AddWithValue("$userId", order.UserId);
            command.Parameters.AddWithValue("$receiveCode", order.ReceiveCode);
            command.Parameters.AddWithValue("$statusId", order.StatusId);
        }

        private static List<OrderInfo> ReadOrders(string sql, int? orderId)
        {
            List<OrderInfo> orders = new List<OrderInfo>();

            using (SqliteConnection connection = Db.OpenConnection())
            {
                using (SqliteCommand command = connection.CreateCommand())
                {
                    command.CommandText = sql;

                    if (orderId.HasValue)
                    {
                        command.Parameters.AddWithValue("$id", orderId.Value);
                    }

                    using (SqliteDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            OrderInfo order = new OrderInfo();
                            order.OrderId = reader.GetInt32(0);
                            order.OrderDate = ParseDate(reader.GetString(1));
                            order.DeliveryDate = ParseDate(reader.GetString(2));
                            order.PickupPointId = reader.GetInt32(3);
                            order.PickupPointAddress = reader.GetString(4);
                            order.UserId = reader.GetInt32(5);
                            order.ClientName = reader.GetString(6);
                            order.ReceiveCode = reader.GetString(7);
                            order.StatusId = reader.GetInt32(8);
                            order.StatusName = reader.GetString(9);
                            orders.Add(order);
                        }
                    }
                }

                LoadItems(connection, orders);
            }

            return orders;
        }

        private static void LoadItems(SqliteConnection connection, List<OrderInfo> orders)
        {
            Dictionary<int, OrderInfo> ordersById = new Dictionary<int, OrderInfo>();

            foreach (OrderInfo order in orders)
            {
                ordersById[order.OrderId] = order;
            }

            using (SqliteCommand command = connection.CreateCommand())
            {
                command.CommandText =
                    @"SELECT i.order_id, i.product_id, p.product_article, p.product_name, i.quantity
                      FROM order_item i
                      JOIN product p ON p.product_id = i.product_id
                      ORDER BY i.order_id, p.product_article";

                using (SqliteDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        OrderInfo order;

                        if (!ordersById.TryGetValue(reader.GetInt32(0), out order))
                        {
                            continue;
                        }

                        OrderItemRow item = new OrderItemRow();
                        item.ProductId = reader.GetInt32(1);
                        item.Article = reader.GetString(2);
                        item.ProductName = reader.GetString(3);
                        item.Quantity = reader.GetInt32(4);
                        order.Items.Add(item);
                    }
                }
            }
        }

        private static DateTime ParseDate(string text)
        {
            return DateTime.ParseExact(text, DateFormat, CultureInfo.InvariantCulture);
        }
    }
}
