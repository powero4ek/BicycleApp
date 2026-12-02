using Microsoft.Data.Sqlite;
using VeloDrive.Models;

namespace VeloDrive.Data
{
    public class UserRepository
    {
        private const string AdministratorRole = "Администратор";
        private const string ManagerRole = "Менеджер";

        /// <summary>Возвращает пользователя с данным логином или null, если такого нет.</summary>
        public UserAccount FindByLogin(string login)
        {
            using (SqliteConnection connection = Db.OpenConnection())
            using (SqliteCommand command = connection.CreateCommand())
            {
                command.CommandText =
                    @"SELECT u.user_id, u.full_name, r.role_name, u.password_salt, u.password_hash
                      FROM app_user u
                      JOIN role r ON r.role_id = u.role_id
                      WHERE u.login = $login";
                command.Parameters.AddWithValue("$login", login);

                using (SqliteDataReader reader = command.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        return null;
                    }

                    UserAccount user = new UserAccount();
                    user.UserId = reader.GetInt32(0);
                    user.FullName = reader.GetString(1);
                    user.RoleName = reader.GetString(2);
                    user.PasswordSalt = reader.GetString(3);
                    user.PasswordHash = reader.GetString(4);
                    user.Role = ParseRole(user.RoleName);
                    return user;
                }
            }
        }

        private static UserRole ParseRole(string roleName)
        {
            if (roleName == AdministratorRole)
            {
                return UserRole.Administrator;
            }

            if (roleName == ManagerRole)
            {
                return UserRole.Manager;
            }

            return UserRole.Client;
        }
    }
}
