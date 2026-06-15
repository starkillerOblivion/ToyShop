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
using ToyShop.DB;
using ToyShop.Pages;

namespace ToyShop
{
    /// <summary>
    /// Логика взаимодействия для MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {

        public MainWindow()
        {
            InitializeComponent();
        }

        public void SetMainFrameContent(Page page)
        {
            MainFrame.Navigate(page);
            btnAdmin.Visibility = (App.CurrentUserRole == "Admin") ? Visibility.Visible : Visibility.Collapsed;
        }

        private void Catalog_Click(object sender, RoutedEventArgs e)
        {
            if (App.CurrentUser == null)
                MainFrame.Navigate(new LoginPage());
            else
                MainFrame.Navigate(new CatalogPage());
        }
        private void SpecialOffers_Click(object sender, RoutedEventArgs e) => MainFrame.Navigate(new SpecialOffersPage());
        private void Compare_Click(object sender, RoutedEventArgs e) => MainFrame.Navigate(new ComparePage());
        private void Cart_Click(object sender, RoutedEventArgs e) => MainFrame.Navigate(new CartPage());
        private void Profile_Click(object sender, RoutedEventArgs e) => MainFrame.Navigate(new ProfilePage());
        private void Admin_Click(object sender, RoutedEventArgs e) => MainFrame.Navigate(new AdminDashboardPage());
        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            App.CurrentUser = null;
            App.CurrentUserRole = null;
            SetMainFrameContent(new LoginPage());
        }

        private void Favorites_Click(object sender, RoutedEventArgs e)
        {
            if (App.CurrentUser == null)
                MainFrame.Navigate(new LoginPage());
            else
                MainFrame.Navigate(new FavoritesPage());
        }
    }
}
