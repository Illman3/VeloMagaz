
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Data.Entity;

namespace VeloMagaz.Pages
{
    public partial class LoginPage : Page
    {
        public LoginPage()
        {
            InitializeComponent();
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string login = LoginTextBox.Text.Trim();
            string password = PasswordBox.Password;

            if (string.IsNullOrWhiteSpace(login) ||
                string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show(
                    "Введите логин и пароль.",
                    "Предупреждение",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            try
            {
                using (VeloDriveEntities context = Core.context)
                {
                    Users user = context.Users
                        .Include("Roles")
                        .FirstOrDefault(u => u.Login == login);

                    if (user == null || !string.Equals(user.Password.Trim(), password.Trim(), StringComparison.Ordinal))
                    {
                        MessageBox.Show(
                            "Неверный логин или пароль.",
                            "Ошибка авторизации",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);

                        return;
                    }

                    NavigationService.Navigate(
                        new ProductsPage(user.FullName, user.Roles.RoleName));
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Ошибка авторизации",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void GuestButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(
                new ProductsPage("Гость", "Гость"));
        }
    }
}
