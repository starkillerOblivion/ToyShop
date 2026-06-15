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
using System.Windows.Shapes;
using ToyShop.DB;

namespace ToyShop.Windows
{
    /// <summary>
    /// Логика взаимодействия для SelectProductForCompareWindow.xaml
    /// </summary>
    public partial class SelectProductForCompareWindow : Window
    {
        private List<ProductForSelect> allProducts;
        private List<ProductForSelect> filteredProducts;

        public SelectProductForCompareWindow()
        {
            InitializeComponent();
            LoadProducts();
        }

        private void LoadProducts()
        {
            var products = DBClass.connect.Products
                .Where(p => p.IsAvailable == true)
                .ToList();
            var brands = DBClass.connect.Brands.ToDictionary(b => b.Id, b => b.Name);
            allProducts = products.Select(p => new ProductForSelect
            {
                Id = p.Id,
                Name = p.Name,
                BrandName = p.BrandId.HasValue && brands.ContainsKey(p.BrandId.Value) ? brands[p.BrandId.Value] : "Без бренда",
                Price = p.Price
            }).ToList();

            filteredProducts = allProducts.ToList();
            lvProducts.ItemsSource = filteredProducts;
        }

        private void TbSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            string search = tbSearch.Text.Trim().ToLower();
            if (string.IsNullOrEmpty(search))
                filteredProducts = allProducts.ToList();
            else
                filteredProducts = allProducts.Where(p => p.Name.ToLower().Contains(search)).ToList();
            lvProducts.ItemsSource = filteredProducts;
        }

        private void LvProducts_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            SelectProduct();
        }

        private void BtnSelect_Click(object sender, RoutedEventArgs e)
        {
            SelectProduct();
        }

        private void SelectProduct()
        {
            if (lvProducts.SelectedItem is ProductForSelect selected)
            {
                if (App.CompareProductIds.Contains(selected.Id))
                {
                    MessageBox.Show("Этот товар уже добавлен для сравнения");
                    return;
                }
                App.CompareProductIds.Add(selected.Id);
                DialogResult = true;
                Close();
            }
            else
                MessageBox.Show("Выберите товар");
        }
    }

    public class ProductForSelect
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string BrandName { get; set; }
        public decimal Price { get; set; }
    }
}
