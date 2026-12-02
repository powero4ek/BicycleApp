using System.Windows;
using System.Windows.Markup;
using System.Windows.Threading;

namespace VeloDrive
{
    public partial class App : Application
    {
        public App()
        {
            // Русская локаль для всех элементов: даты и числа в привычном формате
            FrameworkElement.LanguageProperty.OverrideMetadata(
                typeof(FrameworkElement),
                new FrameworkPropertyMetadata(XmlLanguage.GetLanguage("ru-RU")));

            DispatcherUnhandledException += OnDispatcherUnhandledException;
        }

        // Последняя линия защиты: непредвиденная ошибка не должна приводить к аварийному завершению
        private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            MessageBox.Show(
                "В приложении произошла непредвиденная ошибка. Повторите действие. " +
                "Если ошибка повторяется, перезапустите приложение.\n\nПодробности: " + e.Exception.Message,
                "Ошибка",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            e.Handled = true;
        }
    }
}
