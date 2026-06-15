using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace ToyShop.Pages
{
    /// <summary>
    /// Логика взаимодействия для AdminDashboardPage.xaml
    /// </summary>
    public partial class AdminDashboardPage : Page
    {
        public AdminDashboardPage()
        {
            InitializeComponent();
        }
        private void Products_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            NavigationService?.Navigate(new AdminProductsPage());
        }
        private void Categories_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            NavigationService?.Navigate(new AdminCategoriesPage());
        }
        private void Brands_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            NavigationService?.Navigate(new AdminBrandsPage());
        }
        private void AgeGroups_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            NavigationService?.Navigate(new AdminAgeGroupsPage());
        }
        private void Discounts_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            NavigationService?.Navigate(new AdminDiscountsPage());
        }
        private void Orders_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            NavigationService?.Navigate(new AdminOrdersPage());
        }
        private void Users_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            NavigationService?.Navigate(new AdminUsersPage());
        }
    }
}
