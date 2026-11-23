using Demo.Models;
using Demo.Services;
using Microsoft.EntityFrameworkCore;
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
    /// Логика взаимодействия для CatalogPage.xaml
    /// </summary>
    public partial class CatalogPage : Page
    {
        private const string AllSuppliersText = "Все поставщики";
        private List<Product> _allProducts = new List<Product>();
        private bool _isInitialized;

        public CatalogPage()
        {
            InitializeComponent();
            UserNameTextBlock.Text = Session.DisplayName;
            ConfigureInterfaceByRole();
            LoadSuppliersFilter();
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

        private void LoadSuppliersFilter()
        {
            if (!Session.IsStaff)
            {
                return;
            }

            try
            {
                using var context = new ToyShopContext();
                var names = new List<string> { AllSuppliersText };
                names.AddRange(context.Suppliers.OrderBy(item => item.Name).Select(item => item.Name));
                SupplierComboBox.ItemsSource = names;
                SupplierComboBox.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                ShowDatabaseError(ex);
            }
        }

        private void LoadProducts()
        {
            try
            {
                using var context = new ToyShopContext();
                _allProducts = context.Products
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

                if (SupplierComboBox.SelectedIndex > 0)
                {
                    string supplier = (string)SupplierComboBox.SelectedItem;
                    result = result.Where(product => product.Supplier.Name == supplier);
                }

                result = ApplySort(result);
            }

            ProductsListBox.ItemsSource = result.ToList();
        }

        private static bool MatchesSearch(Product product, string search)
        {
            string[] textFields =
            {
                product.Article, product.Name, product.Category.Name, product.Description,
                product.Manufacturer.Name, product.Supplier.Name, product.Unit
            };

            return textFields.Any(field =>
                field.Contains(search, StringComparison.CurrentCultureIgnoreCase));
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
                using var context = new ToyShopContext();

                if (context.OrderProducts.Any(item => item.ProductId == selected.Id))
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

                Product product = context.Products.First(item => item.Id == selected.Id);
                context.Products.Remove(product);
                context.SaveChanges();
                ImageService.DeleteIfCustom(selected.Image);
                LoadProducts();
            }
            catch (Exception ex)
            {
                ShowDatabaseError(ex);
            }
        }

        private void OrdersButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new OrderPage());
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            Session.CurrentUser = null;
            NavigationService.Navigate(new AuthPage());
        }

        private static void ShowDatabaseError(Exception ex)
        {
            MessageBox.Show(
                "Ошибка при работе с базой данных. Проверьте подключение и повторите действие.\n\n"
                + ex.Message,
                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
}
