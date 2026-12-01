using Demo.Models;
using Microsoft.EntityFrameworkCore;
using System.Configuration;
using System.Data;
using System.Windows;

namespace Demo
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        public static VeloShopContext Context;

        static App()
        {
            Context = new VeloShopContext(
                new DbContextOptionsBuilder<VeloShopContext>()
                .UseSqlServer("Data Source=localhost;Initial Catalog=VeloShop;Integrated Security=True;Trust Server Certificate=True")
                .Options);
        }
    }

}
