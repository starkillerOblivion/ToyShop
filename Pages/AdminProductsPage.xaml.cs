using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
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
    /// Логика взаимодействия для AdminProductsPage.xaml
    /// </summary>
    public partial class AdminProductsPage : Page
    {
        private List<Products> allProducts;
        private List<ProductImageViewModel> currentImages = new List<ProductImageViewModel>();
        private Products currentProduct = null;

        public AdminProductsPage()
        {
            InitializeComponent();
            LoadCategories();
            LoadBrands();
            LoadAgeGroups();
            LoadProducts();
        }

        private void LoadCategories()
        {
            var cats = DBClass.connect.Categories.OrderBy(c => c.Name).ToList();
            cats.Insert(0, new Categories { Id = 0, Name = "Без категории" });
            cmbCategory.ItemsSource = cats;
            cmbCategory.SelectedValuePath = "Id";
            cmbCategory.DisplayMemberPath = "Name";
        }

        private void LoadBrands()
        {
            var brands = DBClass.connect.Brands.OrderBy(b => b.Name).ToList();
            brands.Insert(0, new Brands { Id = 0, Name = "Без бренда" });
            cmbBrand.ItemsSource = brands;
            cmbBrand.SelectedValuePath = "Id";
        }

        private void LoadAgeGroups()
        {
            var ages = DBClass.connect.AgeGroups.OrderBy(a => a.MinAge).ToList();
            ages.Insert(0, new AgeGroups { Id = 0, Name = "Не указано" });
            cmbAgeGroup.ItemsSource = ages;
            cmbAgeGroup.SelectedValuePath = "Id";
        }

        private void LoadProducts()
        {
            allProducts = DBClass.connect.Products.OrderBy(p => p.Id).ToList();
            lvProducts.ItemsSource = allProducts;
        }

        private void TbSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(tbSearch.Text))
                lvProducts.ItemsSource = allProducts;
            else
                lvProducts.ItemsSource = allProducts.Where(p => p.Name.ToLower().Contains(tbSearch.Text.ToLower())).ToList();
        }

        private void LvProducts_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (lvProducts.SelectedItem is Products prod)
            {
                currentProduct = prod;
                LoadProductToForm(prod);
            }
        }

        private void LoadProductToForm(Products p)
        {
            tbName.Text = p.Name;
            tbDescription.Text = p.Description;
            tbPrice.Text = p.Price.ToString();
            tbOldPrice.Text = p.OldPrice?.ToString() ?? "";
            tbQuantity.Text = p.Quantity.ToString();
            tbArticle.Text = p.Article;
            tbMaterial.Text = p.Material;
            tbSize.Text = p.Size;
            tbWeight.Text = p.Weight?.ToString() ?? "";

            cmbCategory.SelectedValue = p.CategoryId;
            cmbBrand.SelectedValue = p.BrandId ?? 0;
            cmbAgeGroup.SelectedValue = p.AgeGroupId ?? 0;

            chkIsAvailable.IsChecked = p.IsAvailable ?? true;
            chkIsNew.IsChecked = p.IsNew ?? false;
            chkIsHit.IsChecked = p.IsHit ?? false;

            var images = DBClass.connect.ProductImages
        .Where(pi => pi.ProductId == p.Id)
        .OrderBy(pi => pi.SortOrder)
        .Select(pi => new ProductImageViewModel
        {
            Id = pi.Id,
            ImageUrl = pi.ImageUrl,
            IsMain = pi.IsMain ?? false
        }).ToList();
            currentImages = images;
            lbImages.ItemsSource = null;      
            lbImages.ItemsSource = currentImages;
        }

        private void AddProduct_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string tempArticle = "TEMP_" + DateTime.Now.Ticks.ToString();

                currentProduct = new Products
                {
                    Name = "Новый товар",
                    CategoryId = 1,
                    Price = 0,
                    Quantity = 0,
                    IsAvailable = true,
                    IsNew = false,
                    IsHit = false,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                    Article = tempArticle   
                };
                DBClass.connect.Products.Add(currentProduct);
                DBClass.connect.SaveChanges();
                LoadProducts();
                lvProducts.SelectedItem = currentProduct;
            }
            catch (System.Data.Entity.Validation.DbEntityValidationException ex)
            {
                string errors = "";
                foreach (var validationErrors in ex.EntityValidationErrors)
                {
                    foreach (var validationError in validationErrors.ValidationErrors)
                    {
                        errors += $"Поле: {validationError.PropertyName} Ошибка: {validationError.ErrorMessage}\n";
                    }
                }
                MessageBox.Show($"Ошибка валидации:\n{errors}");
            }
        }

        private void SaveProduct_Click(object sender, RoutedEventArgs e)
        {
            if (currentProduct == null)
            {
                MessageBox.Show("Выберите товар");
                return;
            }

            if (string.IsNullOrWhiteSpace(tbName.Text))
            {
                MessageBox.Show("Введите название товара");
                return;
            }
            if (!decimal.TryParse(tbPrice.Text, out decimal price) || price < 0)
            {
                MessageBox.Show("Некорректная цена");
                return;
            }
            if (!int.TryParse(tbQuantity.Text, out int qty) || qty < 0)
            {
                MessageBox.Show("Некорректное количество");
                return;
            }

            currentProduct.Name = tbName.Text;
            currentProduct.Description = string.IsNullOrWhiteSpace(tbDescription.Text) ? null : tbDescription.Text;
            currentProduct.Price = price;
            currentProduct.OldPrice = string.IsNullOrWhiteSpace(tbOldPrice.Text) ? (decimal?)null : decimal.Parse(tbOldPrice.Text);
            currentProduct.Quantity = qty;
            currentProduct.Article = string.IsNullOrWhiteSpace(tbArticle.Text) ? null : tbArticle.Text;
            currentProduct.Material = string.IsNullOrWhiteSpace(tbMaterial.Text) ? null : tbMaterial.Text;
            currentProduct.Size = string.IsNullOrWhiteSpace(tbSize.Text) ? null : tbSize.Text;
            currentProduct.Weight = string.IsNullOrWhiteSpace(tbWeight.Text) ? (decimal?)null : decimal.Parse(tbWeight.Text);

            int catId = (int)cmbCategory.SelectedValue;
            currentProduct.CategoryId = catId == 0 ? 0 : catId;
            currentProduct.BrandId = (int)cmbBrand.SelectedValue;
            if (currentProduct.BrandId == 0) currentProduct.BrandId = null;
            currentProduct.AgeGroupId = (int)cmbAgeGroup.SelectedValue;
            if (currentProduct.AgeGroupId == 0) currentProduct.AgeGroupId = null;

            currentProduct.IsAvailable = chkIsAvailable.IsChecked;
            currentProduct.IsNew = chkIsNew.IsChecked;
            currentProduct.IsHit = chkIsHit.IsChecked;
            currentProduct.UpdatedAt = DateTime.Now;

            DBClass.connect.SaveChanges();

            var existingImages = DBClass.connect.ProductImages.Where(pi => pi.ProductId == currentProduct.Id).ToList();
            foreach (var img in existingImages)
                DBClass.connect.ProductImages.Remove(img);
            foreach (var viewImg in currentImages)
            {
                var newImg = new ProductImages
                {
                    ProductId = currentProduct.Id,
                    ImageUrl = viewImg.ImageUrl,
                    IsMain = viewImg.IsMain,
                    SortOrder = 0
                };
                DBClass.connect.ProductImages.Add(newImg);
            }
            DBClass.connect.SaveChanges();

            MessageBox.Show("Товар сохранён");
            LoadProducts();
        }

        private void DeleteProduct_Click(object sender, RoutedEventArgs e)
        {
            if (currentProduct == null) return;
            if (MessageBox.Show($"Удалить товар '{currentProduct.Name}'?", "Подтверждение", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                var images = DBClass.connect.ProductImages.Where(pi => pi.ProductId == currentProduct.Id).ToList();
                foreach (var img in images) DBClass.connect.ProductImages.Remove(img);

                var cartItems = DBClass.connect.CartItems.Where(ci => ci.ProductId == currentProduct.Id).ToList();
                foreach (var ci in cartItems) DBClass.connect.CartItems.Remove(ci);

                var favorites = DBClass.connect.Favorites.Where(f => f.ProductId == currentProduct.Id).ToList();
                foreach (var f in favorites) DBClass.connect.Favorites.Remove(f);

                var orderItems = DBClass.connect.OrderItems.Where(oi => oi.ProductId == currentProduct.Id).ToList();
                foreach (var oi in orderItems) DBClass.connect.OrderItems.Remove(oi);

                var reviews = DBClass.connect.Reviews.Where(r => r.ProductId == currentProduct.Id).ToList();
                foreach (var r in reviews) DBClass.connect.Reviews.Remove(r);

                var discountProducts = DBClass.connect.DiscountProducts.Where(dp => dp.ProductId == currentProduct.Id).ToList();
                foreach (var dp in discountProducts) DBClass.connect.DiscountProducts.Remove(dp);

                DBClass.connect.Products.Remove(currentProduct);
                DBClass.connect.SaveChanges();
                LoadProducts();
                ClearForm();
            }
        }

        private void AddImage_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog();
            ofd.Filter = "Image files|*.jpg;*.jpeg;*.png;*.gif;*.bmp";
            if (ofd.ShowDialog() == true)
            {
                string destFolder = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images");
                if (!Directory.Exists(destFolder)) Directory.CreateDirectory(destFolder);
                string fileName = Guid.NewGuid().ToString() + System.IO.Path.GetExtension(ofd.FileName);
                string destPath = System.IO.Path.Combine(destFolder, fileName);
                File.Copy(ofd.FileName, destPath);
                string relativePath = "/Images/" + fileName;
                currentImages.Add(new ProductImageViewModel
                {
                    Id = 0,
                    ImageUrl = relativePath,
                    IsMain = !currentImages.Any(i => i.IsMain)
                });
                lbImages.ItemsSource = null;
                lbImages.ItemsSource = currentImages;
            }
        }

        private void DeleteImage_Click(object sender, RoutedEventArgs e)
        {
            if (lbImages.SelectedItem is ProductImageViewModel selected)
            {
                currentImages.Remove(selected);
                lbImages.ItemsSource = null;
                lbImages.ItemsSource = currentImages;
            }
        }

        private void LbImages_SelectionChanged(object sender, SelectionChangedEventArgs e) { }

        private void ClearForm()
        {
            currentProduct = null;
            tbName.Text = "";
            tbDescription.Text = "";
            tbPrice.Text = "";
            tbOldPrice.Text = "";
            tbQuantity.Text = "";
            tbArticle.Text = "";
            tbMaterial.Text = "";
            tbSize.Text = "";
            tbWeight.Text = "";
            cmbCategory.SelectedIndex = 0;
            cmbBrand.SelectedIndex = 0;
            cmbAgeGroup.SelectedIndex = 0;
            chkIsAvailable.IsChecked = true;
            chkIsNew.IsChecked = false;
            chkIsHit.IsChecked = false;
            currentImages.Clear();
            lbImages.ItemsSource = null;
        }
    }

    public class ProductImageViewModel
    {
        public int Id { get; set; }
        public string ImageUrl { get; set; }
        public bool IsMain { get; set; }
    }
}
