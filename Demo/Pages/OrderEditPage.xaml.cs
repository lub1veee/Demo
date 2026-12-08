using Demo.Models;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;

namespace Demo.Pages
{
    public partial class OrderEditPage : Page
    {
        private readonly MaterialsContext _context = App.Context;
        private const int ClientRoleId = 3;
        private readonly int? _orderId;
        private readonly Order? _loadedOrder;

        public OrderEditPage(int? orderId)
        {
            InitializeComponent();
            _orderId = orderId;
            _context.ChangeTracker.Clear();
            _loadedOrder = orderId == null
                ? null
                : _context.Orders
                    .AsNoTracking()
                    .Include(o => o.OrderProducts).ThenInclude(op => op.Product)
                    .First(o => o.Id == orderId.Value);

            Title = _loadedOrder == null
                ? "СтройМатериалы — Добавление заказа"
                : "СтройМатериалы — Редактирование заказа";
            LoadLookups();
            FillForm();
        }

        private void LoadLookups()
        {
            try
            {
                StatusComboBox.ItemsSource = _context.OrderStatuses.OrderBy(os => os.Id).ToList();
                PointComboBox.ItemsSource = _context.OrderPoints.OrderBy(ap => ap.Address).ToList();
                ClientComboBox.ItemsSource = _context.Users
                    .Where(u => u.RoleId == ClientRoleId)
                    .OrderBy(u => u.Fullname)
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
            if (_loadedOrder == null)
            {
                HeaderTextBlock.Text = "Добавление заказа";
                OrderDatePicker.SelectedDate = DateTime.Today;
                return;
            }

            HeaderTextBlock.Text = $"Редактирование заказа №{_loadedOrder.Id}";
            ItemsTextBox.Text = string.Join(
                Environment.NewLine,
                _loadedOrder.OrderProducts.Select(op => $"{op.Product.Article}, {op.Quantity}"));
            ClientComboBox.SelectedValue = _loadedOrder.UserId;
            GetCodeTextBox.Text = _loadedOrder.PickupCode.ToString();
            StatusComboBox.SelectedValue = _loadedOrder.OrderStatusId;
            PointComboBox.SelectedValue = _loadedOrder.OrderPointId;
            OrderDatePicker.SelectedDate = _loadedOrder.OrderDate;
            DeliveryDatePicker.SelectedDate = _loadedOrder.DeliveryDate;
        }

        private bool TryParseItems(
            out List<(int ProductId, int Quantity)> items,
            out string articlesSummary,
            out string error)
        {
            items = new List<(int ProductId, int Quantity)>();
            articlesSummary = "";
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
                .AsNoTracking()
                .Where(item => articles.Contains(item.Article))
                .ToDictionary(item => item.Article, item => item.Id);
            string? missing = articles.FirstOrDefault(article => !found.ContainsKey(article));

            if (missing != null)
            {
                error = $"• Товар с артикулом «{missing}» не найден в базе данных. Проверьте артикул.";
                return false;
            }

            items = parsed.Select(item => (found[item.Article], item.Quantity)).ToList();
            articlesSummary = string.Join(", ", parsed.Select(item => item.Article));
            return true;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            var errors = new List<string>();

            if (!TryParseItems(
                out List<(int ProductId, int Quantity)> items,
                out string articlesSummary,
                out string itemsError))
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
                _context.ChangeTracker.Clear();

                using var transaction = _context.Database.BeginTransaction();
                Order order;

                if (_orderId == null)
                {
                    order = new Order();
                    _context.Orders.Add(order);
                }
                else
                {
                    order = _context.Orders
                        .Include(o => o.OrderProducts)
                        .First(o => o.Id == _orderId.Value);
                }

                order.Article = articlesSummary;
                order.UserId = (int)ClientComboBox.SelectedValue;
                order.PickupCode = getCode;
                order.OrderStatusId = (int)StatusComboBox.SelectedValue;
                order.OrderPointId = (int)PointComboBox.SelectedValue;
                order.OrderDate = OrderDatePicker.SelectedDate!.Value;
                order.DeliveryDate = DeliveryDatePicker.SelectedDate!.Value;
                _context.SaveChanges();

                if (_orderId != null)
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
                _context.ChangeTracker.Clear();

                MessageBox.Show(
                    "Данные заказа сохранены.",
                    "Сохранение выполнено", MessageBoxButton.OK, MessageBoxImage.Information);
                NavigationService.GoBack();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка сохранения заказа: {ex}");
                _context.ChangeTracker.Clear();
                string details = ex.InnerException?.InnerException?.Message
                    ?? ex.InnerException?.Message
                    ?? ex.Message;

                MessageBox.Show(
                    "Не удалось сохранить заказ. Проверьте подключение к базе данных и повторите попытку.\n\n"
                    + details,
                    "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            _context.ChangeTracker.Clear();
            NavigationService.GoBack();
        }
    }
}