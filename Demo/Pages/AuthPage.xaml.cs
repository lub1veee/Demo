using Demo.Models;
using Demo.Services;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace Demo.Pages
{
    /// <summary>
    /// Логика взаимодействия для AuthPage.xaml
    /// </summary>
    public partial class AuthPage : Page
    {
        private readonly VeloShopContext _context;
        public AuthPage()
        {
            InitializeComponent();
            _context = App.Context;
            Loaded += AuthPage_Loaded;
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
            string passUser = PasswordBox.Password;

            if (loginUser == "" || passUser == "")
            {
                MessageBox.Show(
                    "Введите логин и пароль либо нажмите «Войти как гость».",
                    "Не заполнены поля", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var user = _context.Users.FirstOrDefault(u => u.Login == loginUser);

                if (user == null)
                {
                    MessageBox.Show(
                        "Пользователь с таким логином не найден. Проверьте логин и повторите ввод.",
                        "Ошибка авторизации", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (passUser != user.Password)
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
