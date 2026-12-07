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
        private readonly MaterialsContext _context = App.Context;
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
                OrdersListBox.ItemsSource = _context.Orders
                    .Include(o => o.OrderPoint)
                    .Include(o => o.OrderStatus)
                    .Include(o => o.User)
                    .Include(o => o.OrderProducts).ThenInclude(op => op.Product)
                    .AsNoTracking()
                    .OrderBy(o => o.Id)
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
                _context.ChangeTracker.Clear();
                Order order = _context.Orders
                    .Include(o => o.OrderProducts)
                    .First(o => o.Id == selected.Id);

                _context.OrderProducts.RemoveRange(order.OrderProducts);
                _context.Orders.Remove(order);
                _context.SaveChanges();
                _context.ChangeTracker.Clear();
                LoadOrders();
                MessageBox.Show(
                    "Заказ удалён.",
                    "Удаление выполнено", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка удаления заказа: {ex}");
                App.Context.ChangeTracker.Clear();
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