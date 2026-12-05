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
        private readonly VeloShopContext _context;
        public AuthPage()
        {
            InitializeComponent();
            _context = App.Context;
        }

        private void LogInClick(object sender, RoutedEventArgs e)
        {
            string loginUser = LoginTextBox.Text;
            string passwordUsers = PasswordBox.Password;
            var users = _context.Users.FirstOrDefault(u => u.Login == loginUser);
            if(loginUser == "" && passwordUsers == "")
            {
                MessageBox.Show("Не все поля заполнены!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
        }

        private void NoLoginClick(object sender, RoutedEventArgs e)
        {

        }
    }
}
