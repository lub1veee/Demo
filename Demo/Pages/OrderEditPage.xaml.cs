using Demo.Models;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;

namespace Demo.Pages
{
    public partial class OrderEditPage : Page
    {
        private const int ClientRoleId = 3;

        private readonly ToyShopContext _context = new ToyShopContext();
        private readonly Order? _existingOrder;
        private readonly bool _isNew;
        public OrderEditPage(int? orderId)
        {
            InitializeComponent();
            _isNew = orderId == null;
            _existingOrder = _isNew
                ? null
                : _context.Orders
                    .Include(item => item.OrderProducts).ThenInclude(item => item.Product)
                    .First(item => item.Id == orderId!.Value);

            Title = _isNew ? "Игрушки — Добавление заказа" : "Игрушки — Редактирование заказа";
            LoadLookups();
            FillForm();
        }

        private void LoadLookups()
        {
            try
            {
                StatusComboBox.ItemsSource = _context.Statuses.OrderBy(item => item.Id).ToList();
                PointComboBox.ItemsSource = _context.AdressPoints.OrderBy(item => item.Adress).ToList();
                ClientComboBox.ItemsSource = _context.Users
                    .Where(item => item.RoleId == ClientRoleId)
                    .OrderBy(item => item.FullName)
                    .ToList();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка загрузки справочников: {ex}");
                MessageBox.Show(
                    "Не удалось загрузить справочники.\n\n" + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void FillForm()
        {
            if (_existingOrder == null)
            {
                HeaderTextBlock.Text = "Добавление заказа";
                OrderDatePicker.SelectedDate = DateTime.Today;
                return;
            }

            HeaderTextBlock.Text = $"Редактирование заказа №{_existingOrder.Id}";
            ItemsTextBox.Text = string.Join(
                Environment.NewLine,
                _existingOrder.OrderProducts.Select(item => $"{item.Product.Article}, {item.Quantity}"));
            ClientComboBox.SelectedValue = _existingOrder.UserId;
            GetCodeTextBox.Text = _existingOrder.GetCode.ToString();
            StatusComboBox.SelectedValue = _existingOrder.StatusId;
            PointComboBox.SelectedValue = _existingOrder.AdressPointId;
            OrderDatePicker.SelectedDate = _existingOrder.DateOrder.ToDateTime(TimeOnly.MinValue);
            DeliveryDatePicker.SelectedDate = _existingOrder.DateDelivery.ToDateTime(TimeOnly.MinValue);
        }

        private bool TryParseItems(out List<(int ProductId, int Quantity)> items, out string error)
        {
            items = new List<(int ProductId, int Quantity)>();
            error = "";
            var parsed = new List<(string Article, int Quantity)>();
            string[] lines = ItemsTextBox.Text.Split(
                new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

            if (lines.Length == 0)
            {
                error = "• Укажите хотя бы одну позицию в формате: АРТИКУЛ, количество.";
                return false;
            }

            foreach (string line in lines)
            {
                string[] parts = line.Split(',');

                if (parts.Length != 2
                    || string.IsNullOrWhiteSpace(parts[0])
                    || !int.TryParse(parts[1].Trim(), out int quantity)
                    || quantity <= 0)
                {
                    error = $"• Строка «{line.Trim()}» заполнена неверно. Ожидается: АРТИКУЛ, количество (целое больше 0).";
                    return false;
                }

                parsed.Add((parts[0].Trim(), quantity));
            }

            string? duplicate = parsed
                .GroupBy(item => item.Article)
                .Where(group => group.Count() > 1)
                .Select(group => group.Key)
                .FirstOrDefault();

            if (duplicate != null)
            {
                error = $"• Артикул «{duplicate}» указан несколько раз. Объедините позиции в одну строку.";
                return false;
            }

            List<string> articles = parsed.Select(item => item.Article).ToList();
            Dictionary<string, int> found = _context.Products
                .Where(item => articles.Contains(item.Article))
                .ToDictionary(item => item.Article, item => item.Id);
            string? missing = articles.FirstOrDefault(article => !found.ContainsKey(article));

            if (missing != null)
            {
                error = $"• Товар с артикулом «{missing}» не найден в базе данных. Проверьте артикул.";
                return false;
            }

            items = parsed.Select(item => (found[item.Article], item.Quantity)).ToList();
            return true;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            var errors = new List<string>();

            if (!TryParseItems(out List<(int ProductId, int Quantity)> items, out string itemsError))
            {
                errors.Add(itemsError);
            }

            if (ClientComboBox.SelectedValue == null)
            {
                errors.Add("• Выберите клиента.");
            }

            if (!int.TryParse(GetCodeTextBox.Text.Trim(), out int getCode) || getCode <= 0)
            {
                errors.Add("• Код для получения должен быть целым числом больше 0.");
            }

            if (StatusComboBox.SelectedValue == null)
            {
                errors.Add("• Выберите статус заказа.");
            }

            if (PointComboBox.SelectedValue == null)
            {
                errors.Add("• Выберите адрес пункта выдачи.");
            }

            if (OrderDatePicker.SelectedDate == null)
            {
                errors.Add("• Укажите дату заказа.");
            }

            if (DeliveryDatePicker.SelectedDate == null)
            {
                errors.Add("• Укажите дату выдачи.");
            }

            if (OrderDatePicker.SelectedDate != null
                && DeliveryDatePicker.SelectedDate != null
                && DeliveryDatePicker.SelectedDate < OrderDatePicker.SelectedDate)
            {
                errors.Add("• Дата выдачи не может быть раньше даты заказа.");
            }

            if (errors.Count > 0)
            {
                MessageBox.Show(
                    "Исправьте ошибки и повторите сохранение:\n\n" + string.Join("\n", errors),
                    "Ошибка ввода данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using var transaction = _context.Database.BeginTransaction();
                Order order;

                if (_existingOrder == null)
                {
                    order = new Order
                    {
                        Id = _context.Orders.Any() ? _context.Orders.Max(item => item.Id) + 1 : 1
                    };
                    _context.Orders.Add(order);
                }
                else
                {
                    order = _existingOrder;
                }

                order.UserId = (int)ClientComboBox.SelectedValue;
                order.GetCode = getCode;
                order.StatusId = (int)StatusComboBox.SelectedValue;
                order.AdressPointId = (int)PointComboBox.SelectedValue;
                order.DateOrder = DateOnly.FromDateTime(OrderDatePicker.SelectedDate!.Value);
                order.DateDelivery = DateOnly.FromDateTime(DeliveryDatePicker.SelectedDate!.Value);
                _context.SaveChanges();

                if (_existingOrder != null)
                {
                    _context.OrderProducts.RemoveRange(order.OrderProducts.ToList());
                    _context.SaveChanges();
                }

                foreach ((int productId, int quantity) in items)
                {
                    _context.OrderProducts.Add(new OrderProduct
                    {
                        OrderId = order.Id,
                        ProductId = productId,
                        Quantity = quantity
                    });
                }

                _context.SaveChanges();
                transaction.Commit();
                MessageBox.Show(
                    "Данные заказа сохранены.",
                    "Сохранение выполнено", MessageBoxButton.OK, MessageBoxImage.Information);
                NavigationService.GoBack();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка сохранения заказа: {ex}");
                MessageBox.Show(
                    "Не удалось сохранить заказ. Проверьте подключение к базе данных и повторите попытку.\n\n"
                    + ex.Message,
                    "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.GoBack();
        }
    }
}