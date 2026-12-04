using Demo.Models;
using Demo.Services;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Navigation;
using System.Windows.Threading;

namespace Demo.Pages
{
    public partial class CatalogPage : Page
    {
        private readonly VeloShopContext _context = App.Context;
        private List<Product> _allProducts = new List<Product>();
        private bool _isInitialized;

        public CatalogPage()
        {
            InitializeComponent();
            UserNameTextBlock.Text = Session.DisplayName;
            ConfigureInterfaceByRole();
            _isInitialized = true;
            Loaded += CatalogPage_Loaded;
        }

        private void CatalogPage_Loaded(object sender, RoutedEventArgs e)
        {
            LoadProducts();
        }

        private void ConfigureInterfaceByRole()
        {
            SearchPanel.Visibility = Session.IsStaff ? Visibility.Visible : Visibility.Collapsed;
            OrdersButton.Visibility = Session.IsStaff ? Visibility.Visible : Visibility.Collapsed;
            AddButton.Visibility = Session.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
            DeleteButton.Visibility = Session.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
        }

        private void LoadProducts()
        {
            try
            {
                _allProducts = _context.Products
                    .Include(item => item.Category)
                    .Include(item => item.Manufacturer)
                    .Include(item => item.Supplier)
                    .AsNoTracking()
                    .OrderBy(item => item.Id)
                    .ToList();
                ApplyFilters();
            }
            catch (Exception ex)
            {
                ShowDatabaseError(ex);
            }
        }

        private void Filter_Changed(object sender, EventArgs e)
        {
            ApplyFilters();
        }
        private void ApplyFilters()
        {
            if (!_isInitialized)
            {
                return;
            }

            IEnumerable<Product> result = _allProducts;

            if (Session.IsStaff)
            {
                string search = SearchTextBox.Text.Trim();

                if (search.Length > 0)
                {
                    result = result.Where(product => MatchesSearch(product, search));
                }

                result = ApplyDiscountFilter(result);
                result = ApplySort(result);
            }

            ProductsListBox.ItemsSource = result.ToList();
        }
        private static bool MatchesSearch(Product product, string search)
        {
            string[] textFields =
            {
                product.Article, product.Name, product.CategoryName, product.Description,
                product.ManufacturerName, product.SupplierName, product.Unit
            };

            return textFields.Any(field =>
                field.Contains(search, StringComparison.CurrentCultureIgnoreCase));
        }
        private IEnumerable<Product> ApplyDiscountFilter(IEnumerable<Product> products)
        {
            switch (DiscountComboBox.SelectedIndex)
            {
                case 1:
                    return products.Where(product => product.Sale < 12);
                case 2:
                    return products.Where(product => product.Sale >= 12 && product.Sale < 19);
                case 3:
                    return products.Where(product => product.Sale >= 19);
                default:
                    return products;
            }
        }

        private IEnumerable<Product> ApplySort(IEnumerable<Product> products)
        {
            switch (SortComboBox.SelectedIndex)
            {
                case 1:
                    return products.OrderBy(product => product.Quantity);
                case 2:
                    return products.OrderByDescending(product => product.Quantity);
                case 3:
                    return products.OrderBy(product => product.Price);
                case 4:
                    return products.OrderByDescending(product => product.Price);
                case 5:
                    return products.OrderBy(product => product.Sale);
                case 6:
                    return products.OrderByDescending(product => product.Sale);
                default:
                    return products;
            }
        }
        private void ProductsListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (!Session.IsAdmin || ProductsListBox.SelectedItem is not Product selected)
            {
                return;
            }

            NavigationService.Navigate(new ProductEditPage(selected.Id));
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new ProductEditPage(null));
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (ProductsListBox.SelectedItem is not Product selected)
            {
                MessageBox.Show(
                    "Выберите в списке товар, который нужно удалить.",
                    "Товар не выбран", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            try
            {
                if (_context.OrderProducts.Any(item => item.ProductId == selected.Id))
                {
                    MessageBox.Show(
                        "Товар «" + selected.Name + "» присутствует в заказах, поэтому его нельзя удалить. "
                        + "Сначала удалите или измените соответствующие заказы.",
                        "Удаление запрещено", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                MessageBoxResult answer = MessageBox.Show(
                    "Удалить товар «" + selected.Name + "»? Это действие необратимо.",
                    "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning);

                if (answer != MessageBoxResult.Yes)
                {
                    return;
                }

                _context.ChangeTracker.Clear();
                Product product = _context.Products.First(item => item.Id == selected.Id);
                _context.Products.Remove(product);
                _context.SaveChanges();
                LoadProducts();
                MessageBox.Show(
                    "Товар удалён.",
                    "Удаление выполнено", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                _context.ChangeTracker.Clear();
                ShowDatabaseError(ex);
            }
        }

        private void OrdersButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new OrderPage());
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService service = NavigationService;
            Session.CurrentUser = null;
            service.Navigate(new AuthPage());
            Dispatcher.BeginInvoke(() =>
            {
                while (service.CanGoBack)
                {
                    service.RemoveBackEntry();
                }
            }, DispatcherPriority.Loaded);
        }

        private static void ShowDatabaseError(Exception ex)
        {
            Debug.WriteLine($"Ошибка работы с БД: {ex}");
            MessageBox.Show(
                "Ошибка при работе с базой данных. Проверьте подключение и повторите действие.\n\n"
                + ex.Message,
                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}