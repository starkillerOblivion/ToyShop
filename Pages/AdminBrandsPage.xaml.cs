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

namespace ToyShop.Pages
{
    /// <summary>
    /// Логика взаимодействия для AdminBrandsPage.xaml
    /// </summary>
    public partial class AdminBrandsPage : Page
    {
        private List<Brands> allBrands;
        private Brands currentBrand = null;

        public AdminBrandsPage()
        {
            InitializeComponent();
            LoadBrands();
        }

        private void LoadBrands()
        {
            allBrands = DBClass.connect.Brands.OrderBy(b => b.Name).ToList();
            lvBrands.ItemsSource = allBrands;
        }

        private void LvBrands_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (lvBrands.SelectedItem is Brands brand)
            {
                currentBrand = brand;
                tbName.Text = brand.Name;
                tbCountry.Text = brand.Country;
                tbDescription.Text = brand.Description;
            }
        }

        private void AddBrand_Click(object sender, RoutedEventArgs e)
        {
            var newBrand = new Brands { Name = "Новый бренд" };
            DBClass.connect.Brands.Add(newBrand);
            DBClass.connect.SaveChanges();
            LoadBrands();
            lvBrands.SelectedItem = newBrand;
        }

        private void SaveBrand_Click(object sender, RoutedEventArgs e)
        {
            if (currentBrand == null) return;
            currentBrand.Name = tbName.Text;
            currentBrand.Country = string.IsNullOrWhiteSpace(tbCountry.Text) ? null : tbCountry.Text;
            currentBrand.Description = string.IsNullOrWhiteSpace(tbDescription.Text) ? null : tbDescription.Text;
            DBClass.connect.SaveChanges();
            LoadBrands();
        }

        private void DeleteBrand_Click(object sender, RoutedEventArgs e)
        {
            if (currentBrand == null) return;
            bool hasProducts = DBClass.connect.Products.Any(p => p.BrandId == currentBrand.Id);
            if (hasProducts)
            {
                MessageBox.Show("Нельзя удалить бренд, у которого есть товары");
                return;
            }
            DBClass.connect.Brands.Remove(currentBrand);
            DBClass.connect.SaveChanges();
            LoadBrands();
            ClearForm();
        }

        private void ClearForm()
        {
            currentBrand = null;
            tbName.Text = "";
            tbCountry.Text = "";
            tbDescription.Text = "";
        }
    }
}
