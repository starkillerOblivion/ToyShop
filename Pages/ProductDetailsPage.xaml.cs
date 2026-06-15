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
    /// Логика взаимодействия для ProductDetailsPage.xaml
    /// </summary>
    public partial class ProductDetailsPage : Page
    {
        private int productId;
        private Products product;
        private List<ProductViewModel> alsoBoughtProducts;

        public ProductDetailsPage(int productId)
        {
            InitializeComponent();
            this.productId = productId;
            LoadProductData();
            LoadImages();
            //LoadAlsoBought();
            LoadReviews();
            CheckIfUserCanReview();
            CheckIfInFavorites();
        }

        private void LoadProductData()
        {
            product = DBClass.connect.Products.FirstOrDefault(p => p.Id == productId);
            if (product == null)
            {
                MessageBox.Show("Товар не найден");
                NavigationService?.GoBack();
                return;
            }

            tbName.Text = product.Name;
            var brand = DBClass.connect.Brands.FirstOrDefault(b => b.Id == product.BrandId);
            tbBrand.Text = brand?.Name ?? "Без бренда";
            tbArticle.Text = $"Артикул: {product.Article}";
            tbMaterial.Text = $"Материал: {product.Material}";
            tbSize.Text = $"Размер: {product.Size}";
            tbWeight.Text = $"Вес: {product.Weight} кг";
            tbQuantity.Text = $"Остаток: {product.Quantity} шт.";

            decimal discount = GetProductDiscount(productId);
            decimal finalPrice = product.Price;
            if (discount > 0)
                finalPrice = Math.Round(product.Price * (1 - discount / 100), 2);

            tbFinalPrice.Text = string.Format("{0:f2} ₽", finalPrice);
            if (discount > 0 || (product.OldPrice.HasValue && product.OldPrice.Value > 0))
            {
                decimal oldPriceToShow = product.OldPrice.HasValue && product.OldPrice.Value > 0
                    ? product.OldPrice.Value
                    : product.Price;
                tbOldPrice.Text = string.Format("{0:f2} ₽", oldPriceToShow);
                tbOldPrice.Visibility = Visibility.Visible;
            }
            else
                tbOldPrice.Visibility = Visibility.Collapsed;
        }

        private decimal GetProductDiscount(int productId)
        {
            var today = DateTime.Now;
            var activeDiscounts = DBClass.connect.Discounts
                .Where(d => d.IsActive == true && d.StartDate <= today && d.EndDate >= today)
                .ToList();

            foreach (var disc in activeDiscounts)
            {
                var dp = DBClass.connect.DiscountProducts.FirstOrDefault(d => d.DiscountId == disc.Id && d.ProductId == productId);
                if (dp != null)
                    return disc.DiscountPercent;

                var catDiscount = DBClass.connect.DiscountProducts
                    .FirstOrDefault(d => d.DiscountId == disc.Id && d.CategoryId == product.CategoryId);
                if (catDiscount != null)
                    return disc.DiscountPercent;
            }
            return 0;
        }

        private void LoadImages()
        {
            var images = DBClass.connect.ProductImages
        .Where(pi => pi.ProductId == productId)
        .OrderBy(pi => pi.SortOrder)
        .ToList();

            lbImages.ItemsSource = images;
            if (images.Any())
            {
                var mainImg = images.FirstOrDefault(i => i.IsMain == true) ?? images.First();
                imgMain.Source = GetBitmapImage(mainImg.ImageUrl);
            }
        }

        private void LbImages_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (lbImages.SelectedItem is ProductImages selected)
            {
                imgMain.Source = GetBitmapImage(selected.ImageUrl);
            }
        }

        private BitmapImage GetBitmapImage(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath))
                return null;
            try
            {
                string cleanPath = relativePath.TrimStart('/', '\\');
                string fullPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, cleanPath);
                if (System.IO.File.Exists(fullPath))
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(fullPath);
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                    bitmap.EndInit();
                    return bitmap;
                }
                return null;
            }
            catch
            {
                return null;
            }
        }
        //private void LoadAlsoBought()
        //{
        //    var ordersWithProduct = DBClass.connect.OrderItems
        //        .Where(oi => oi.ProductId == productId)
        //        .Select(oi => oi.OrderId)
        //        .Distinct()
        //        .ToList();

        //    var alsoProductIds = DBClass.connect.OrderItems
        //        .Where(oi => ordersWithProduct.Contains(oi.OrderId) && oi.ProductId != productId)
        //        .GroupBy(oi => oi.ProductId)
        //        .Select(g => new { ProductId = g.Key, Count = g.Count() })
        //        .OrderByDescending(x => x.Count)
        //        .Take(6)
        //        .Select(x => x.ProductId)
        //        .ToList();

        //    var products = DBClass.connect.Products
        //        .Where(p => alsoProductIds.Contains(p.Id) && p.IsAvailable == true)
        //        .ToList();

        //    var mainImages = DBClass.connect.ProductImages
        //        .Where(pi => pi.IsMain == true)
        //        .ToDictionary(pi => pi.ProductId, pi => pi.ImageUrl);

        //    alsoBoughtProducts = products.Select(p => new ProductViewModel
        //    {
        //        Id = p.Id,
        //        Name = p.Name,
        //        FinalPrice = p.Price,
        //        MainImageUrl = mainImages.ContainsKey(p.Id) ? mainImages[p.Id] : "/Images/noimage.png"
        //    }).ToList();

        //    icAlsoBought.ItemsSource = alsoBoughtProducts;
        //}

        private void LoadReviews()
        {
            var reviews = DBClass.connect.Reviews
                .Where(r => r.ProductId == productId && r.IsVisible == true)
                .OrderByDescending(r => r.CreatedAt)
                .ToList();

            var userIds = reviews.Select(r => r.UserId).Distinct().ToList();
            var users = DBClass.connect.Users
                .Where(u => userIds.Contains(u.Id))
                .ToDictionary(u => u.Id, u => u.FullName);

            var likes = DBClass.connect.ReviewLikes.ToList();

            var reviewViewModels = reviews.Select(r => new ReviewViewModel
            {
                Id = r.Id,
                UserName = users.ContainsKey(r.UserId) ? users[r.UserId] : "Пользователь",
                Rating = r.Rating,
                Comment = r.Comment,
                Advantages = r.Advantages,
                Disadvantages = r.Disadvantages,
                IsVerifiedPurchase = r.IsVerifiedPurchase == true,
                CreatedAt = r.CreatedAt ?? DateTime.Now,
                LikesCount = likes.Count(l => l.ReviewId == r.Id && l.IsLike == true),
                DislikesCount = likes.Count(l => l.ReviewId == r.Id && l.IsLike == false),
                HasAdvantages = !string.IsNullOrEmpty(r.Advantages),
                HasDisadvantages = !string.IsNullOrEmpty(r.Disadvantages)
            }).ToList();

            icReviews.ItemsSource = reviewViewModels;
        }

        private void CheckIfUserCanReview()
        {
            if (App.CurrentUser == null) return;

            var userOrderIds = DBClass.connect.Orders
                .Where(o => o.UserId == App.CurrentUser.Id)
                .Select(o => o.Id)
                .ToList();

            var hasPurchased = DBClass.connect.OrderItems
                .Any(oi => oi.ProductId == productId && userOrderIds.Contains(oi.OrderId));

            if (hasPurchased)
            {
                var alreadyReviewed = DBClass.connect.Reviews
                    .Any(r => r.ProductId == productId && r.UserId == App.CurrentUser.Id);
                if (!alreadyReviewed)
                    addReviewPanel.Visibility = Visibility.Visible;
            }
        }

        private void CheckIfInFavorites()
        {
            if (App.CurrentUser == null) return;
            var isFavorite = DBClass.connect.Favorites
                .Any(f => f.UserId == App.CurrentUser.Id && f.ProductId == productId);
            btnAddToFavorite.Content = isFavorite ? "❤ В избранном" : "♡ В избранное";
        }

        private void BtnAddToCart_Click(object sender, RoutedEventArgs e)
        {
            if (App.CurrentUser == null)
            {
                MessageBox.Show("Войдите, чтобы добавить товар в корзину");
                return;
            }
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

        private void BtnAddToFavorite_Click(object sender, RoutedEventArgs e)
        {
            if (App.CurrentUser == null)
            {
                MessageBox.Show("Войдите, чтобы добавить в избранное");
                return;
            }
            var existing = DBClass.connect.Favorites
                .FirstOrDefault(f => f.UserId == App.CurrentUser.Id && f.ProductId == productId);
            if (existing != null)
            {
                DBClass.connect.Favorites.Remove(existing);
                DBClass.connect.SaveChanges();
                btnAddToFavorite.Content = "♡ В избранное";
            }
            else
            {
                var fav = new Favorites { UserId = App.CurrentUser.Id, ProductId = productId, AddedDate = DateTime.Now };
                DBClass.connect.Favorites.Add(fav);
                DBClass.connect.SaveChanges();
                btnAddToFavorite.Content = "❤ В избранном";
            }
        }

        private void AddToCartFromAlso_Click(object sender, RoutedEventArgs e)
        {
            int id = (int)((Button)sender).Tag;
            if (App.CurrentUser == null)
            {
                MessageBox.Show("Войдите, чтобы добавить товар в корзину");
                return;
            }
            var cart = DBClass.connect.Carts.FirstOrDefault(c => c.UserId == App.CurrentUser.Id);
            if (cart == null)
            {
                cart = new Carts { UserId = App.CurrentUser.Id, CreatedAt = DateTime.Now };
                DBClass.connect.Carts.Add(cart);
                DBClass.connect.SaveChanges();
            }
            var ci = DBClass.connect.CartItems.FirstOrDefault(i => i.CartId == cart.Id && i.ProductId == id);
            if (ci != null) ci.Quantity++;
            else
            {
                ci = new CartItems { CartId = cart.Id, ProductId = id, Quantity = 1, AddedAt = DateTime.Now };
                DBClass.connect.CartItems.Add(ci);
            }
            DBClass.connect.SaveChanges();
            MessageBox.Show("Товар добавлен в корзину");
        }

        private void BtnSubmitReview_Click(object sender, RoutedEventArgs e)
        {
            if (App.CurrentUser == null) return;

            int rating = int.Parse(((ComboBoxItem)cmbRating.SelectedItem).Content.ToString());
            string comment = tbComment.Text.Trim();
            string advantages = tbAdvantages.Text.Trim();
            string disadvantages = tbDisadvantages.Text.Trim();

            var review = new Reviews
            {
                ProductId = productId,
                UserId = App.CurrentUser.Id,  
                Rating = rating,
                Comment = string.IsNullOrEmpty(comment) ? null : comment,
                Advantages = string.IsNullOrEmpty(advantages) ? null : advantages,
                Disadvantages = string.IsNullOrEmpty(disadvantages) ? null : disadvantages,
                IsVerifiedPurchase = true,
                CreatedAt = DateTime.Now,
                IsModerated = true,
                IsVisible = true
            };
            DBClass.connect.Reviews.Add(review);
            DBClass.connect.SaveChanges();
            MessageBox.Show("Отзыв добавлен. Спасибо!");
            addReviewPanel.Visibility = Visibility.Collapsed;
            LoadReviews();
        }

        private void BtnLike_Click(object sender, RoutedEventArgs e)
        {
            int reviewId = (int)((Button)sender).Tag;
            ProcessLike(reviewId, true);
        }

        private void BtnDislike_Click(object sender, RoutedEventArgs e)
        {
            int reviewId = (int)((Button)sender).Tag;
            ProcessLike(reviewId, false);
        }

        private void ProcessLike(int reviewId, bool isLike)
        {
            if (App.CurrentUser == null)
            {
                MessageBox.Show("Войдите, чтобы оценить отзыв");
                return;
            }
            var existing = DBClass.connect.ReviewLikes
                .FirstOrDefault(l => l.ReviewId == reviewId && l.UserId == App.CurrentUser.Id);
            if (existing != null)
            {
                if (existing.IsLike == isLike)
                {
                    DBClass.connect.ReviewLikes.Remove(existing);
                }
                else
                {
                    existing.IsLike = isLike;
                }
            }
            else
            {
                var like = new ReviewLikes
                {
                    ReviewId = reviewId,
                    UserId = App.CurrentUser.Id,
                    IsLike = isLike,
                    CreatedAt = DateTime.Now
                };
                DBClass.connect.ReviewLikes.Add(like);
            }
            DBClass.connect.SaveChanges();
            LoadReviews();
        }

        private void BtnAddToCompare_Click(object sender, RoutedEventArgs e)
        {
            if (App.CompareProductIds.Contains(productId))
            {
                MessageBox.Show("Товар уже добавлен для сравнения");
                return;
            }
            if (App.CompareProductIds.Count >= 4)
            {
                MessageBox.Show("Можно сравнить не более 4 товаров");
                return;
            }
            App.CompareProductIds.Add(productId);
            MessageBox.Show("Товар добавлен для сравнения. Перейдите на страницу сравнения.");
        }
    }

    public class ReviewViewModel
    {
        public int Id { get; set; }
        public string UserName { get; set; }
        public int Rating { get; set; }
        public string Comment { get; set; }
        public string Advantages { get; set; }
        public string Disadvantages { get; set; }
        public bool IsVerifiedPurchase { get; set; }
        public DateTime CreatedAt { get; set; }
        public int LikesCount { get; set; }
        public int DislikesCount { get; set; }
        public bool HasAdvantages { get; set; }
        public bool HasDisadvantages { get; set; }
    }
}