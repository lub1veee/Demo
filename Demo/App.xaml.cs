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
        public static MaterialsContext Context;
        public App()
        {
            Context = new MaterialsContext(new DbContextOptionsBuilder<MaterialsContext>()
                .UseSqlServer("Data Source=localhost;Initial Catalog=Materials;Integrated Security=True;Trust Server Certificate=True")
                .Options);
        }
    }

}
