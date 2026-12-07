using System.IO;
using System.Windows.Data;
using System.Windows.Media.Imaging;
namespace Demo.Converters;

public class ImageSourceConverter : IValueConverter
{
    public object Convert(object value, Type type, object parameter, System.Globalization.CultureInfo culture)
    {
        if (value is string imagePath)
        {
            if (!string.IsNullOrEmpty(imagePath))
            {
                string fullPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", imagePath);
                if (File.Exists(fullPath))
                {
                    BitmapImage image = new BitmapImage();
                    image.BeginInit();
                    image.CacheOption = BitmapCacheOption.OnLoad;
                    image.UriSource = new Uri(fullPath);
                    image.EndInit();
                    image.Freeze();
                    return image;
                }
                else return Path.Combine("/Resources", imagePath);
            }
            else return "../Resources/picture.png";
        }
        return new { };
    }

    public object ConvertBack(object value, Type type, object parameter, System.Globalization.CultureInfo culture) => throw new NotImplementedException();

}