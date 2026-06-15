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
    /// Логика взаимодействия для SpecialOffersPage.xaml
    /// </summary>
    public partial class SpecialOffersPage : Page
    {
        private List<ProductViewModel> allProducts;
        private List<ProductViewModel> currentProducts;

        public SpecialOffersPage()
        {
            InitializeComponent();
            Loaded += SpecialOffersPage_Loaded;
        }

        private void SpecialOffersPage_Loaded(object sender, RoutedEventArgs e)
        {
            LoadAllProducts();
            Filter_Changed(null, null);
        }

        private void LoadAllProducts()
        {
            allProducts = new List<ProductViewModel>(); 

            try
            {
                var products = DBClass.connect.Products
                    .Where(p => p.IsAvailable == true)
                    .ToList();

                var mainImages = DBClass.connect.ProductImages
                    .Where(pi => pi.IsMain == true)
                    .ToDictionary(pi => pi.ProductId, pi => pi.ImageUrl);

                var brands = DBClass.connect.Brands.ToDictionary(b => b.Id, b => b.Name);

                var today = DateTime.Now;
                var activeDiscounts = DBClass.connect.Discounts
                    .Where(d => d.IsActive == true && d.StartDate <= today && d.EndDate >= today)
                    .ToList();

                var productDiscounts = new Dictionary<int, decimal>();
                foreach (var disc in activeDiscounts)
                {
                    var dpList = DBClass.connect.DiscountProducts.Where(dp => dp.DiscountId == disc.Id).ToList();
                    foreach (var dp in dpList)
                    {
                        if (dp.ProductId.HasValue)
                            productDiscounts[dp.ProductId.Value] = disc.DiscountPercent;
                        else if (dp.CategoryId.HasValue)
                        {
                            var prodsInCat = products.Where(p => p.CategoryId == dp.CategoryId.Value);
                            foreach (var p in prodsInCat)
                                if (!productDiscounts.ContainsKey(p.Id))
                                    productDiscounts[p.Id] = disc.DiscountPercent;
                        }
                    }
                }

                allProducts = products.Select(p => new ProductViewModel
                {
                    Id = p.Id,
                    Name = p.Name,
                    BrandName = p.BrandId.HasValue && brands.ContainsKey(p.BrandId.Value) ? brands[p.BrandId.Value] : "Без бренда",
                    Price = p.Price,
                    FinalPrice = p.Price,
                    HasDiscount = productDiscounts.ContainsKey(p.Id),
                    DiscountPercent = productDiscounts.ContainsKey(p.Id) ? productDiscounts[p.Id] : 0,
                    IsNew = p.IsNew == true,
                    IsHit = p.IsHit == true,
                    Views = p.Views ?? 0,
                    MainImageUrl = mainImages.ContainsKey(p.Id) ? mainImages[p.Id] : "/Images/noimage.png"
                }).ToList();

                foreach (var p in allProducts)
                    if (p.HasDiscount)
                        p.FinalPrice = Math.Round(p.Price * (1 - p.DiscountPercent / 100), 2);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки товаров: {ex.Message}");
                allProducts = new List<ProductViewModel>();
            }
        }

        private void Filter_Changed(object sender, RoutedEventArgs e)
        {
            if (icProducts == null) return;

            if (allProducts == null)
            {
                icProducts.ItemsSource = new List<ProductViewModel>();
                return;
            }

            if (rbHits.IsChecked == true)
            {
                currentProducts = allProducts.Where(p => p.IsHit).ToList();
                icProducts.ItemsSource = currentProducts;
            }
            else if (rbNews.IsChecked == true)
            {
                currentProducts = allProducts.Where(p => p.IsNew).ToList();
                icProducts.ItemsSource = currentProducts;
            }
            else if (rbPopular.IsChecked == true)
            {
                currentProducts = allProducts.OrderByDescending(p => p.Views).Take(20).ToList();
                icProducts.ItemsSource = currentProducts;
            }
            else if (rbBestSellers.IsChecked == true)
            {
                var topProductIds = DBClass.connect.OrderItems
                    .GroupBy(oi => oi.ProductId)
                    .Select(g => new { ProductId = g.Key, TotalSold = g.Sum(oi => oi.Quantity) })
                    .OrderByDescending(x => x.TotalSold)
                    .Take(20)
                    .Select(x => x.ProductId)
                    .ToList();

                currentProducts = allProducts.Where(p => topProductIds.Contains(p.Id)).ToList();
                icProducts.ItemsSource = currentProducts;
            }

            if (currentProducts == null || !currentProducts.Any())
                icProducts.ItemsSource = new List<ProductViewModel>();
        }

        private void AddToCart_Click(object sender, RoutedEventArgs e)
        {
            if (App.CurrentUser == null)
            {
                MessageBox.Show("Войдите, чтобы добавить товар в корзину");
                return;
            }
            int productId = (int)((Button)sender).Tag;
            var cart = DBClass.connect.Carts.FirstOrDefault(c => c.UserId == App.CurrentUser.Id);
            if (cart == null)
            {
                cart = new Carts { UserId = App.CurrentUser.Id, CreatedAt = DateTime.Now };
                DBClass.connect.Carts.Add(cart);
                DBClass.connect.SaveChanges();
            }
            var ci = DBClass.connect.CartItems.FirstOrDefault(i => i.CartId == cart.Id && i.ProductId == productId);
            if (ci != null)
                ci.Quantity++;
            else
            {
                ci = new CartItems { CartId = cart.Id, ProductId = productId, Quantity = 1, AddedAt = DateTime.Now };
                DBClass.connect.CartItems.Add(ci);
            }
            DBClass.connect.SaveChanges();
            MessageBox.Show("Товар добавлен в корзину");
        }
    }
}
