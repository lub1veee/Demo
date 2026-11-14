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
    /// Логика взаимодействия для RegisterPage.xaml
    /// </summary>
    public partial class RegisterPage : Page
    {
        private readonly ToyShopContext _context;
        public RegisterPage()
        {
            InitializeComponent();
            _context = new ToyShopContext();
        }

        private void RegisterClick(object sender, RoutedEventArgs e)
        {
            string fullNameUser = FullNameBox.Text;
            string loginUser = LoginBox.Text;
            string passwordUser = PasswordBox.Text;
            string confPassword = ConfPasswordBox.Text;
            if(fullNameUser == "" || loginUser == "" || passwordUser == "" ||  confPassword == "")
            {
                MessageBox.Show("Не все поля заполнены!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            if (passwordUser != confPassword)
            {
                MessageBox.Show("Пароли не совпадают", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            var user = new User();
            user.FullName = fullNameUser;
            user.Login = loginUser;
            user.Password = passwordUser;
            user.RoleId = 3;
            _context.Add(user);
            _context.SaveChanges();
            Session.CurrentUser = user;
            NavigationService.Navigate(new CatalogPage());
            MessageBox.Show("Успешная регистрация", "Регистрация выполненв", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void AuthClick(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new AuthPage());
        }
    }
}
