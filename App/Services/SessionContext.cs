using VeloDrive.Models;

namespace VeloDrive.Services
{
    /// <summary>Текущий пользователь приложения (гость, если вход не выполнялся).</summary>
    public static class SessionContext
    {
        public static UserAccount CurrentUser { get; private set; }

        public static UserRole Role
        {
            get { return CurrentUser == null ? UserRole.Guest : CurrentUser.Role; }
        }

        public static bool IsAdministrator => Role == UserRole.Administrator;

        /// <summary>Фильтрация, сортировка и поиск товаров, просмотр заказов — менеджер и администратор.</summary>
        public static bool CanUseProductTools => Role == UserRole.Manager || Role == UserRole.Administrator;

        public static bool CanViewOrders => Role == UserRole.Manager || Role == UserRole.Administrator;

        public static string DisplayName
        {
            get
            {
                if (CurrentUser == null)
                {
                    return "Гость";
                }

                return CurrentUser.FullName + " (" + CurrentUser.RoleName + ")";
            }
        }

        public static void SignIn(UserAccount user)
        {
            CurrentUser = user;
        }

        public static void SignOut()
        {
            CurrentUser = null;
        }
    }
}
