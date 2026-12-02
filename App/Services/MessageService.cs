using System.Windows;

namespace VeloDrive.Services
{
    /// <summary>Окна сообщений с соответствующими заголовками и пиктограммами.</summary>
    public static class MessageService
    {
        public static void ShowError(Window owner, string message)
        {
            MessageBox.Show(owner, message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        public static void ShowWarning(Window owner, string message)
        {
            MessageBox.Show(owner, message, "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        public static void ShowInformation(Window owner, string message)
        {
            MessageBox.Show(owner, message, "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        public static bool Confirm(Window owner, string message)
        {
            MessageBoxResult result = MessageBox.Show(
                owner,
                message,
                "Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            return result == MessageBoxResult.Yes;
        }
    }
}
