using Demo.Models;
using Demo.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Demo.Pages
{
    public partial class ProductEditPage : Page
    {
        private const int ImageWidth = 300;
        private const int ImageHeight = 200;

        private readonly VeloShopContext _context = App.Context;
        private readonly Product _product;
        private readonly bool _isNew;
        private string? _selectedImageSourcePath;
        public ProductEditPage(int? productId)
        {
            InitializeComponent();
            _isNew = productId == null;
            _product = _isNew
                ? new Product()
                : _context.Products
                    .Include(item => item.Manufacturer)
                    .First(item => item.Id == productId!.Value);

            Title = _isNew ? "Велосипеды — Добавление товара" : "Велосипеды — Редактирование товара";
            LoadLookups();
            FillForm();
        }

        private void LoadLookups()
        {
            try
            {
                CategoryComboBox.ItemsSource = _context.Categories
                    .AsNoTracking().OrderBy(item => item.Name).ToList();
                SupplierComboBox.ItemsSource = _context.Suppliers
                    .AsNoTracking().OrderBy(item => item.Name).ToList();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка загрузки справочников: {ex}");
                MessageBox.Show(
                    "Не удалось загрузить справочники из базы данных.\n\n" + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void FillForm()
        {
            HeaderTextBlock.Text = _isNew ? "Добавление товара" : "Редактирование товара";
            ProductImage.Source = _product.ImageSource;

            IdPanel.Visibility = _isNew ? Visibility.Collapsed : Visibility.Visible;
            if (_isNew)
            {
                return;
            }

            IdTextBox.Text = _product.Id.ToString();
            ArticleTextBox.Text = _product.Article;
            NameTextBox.Text = _product.Name;
            CategoryComboBox.SelectedValue = _product.CategoryId;
            DescriptionTextBox.Text = _product.Description;
            ManufacturerTextBox.Text = _product.Manufacturer?.Name ?? "";
            SupplierComboBox.SelectedValue = _product.SupplierId;
            PriceTextBox.Text = _product.Price.ToString("0.##", CultureInfo.InvariantCulture);
            UnitTextBox.Text = _product.Unit;
            QuantityTextBox.Text = _product.Quantity.ToString();
            SaleTextBox.Text = _product.Sale.ToString();
        }

        private void ChooseImageButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Выберите изображение товара",
                Filter = "Изображения (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg"
            };

            if (dialog.ShowDialog() != true)
            {
                return;
            }

            try
            {
                var preview = new BitmapImage();
                preview.BeginInit();
                preview.CacheOption = BitmapCacheOption.OnLoad;
                preview.UriSource = new Uri(dialog.FileName);
                preview.EndInit();
                ProductImage.Source = preview;
                _selectedImageSourcePath = dialog.FileName;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка открытия изображения: {ex}");
                _selectedImageSourcePath = null;
                MessageBox.Show(
                    "Не удалось открыть выбранный файл. Выберите корректное изображение PNG или JPG.",
                    "Ошибка изображения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private string Validate(out decimal price, out int quantity, out int sale)
        {
            var errors = new StringBuilder();
            string article = ArticleTextBox.Text.Trim();

            if (article.Length == 0)
            {
                errors.AppendLine("• Укажите артикул товара.");
            }
            else if (_context.Products.Any(item => item.Article == article && item.Id != _product.Id))
            {
                errors.AppendLine("• Товар с таким артикулом уже существует. Укажите другой артикул.");
            }

            if (string.IsNullOrWhiteSpace(NameTextBox.Text))
            {
                errors.AppendLine("• Укажите наименование товара.");
            }

            if (CategoryComboBox.SelectedValue == null)
            {
                errors.AppendLine("• Выберите категорию из списка.");
            }

            if (string.IsNullOrWhiteSpace(ManufacturerTextBox.Text))
            {
                errors.AppendLine("• Укажите производителя.");
            }

            if (SupplierComboBox.SelectedValue == null)
            {
                errors.AppendLine("• Выберите поставщика из списка.");
            }

            if (string.IsNullOrWhiteSpace(UnitTextBox.Text))
            {
                errors.AppendLine("• Укажите единицу измерения.");
            }

            bool isPriceValid = decimal.TryParse(
                PriceTextBox.Text.Trim().Replace(',', '.'),
                NumberStyles.Number, CultureInfo.InvariantCulture, out price);

            if (!isPriceValid || price < 0 || Math.Round(price, 2) != price)
            {
                errors.AppendLine("• Цена должна быть числом не меньше 0, не более двух знаков после запятой.");
            }

            if (!int.TryParse(QuantityTextBox.Text.Trim(), out quantity) || quantity < 0)
            {
                errors.AppendLine("• Количество на складе должно быть целым числом не меньше 0.");
            }

            if (!int.TryParse(SaleTextBox.Text.Trim(), out sale) || sale < 0 || sale > 100)
            {
                errors.AppendLine("• Скидка должна быть целым числом от 0 до 100.");
            }

            return errors.ToString();
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            string errors = Validate(out decimal price, out int quantity, out int sale);

            if (errors.Length > 0)
            {
                MessageBox.Show(
                    "Исправьте следующие ошибки и повторите сохранение:\n\n" + errors,
                    "Ошибка ввода данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string? oldImage = _product.Image;
            string? newImage = null;

            try
            {
                if (_selectedImageSourcePath != null)
                {
                    newImage = SaveImageToAppFolder(_selectedImageSourcePath);
                    _product.Image = newImage;
                }

                _product.Article = ArticleTextBox.Text.Trim();
                _product.Name = NameTextBox.Text.Trim();
                _product.CategoryId = (int)CategoryComboBox.SelectedValue;
                _product.Description = DescriptionTextBox.Text.Trim();
                _product.ManufacturerId = GetOrCreateManufacturerId(ManufacturerTextBox.Text.Trim());
                _product.SupplierId = (int)SupplierComboBox.SelectedValue;
                _product.Price = price;
                _product.Unit = UnitTextBox.Text.Trim();
                _product.Quantity = quantity;
                _product.Sale = sale;

                if (_isNew)
                {
                    _product.Id = _context.Products.Any() ? _context.Products.Max(item => item.Id) + 1 : 1;
                    _context.Products.Add(_product);
                }

                _context.SaveChanges();
                if (newImage != null)
                {
                    DeleteImageFile(oldImage);
                }

                MessageBox.Show(
                    "Данные товара сохранены.",
                    "Сохранение выполнено", MessageBoxButton.OK, MessageBoxImage.Information);
                NavigationService.GoBack();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка сохранения товара: {ex}");
                if (newImage != null)
                {
                    DeleteImageFile(newImage);
                    _product.Image = oldImage;
                }

                if (_isNew)
                {
                    _context.Entry(_product).State = EntityState.Detached;
                }

                MessageBox.Show(
                    "Не удалось сохранить товар. Проверьте подключение к базе данных и повторите попытку.\n\n"
                    + ex.Message,
                    "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private int GetOrCreateManufacturerId(string name)
        {
            Manufacturer? existing = _context.Manufacturers
                .FirstOrDefault(item => item.Name == name);

            if (existing != null)
            {
                return existing.Id;
            }

            var manufacturer = new Manufacturer
            {
                Id = _context.Manufacturers.Any() ? _context.Manufacturers.Max(item => item.Id) + 1 : 1,
                Name = name
            };
            _context.Manufacturers.Add(manufacturer);
            _context.SaveChanges();
            return manufacturer.Id;
        }
        private static string SaveImageToAppFolder(string sourceFilePath)
        {
            var source = new BitmapImage();
            source.BeginInit();
            source.CacheOption = BitmapCacheOption.OnLoad;
            source.UriSource = new Uri(sourceFilePath);
            source.EndInit();

            double scale = Math.Min(
                (double)ImageWidth / source.PixelWidth,
                (double)ImageHeight / source.PixelHeight);
            double width = source.PixelWidth * scale;
            double height = source.PixelHeight * scale;
            var targetRect = new Rect(
                (ImageWidth - width) / 2, (ImageHeight - height) / 2, width, height);

            var visual = new DrawingVisual();
            using (DrawingContext drawing = visual.RenderOpen())
            {
                drawing.DrawRectangle(Brushes.White, null, new Rect(0, 0, ImageWidth, ImageHeight));
                drawing.DrawImage(source, targetRect);
            }

            var bitmap = new RenderTargetBitmap(ImageWidth, ImageHeight, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);

            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));

            string fileName = $"{Guid.NewGuid():N}.png";
            string fullPath = Product.GetImageFullPath(fileName);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

            using (FileStream stream = File.Create(fullPath))
            {
                encoder.Save(stream);
            }

            return fileName;
        }

        private static void DeleteImageFile(string? fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName)
                || string.Equals(fileName, Product.PlaceholderFileName, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            string fullPath = Product.GetImageFullPath(fileName);

            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.GoBack();
        }
    }
}