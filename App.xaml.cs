using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using ToyShop.DB;
using ToyShop.Pages;

namespace ToyShop
{
    /// <summary>
    /// Логика взаимодействия для App.xaml
    /// </summary>
    public partial class App : Application
    {
        public static Users CurrentUser { get; set; }
        public static string CurrentUserRole { get; set; }
        public static List<int> CompareProductIds { get; set; } = new List<int>();
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            var mainWindow = new MainWindow();
            mainWindow.Show();

            if (CurrentUser == null)
            {
                mainWindow.MainFrame.Navigate(new Pages.LoginPage());
            }
            else
            {
                mainWindow.MainFrame.Navigate(new Pages.CatalogPage());
            }
        }
    }
}
