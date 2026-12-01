using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;

namespace Demo.Services
{
    public class MessageBoxHelper
    {
    }

    public class MessageBoxError
    {
        public MessageBoxError(string message)
        {
            MessageBox.Show(message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
    public class MessageBoxWarning
    {
        public MessageBoxWarning(string message)
        {
            MessageBox.Show(message, "Предупреждение", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        }
    }

    public class MessageBoxInfo
    {
        public MessageBoxInfo(string message, string title)
        {
            MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
