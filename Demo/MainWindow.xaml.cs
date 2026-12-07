using Demo.Pages;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;

namespace Demo
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            MainFrame.Navigated += Frame_Navigate;
            MainFrame.Navigate(new AuthPage());
        }
        public void Frame_Navigate(object sender, NavigationEventArgs e)
        {
            if (e.Content is Page page)
            {
                Title = page.Title;
            }
        }
    }
}