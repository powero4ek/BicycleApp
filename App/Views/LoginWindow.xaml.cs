using System;
using System.Windows;
using VeloDrive.Data;
using VeloDrive.Models;
using VeloDrive.Services;

namespace VeloDrive.Views
{
    public partial class LoginWindow : Window
    {
        private readonly UserRepository userRepository = new UserRepository();

        public LoginWindow()
        {
            InitializeComponent();
            SessionContext.SignOut();
            LoginTextBox.Focus();
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string login = LoginTextBox.Text.Trim();
            string password = PasswordBox.Password;

            if (login.Length == 0)
            {
                MessageService.ShowWarning(this, "Введите логин.");
                LoginTextBox.Focus();
                return;
            }

            if (password.Length == 0)
            {
                MessageService.ShowWarning(this, "Введите пароль.");
                PasswordBox.Focus();
                return;
            }

            UserAccount user;

            try
            {
                user = userRepository.FindByLogin(login);
            }
            catch (Exception exception)
            {
                MessageService.ShowError(
                    this,
                    "Не удалось обратиться к базе данных. Убедитесь, что файл Data\\VeloDrive.db находится рядом с программой.\n\n" +
                    "Подробности: " + exception.Message);
                return;
            }

            // Сообщение одинаковое для неверного логина и неверного пароля — так не раскрывается, какие логины существуют
            if (user == null || !PasswordHasher.Verify(password, user.PasswordSalt, user.PasswordHash))
            {
                MessageService.ShowError(this, "Неверный логин или пароль. Проверьте введённые данные и повторите попытку.");
                PasswordBox.Clear();
                PasswordBox.Focus();
                return;
            }

            SessionContext.SignIn(user);
            OpenProductsWindow();
        }

        private void GuestButton_Click(object sender, RoutedEventArgs e)
        {
            SessionContext.SignOut();
            OpenProductsWindow();
        }

        private void OpenProductsWindow()
        {
            ProductsWindow productsWindow = new ProductsWindow();
            productsWindow.Show();
            Close();
        }
    }
}
