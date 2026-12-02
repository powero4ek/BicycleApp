using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using VeloDrive.Models;

namespace VeloDrive.Data
{
    public class ProductRepository
    {
        private const string SelectProductSql =
            @"SELECT p.product_id, p.product_article, p.product_name,
                     p.unit_id, u.unit_name, p.product_price,
                     p.supplier_id, s.supplier_name, p.manufacturer_id, m.manufacturer_name,
                     p.category_id, c.category_name,
                     p.discount_percent, p.stock_quantity, p.product_description, p.photo_file_name
              FROM product p
              JOIN unit u ON u.unit_id = p.unit_id
              JOIN supplier s ON s.supplier_id = p.supplier_id
              JOIN manufacturer m ON m.manufacturer_id = p.manufacturer_id
              JOIN category c ON c.category_id = p.category_id";

        public List<Product> GetProducts()
        {
            return ReadProducts(SelectProductSql + " ORDER BY p.product_id", null);
        }

        /// <summary>Возвращает товар из БД или null, если он не найден.</summary>
        public Product GetProductById(int productId)
        {
            List<Product> products = ReadProducts(SelectProductSql + " WHERE p.product_id = $id", productId);

            if (products.Count == 0)
            {
                return null;
            }

            return products[0];
        }

        public void AddProduct(Product product)
        {
            using (SqliteConnection connection = Db.OpenConnection())
            using (SqliteCommand command = connection.CreateCommand())
            {
                command.CommandText =
                    @"INSERT INTO product
                        (product_article, product_name, unit_id, product_price, supplier_id, manufacturer_id,
                         category_id, discount_percent, stock_quantity, product_description, photo_file_name)
                      VALUES
                        ($article, $name, $unitId, $price, $supplierId, $manufacturerId,
                         $categoryId, $discount, $stock, $description, $photo)";
                FillParameters(command, product);
                command.ExecuteNonQuery();
            }
        }

        public void UpdateProduct(Product product)
        {
            using (SqliteConnection connection = Db.OpenConnection())
            using (SqliteCommand command = connection.CreateCommand())
            {
                command.CommandText =
                    @"UPDATE product
                      SET product_article = $article, product_name = $name, unit_id = $unitId,
                          product_price = $price, supplier_id = $supplierId, manufacturer_id = $manufacturerId,
                          category_id = $categoryId, discount_percent = $discount, stock_quantity = $stock,
                          product_description = $description, photo_file_name = $photo
                      WHERE product_id = $productId";
                FillParameters(command, product);
                command.Parameters.AddWithValue("$productId", product.ProductId);

                int affectedRows = command.ExecuteNonQuery();

                if (affectedRows == 0)
                {
                    throw new InvalidOperationException("Редактируемый товар не найден в базе данных.");
                }
            }
        }

        public void DeleteProduct(int productId)
        {
            using (SqliteConnection connection = Db.OpenConnection())
            using (SqliteCommand command = connection.CreateCommand())
            {
                command.CommandText = "DELETE FROM product WHERE product_id = $id";
                command.Parameters.AddWithValue("$id", productId);
                command.ExecuteNonQuery();
            }
        }

        public bool IsProductInOrders(int productId)
        {
            using (SqliteConnection connection = Db.OpenConnection())
            using (SqliteCommand command = connection.CreateCommand())
            {
                command.CommandText = "SELECT COUNT(*) FROM order_item WHERE product_id = $id";
                command.Parameters.AddWithValue("$id", productId);
                return Convert.ToInt32(command.ExecuteScalar()) > 0;
            }
        }

        /// <summary>Есть ли другой товар с таким артикулом (excludedProductId — редактируемый товар, 0 для нового).</summary>
        public bool IsArticleTaken(string article, int excludedProductId)
        {
            using (SqliteConnection connection = Db.OpenConnection())
            using (SqliteCommand command = connection.CreateCommand())
            {
                command.CommandText =
                    "SELECT COUNT(*) FROM product WHERE product_article = $article AND product_id <> $id";
                command.Parameters.AddWithValue("$article", article);
                command.Parameters.AddWithValue("$id", excludedProductId);
                return Convert.ToInt32(command.ExecuteScalar()) > 0;
            }
        }

        private static List<Product> ReadProducts(string sql, int? productId)
        {
            List<Product> products = new List<Product>();

            using (SqliteConnection connection = Db.OpenConnection())
            using (SqliteCommand command = connection.CreateCommand())
            {
                command.CommandText = sql;

                if (productId.HasValue)
                {
                    command.Parameters.AddWithValue("$id", productId.Value);
                }

                using (SqliteDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        Product product = new Product();
                        product.ProductId = reader.GetInt32(0);
                        product.Article = reader.GetString(1);
                        product.Name = reader.GetString(2);
                        product.UnitId = reader.GetInt32(3);
                        product.UnitName = reader.GetString(4);
                        product.Price = (decimal)Math.Round(reader.GetDouble(5), 2);
                        product.SupplierId = reader.GetInt32(6);
                        product.SupplierName = reader.GetString(7);
                        product.ManufacturerId = reader.GetInt32(8);
                        product.ManufacturerName = reader.GetString(9);
                        product.CategoryId = reader.GetInt32(10);
                        product.CategoryName = reader.GetString(11);
                        product.DiscountPercent = reader.GetInt32(12);
                        product.StockQuantity = reader.GetInt32(13);

                        if (!reader.IsDBNull(14))
                        {
                            product.Description = reader.GetString(14);
                        }
                        else
                        {
                            product.Description = string.Empty;
                        }

                        if (!reader.IsDBNull(15))
                        {
                            product.PhotoFileName = reader.GetString(15);
                        }

                        products.Add(product);
                    }
                }
            }

            return products;
        }

        private static void FillParameters(SqliteCommand command, Product product)
        {
            object photoValue = DBNull.Value;

            if (!string.IsNullOrEmpty(product.PhotoFileName))
            {
                photoValue = product.PhotoFileName;
            }

            command.Parameters.AddWithValue("$article", product.Article);
            command.Parameters.AddWithValue("$name", product.Name);
            command.Parameters.AddWithValue("$unitId", product.UnitId);
            command.Parameters.AddWithValue("$price", (double)product.Price);
            command.Parameters.AddWithValue("$supplierId", product.SupplierId);
            command.Parameters.AddWithValue("$manufacturerId", product.ManufacturerId);
            command.Parameters.AddWithValue("$categoryId", product.CategoryId);
            command.Parameters.AddWithValue("$discount", product.DiscountPercent);
            command.Parameters.AddWithValue("$stock", product.StockQuantity);
            command.Parameters.AddWithValue("$description", product.Description ?? string.Empty);
            command.Parameters.AddWithValue("$photo", photoValue);
        }
    }
}
