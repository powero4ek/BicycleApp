using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using VeloDrive.Models;

namespace VeloDrive.Data
{
    /// <summary>Справочники для выпадающих списков.</summary>
    public class ReferenceRepository
    {
        public List<ReferenceItem> GetCategories()
        {
            return Read("SELECT category_id, category_name FROM category ORDER BY category_name");
        }

        public List<ReferenceItem> GetManufacturers()
        {
            return Read("SELECT manufacturer_id, manufacturer_name FROM manufacturer ORDER BY manufacturer_name");
        }

        public List<ReferenceItem> GetSuppliers()
        {
            return Read("SELECT supplier_id, supplier_name FROM supplier ORDER BY supplier_name");
        }

        public List<ReferenceItem> GetUnits()
        {
            return Read("SELECT unit_id, unit_name FROM unit ORDER BY unit_name");
        }

        public List<ReferenceItem> GetOrderStatuses()
        {
            return Read("SELECT order_status_id, order_status_name FROM order_status ORDER BY order_status_id");
        }

        public List<ReferenceItem> GetPickupPoints()
        {
            return Read("SELECT pickup_point_id, pickup_point_address FROM pickup_point ORDER BY pickup_point_id");
        }

        public List<ReferenceItem> GetUsers()
        {
            return Read("SELECT user_id, full_name FROM app_user ORDER BY full_name");
        }

        private static List<ReferenceItem> Read(string sql)
        {
            List<ReferenceItem> items = new List<ReferenceItem>();

            using (SqliteConnection connection = Db.OpenConnection())
            using (SqliteCommand command = connection.CreateCommand())
            {
                command.CommandText = sql;

                using (SqliteDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        ReferenceItem item = new ReferenceItem();
                        item.Id = reader.GetInt32(0);
                        item.Name = reader.GetString(1);
                        items.Add(item);
                    }
                }
            }

            return items;
        }
    }
}
