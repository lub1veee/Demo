using Demo.Models;
using Demo.Services;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Demo.Pages
{
    public partial class OrderPage : Page
    {
        public OrderPage()
        {
            InitializeComponent();
            UserNameTextBlock.Text = Session.DisplayName;
            AddButton.Visibility = Session.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
            DeleteButton.Visibility = Session.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
            Loaded += OrderPage_Loaded;
        }

        private void OrderPage_Loaded(object sender, RoutedEventArgs e)
        {
            LoadOrders();
        }

        private void LoadOrders()
        {
            try
            {
                using var context = new ToyShopContext();
                OrdersListBox.ItemsSource = context.Orders
                    .Include(item => item.AdressPoint)
                    .Include(item => item.Status)
                    .Include(item => item.User)
                    .Include(item => item.OrderProducts).ThenInclude(item => item.Product)
                    .AsNoTracking()
                    .OrderBy(item => item.Id)
                    .ToList();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка загрузки заказов: {ex}");
                MessageBox.Show(
                    "Не удалось загрузить заказы из базы данных.\n\n" + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OrdersListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (!Session.IsAdmin || OrdersListBox.SelectedItem is not Order selected)
            {
                return;
            }

            NavigationService.Navigate(new OrderEditPage(selected.Id));
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new OrderEditPage(null));
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (OrdersListBox.SelectedItem is not Order selected)
            {
                MessageBox.Show(
                    "Выберите в списке заказ, который нужно удалить.",
                    "Заказ не выбран", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            MessageBoxResult answer = MessageBox.Show(
                $"Удалить заказ №{selected.Id}? Это действие необратимо.",
                "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (answer != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                using var context = new ToyShopContext();
                Order order = context.Orders
                    .Include(item => item.OrderProducts)
                    .First(item => item.Id == selected.Id);

                context.OrderProducts.RemoveRange(order.OrderProducts);
                context.Orders.Remove(order);
                context.SaveChanges();
                LoadOrders();
                MessageBox.Show(
                    "Заказ удалён.",
                    "Удаление выполнено", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка удаления заказа: {ex}");
                MessageBox.Show(
                    "Не удалось удалить заказ.\n\n" + ex.Message,
                    "Ошибка удаления", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.GoBack();
        }
    }
}