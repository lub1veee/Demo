using Demo.Models;
using Demo.Services;
using System;
using System.Collections.Generic;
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
        private readonly ToyShopContext _context;
        public AuthPage()
        {
            InitializeComponent();
            _context = new ToyShopContext();
            
        }

        private void AuthClick(object sender, RoutedEventArgs e)
        {
            string loginUser = LoginBox.Text;
            string passUser = PasswordBox.Text;
            if(loginUser == "" ||  passUser == "")
            {
                MessageBox.Show("Не все поля заполнены!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            var user = _context.Users.FirstOrDefault(l => l.Login == loginUser);
            if (user == null) {
                MessageBox.Show("Пользователь не найден", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            if(passUser != user.Password) 
            {
                MessageBox.Show("Пароль неверный", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            Session.CurrentUser = user;
            NavigationService.Navigate(new CatalogPage());
            MessageBox.Show("Успешный вход в аккаунт", "Вход выполнен", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void RegistrClick(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new RegisterPage());
        }
    }
}
