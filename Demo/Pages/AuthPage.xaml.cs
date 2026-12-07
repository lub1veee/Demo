using Demo.Models;
using Demo.Services;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;

namespace Demo.Pages
{
    public partial class AuthPage : Page
    {
        private readonly MaterialsContext _context;
        public AuthPage()
        {
            InitializeComponent();
            Loaded += AuthPage_Loaded;
            _context = App.Context;
        }
        private void AuthPage_Loaded(object sender, RoutedEventArgs e)
        {
            while (NavigationService.CanGoBack)
            {
                NavigationService.RemoveBackEntry();
            }
        }

        private void LogInClick(object sender, RoutedEventArgs e)
        {
            string loginUser = LoginTextBox.Text.Trim();
            string passwordUser = PasswordInput.Password;

            if (loginUser == "" || passwordUser == "")
            {
                MessageBox.Show(
                    "Введите логин и пароль либо нажмите «Войти как гость».",
                    "Не заполнены поля", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var user = _context.Users
                    .AsNoTracking()
                    .FirstOrDefault(u => u.Login == loginUser);

                if (user == null)
                {
                    MessageBox.Show(
                        "Пользователь с таким логином не найден. Проверьте логин и повторите ввод.",
                        "Ошибка авторизации", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (passwordUser != user.Password)
                {
                    MessageBox.Show(
                        "Неверный пароль. Проверьте раскладку клавиатуры и повторите ввод.",
                        "Ошибка авторизации", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                Session.CurrentUser = user;
                NavigationService.Navigate(new CatalogPage());
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка авторизации: {ex}");
                MessageBox.Show(
                    "Не удалось подключиться к базе данных. Убедитесь, что SQL Server запущен.\n\n"
                    + ex.Message,
                    "Ошибка подключения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private void NoLoginClick(object sender, RoutedEventArgs e)
        {
            Session.CurrentUser = null;
            NavigationService.Navigate(new CatalogPage());
        }
    }
}