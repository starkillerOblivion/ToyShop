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
using ToyShop.Windows;

namespace ToyShop.Pages
{
    /// <summary>
    /// Логика взаимодействия для ComparePage.xaml
    /// </summary>
    public partial class ComparePage : Page
    {
        private List<CompareViewModel> compareItems = new List<CompareViewModel>();

        public ComparePage()
        {
            InitializeComponent();
            LoadCompareData();
        }

        private void LoadCompareData()
        {
            var ids = App.CompareProductIds.Distinct().Take(4).ToList();
            if (!ids.Any())
            {
                icCompareItems.ItemsSource = null;
                tbInfo.Text = "0 / 4 товаров. Добавьте товары для сравнения.";
                return;
            }

            var products = DBClass.connect.Products
                .Where(p => ids.Contains(p.Id))
                .ToList();

            var brands = DBClass.connect.Brands.ToDictionary(b => b.Id, b => b.Name);
            var ageGroups = DBClass.connect.AgeGroups.ToDictionary(a => a.Id, a => a.Name);
            var mainImages = DBClass.connect.ProductImages
                .Where(pi => pi.IsMain == true)
                .ToDictionary(pi => pi.ProductId, pi => pi.ImageUrl);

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

            var ratings = DBClass.connect.Reviews
                .Where(r => r.IsVisible == true)
                .GroupBy(r => r.ProductId)
                .Select(g => new { ProductId = g.Key, AvgRating = g.Average(r => r.Rating), Count = g.Count() })
                .ToDictionary(x => x.ProductId, x => new { x.AvgRating, x.Count });

            compareItems = products.Select(p => new CompareViewModel
            {
                Id = p.Id,
                Name = p.Name,
                BrandName = p.BrandId.HasValue && brands.ContainsKey(p.BrandId.Value) ? brands[p.BrandId.Value] : "Без бренда",
                Price = p.Price,
                HasDiscount = productDiscounts.ContainsKey(p.Id),
                DiscountPercent = productDiscounts.ContainsKey(p.Id) ? productDiscounts[p.Id] : 0,
                OldPrice = p.OldPrice ?? 0,
                Material = p.Material ?? "—",
                Size = p.Size ?? "—",
                Weight = p.Weight.HasValue ? $"{p.Weight} кг" : "—",
                AgeGroup = p.AgeGroupId.HasValue && ageGroups.ContainsKey(p.AgeGroupId.Value) ? ageGroups[p.AgeGroupId.Value] : "—",
                Quantity = p.Quantity,
                Rating = ratings.ContainsKey(p.Id) ? Math.Round(ratings[p.Id].AvgRating, 1).ToString() : "Нет оценок",
                ReviewCount = ratings.ContainsKey(p.Id) ? ratings[p.Id].Count.ToString() : "0",
                ImageUrl = mainImages.ContainsKey(p.Id) ? mainImages[p.Id] : "/Images/noimage.png"
            }).ToList();

            foreach (var c in compareItems)
            {
                if (c.HasDiscount)
                    c.FinalPrice = Math.Round(c.Price * (1 - c.DiscountPercent / 100), 2);
                else
                    c.FinalPrice = c.Price;
                c.HasOldPrice = c.OldPrice > 0 && !c.HasDiscount;
            }

            icCompareItems.ItemsSource = compareItems;
            tbInfo.Text = $"{compareItems.Count} / 4 товаров";
        }

        private void RemoveCompare_Click(object sender, RoutedEventArgs e)
        {
            int productId = (int)((Button)sender).Tag;
            App.CompareProductIds.Remove(productId);
            LoadCompareData();
        }

        private void BtnAddProduct_Click(object sender, RoutedEventArgs e)
        {
            if (App.CompareProductIds.Count >= 4)
            {
                MessageBox.Show("Можно сравнить не более 4 товаров");
                return;
            }
            var selectWindow = new SelectProductForCompareWindow();
            selectWindow.ShowDialog();
            LoadCompareData();
        }

        private void BtnClearAll_Click(object sender, RoutedEventArgs e)
        {
            App.CompareProductIds.Clear();
            LoadCompareData();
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

    public class CompareViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string BrandName { get; set; }
        public decimal Price { get; set; }
        public decimal FinalPrice { get; set; }
        public bool HasDiscount { get; set; }
        public decimal DiscountPercent { get; set; }
        public decimal OldPrice { get; set; }
        public bool HasOldPrice { get; set; }
        public string Material { get; set; }
        public string Size { get; set; }
        public string Weight { get; set; }
        public string AgeGroup { get; set; }
        public int Quantity { get; set; }
        public string Rating { get; set; }
        public string ReviewCount { get; set; }
        public string ImageUrl { get; set; }
    }
}
