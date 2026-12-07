using Demo.Models;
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
        private readonly MaterialsContext _context = App.Context;
        private readonly int? _productId;
        private readonly bool _isNew;
        private readonly Product _loadedProduct;
        private string? _selectedImageSourcePath;
        public ProductEditPage(int? productId)
        {
            InitializeComponent();
            _productId = productId;
            _isNew = productId == null;

            _context.ChangeTracker.Clear();
            _loadedProduct = _isNew
                ? new Product()
                : _context.Products
                    .AsNoTracking()
                    .Include(p => p.Supplier)
                    .First(p => p.Id == productId!.Value);

            Title = _isNew ? "СтройМатериалы — Добавление товара" : "СтройМатериалы — Редактирование товара";
            LoadLookups();
            FillForm();
        }

        private void LoadLookups()
        {
            try
            {
                CategoryComboBox.ItemsSource = _context.Categories
                    .AsNoTracking().OrderBy(c => c.Name).ToList();
                ManufacturerComboBox.ItemsSource = _context.Manufacturers
                    .AsNoTracking().OrderBy(m => m.Name).ToList();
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
            ProductImage.Source = _loadedProduct.ImageSource;

            IdPanel.Visibility = _isNew ? Visibility.Collapsed : Visibility.Visible;

            if (_isNew)
            {
                return;
            }

            IdTextBox.Text = _loadedProduct.Id.ToString();
            ArticleTextBox.Text = _loadedProduct.Article;
            NameTextBox.Text = _loadedProduct.Name;
            CategoryComboBox.SelectedValue = _loadedProduct.CategoryId;
            DescriptionTextBox.Text = _loadedProduct.Description;
            ManufacturerComboBox.SelectedValue = _loadedProduct.ManufacturerId;
            SupplierTextBox.Text = _loadedProduct.Supplier?.Name ?? "";
            PriceTextBox.Text = _loadedProduct.Price.ToString("0.##", CultureInfo.InvariantCulture);
            UnitTextBox.Text = _loadedProduct.Unit;
            QuantityTextBox.Text = _loadedProduct.Stock.ToString();
            SaleTextBox.Text = _loadedProduct.Discount.ToString();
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
            int editedId = _productId ?? 0;

            if (article.Length == 0)
            {
                errors.AppendLine("• Укажите артикул товара.");
            }
            else if (_context.Products.AsNoTracking()
                .Any(p => p.Article == article && p.Id != editedId))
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

            if (ManufacturerComboBox.SelectedValue == null)
            {
                errors.AppendLine("• Выберите производителя из списка.");
            }

            if (string.IsNullOrWhiteSpace(SupplierTextBox.Text))
            {
                errors.AppendLine("• Укажите поставщика.");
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

            string? oldImage = null;
            string? newImage = null;
            bool isSaved = false;

            try
            {
                _context.ChangeTracker.Clear();
                int supplierId = GetOrCreateSupplierId(SupplierTextBox.Text.Trim());

                Product product = _isNew
                    ? new Product
                    {
                        Id = _context.Products.Any() ? _context.Products.Max(p => p.Id) + 1 : 1
                    }
                    : _context.Products.First(p => p.Id == _productId!.Value);

                oldImage = product.Photo;

                if (_selectedImageSourcePath != null)
                {
                    newImage = SaveImageToAppFolder(_selectedImageSourcePath);
                    product.Photo = newImage;
                }

                product.Article = ArticleTextBox.Text.Trim();
                product.Name = NameTextBox.Text.Trim();
                product.CategoryId = (int)CategoryComboBox.SelectedValue;
                product.Description = DescriptionTextBox.Text.Trim();
                product.ManufacturerId = (int)ManufacturerComboBox.SelectedValue;
                product.SupplierId = supplierId;
                product.Price = price;
                product.Unit = UnitTextBox.Text.Trim();
                product.Stock = quantity;
                product.Discount = sale;

                if (_isNew)
                {
                    _context.Products.Add(product);
                }

                App.Context.SaveChanges();
                isSaved = true;
                App.Context.ChangeTracker.Clear();

                if (newImage != null)
                {
                    TryDeleteImageFile(oldImage);
                }

                MessageBox.Show(
                    "Данные товара сохранены.",
                    "Сохранение выполнено", MessageBoxButton.OK, MessageBoxImage.Information);
                NavigationService.GoBack();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка сохранения товара: {ex}");
                _context.ChangeTracker.Clear();

                if (!isSaved && newImage != null)
                {
                    TryDeleteImageFile(newImage);
                }

                MessageBox.Show(
                    "Не удалось сохранить товар. Проверьте подключение к базе данных и повторите попытку.\n\n"
                    + ex.Message,
                    "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private int GetOrCreateSupplierId(string name)
        {
            Supplier? existing = _context.Suppliers
                .AsNoTracking()
                .FirstOrDefault(s => s.Name == name);

            if (existing != null)
            {
                return existing.Id;
            }

            var supplier = new Supplier
            {
                Id = _context.Suppliers.Any() ? _context.Suppliers.Max(s => s.Id) + 1 : 1,
                Name = name
            };
            _context.Suppliers.Add(supplier);
            _context.SaveChanges();
            _context.ChangeTracker.Clear();
            return supplier.Id;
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
        private static void TryDeleteImageFile(string? fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName)
                || string.Equals(fileName, Product.PlaceholderFileName, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            try
            {
                string fullPath = Product.GetImageFullPath(fileName);

                if (File.Exists(fullPath))
                {
                    File.Delete(fullPath);
                }
            }
            catch (IOException ex)
            {
                Debug.WriteLine($"Не удалось удалить файл {fileName}: {ex.Message}");
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            _context.ChangeTracker.Clear();
            NavigationService.GoBack();
        }
    }
}