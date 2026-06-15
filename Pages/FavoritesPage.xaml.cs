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
    /// Логика взаимодействия для FavoritesPage.xaml
    /// </summary>
    public partial class FavoritesPage : Page
    {
        public FavoritesPage()
        {
            InitializeComponent();
            Loaded += FavoritesPage_Loaded;
        }

        private void FavoritesPage_Loaded(object sender, RoutedEventArgs e)
        {
            LoadFavorites();
        }

        private void LoadFavorites()
        {
            try
            {
                if (App.CurrentUser == null)
                {
                    MessageBox.Show("Пользователь не авторизован");
                    return;
                }

                var favorites = DBClass.connect.Favorites
                    .Where(f => f.UserId == App.CurrentUser.Id)
                    .ToList();

                System.Diagnostics.Debug.WriteLine($"Найдено избранных записей: {favorites.Count}");

                if (!favorites.Any())
                {
                    icFavorites.ItemsSource = null;
                    tbEmpty.Visibility = Visibility.Visible;
                    return;
                }

                var productIds = favorites.Select(f => f.ProductId).ToList();
                var products = DBClass.connect.Products
                    .Where(p => productIds.Contains(p.Id))
                    .ToDictionary(p => p.Id, p => p);

                var mainImages = DBClass.connect.ProductImages
                    .Where(pi => pi.IsMain == true)
                    .ToDictionary(pi => pi.ProductId, pi => pi.ImageUrl);

                var viewModels = favorites.Select(f => new FavoriteViewModel
                {
                    Id = f.Id,
                    ProductId = f.ProductId,
                    ProductName = products.ContainsKey(f.ProductId) ? products[f.ProductId].Name : "Неизвестно",
                    Price = products.ContainsKey(f.ProductId) ? products[f.ProductId].Price : 0,
                    ImageUrl = mainImages.ContainsKey(f.ProductId) ? mainImages[f.ProductId] : "/Images/noimage.png"
                }).ToList();

                icFavorites.ItemsSource = viewModels;
                System.Diagnostics.Debug.WriteLine($"ViewModel count: {viewModels.Count}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки избранного: {ex.Message}");
            }
        }

        private void AddToCart_Click(object sender, RoutedEventArgs e)
        {
            if (App.CurrentUser == null)
            {
                MessageBox.Show("Войдите в систему");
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

        private void RemoveFavorite_Click(object sender, RoutedEventArgs e)
        {
            int favoriteId = (int)((Button)sender).Tag;
            var fav = DBClass.connect.Favorites.First(f => f.Id == favoriteId);
            DBClass.connect.Favorites.Remove(fav);
            DBClass.connect.SaveChanges();
            LoadFavorites();
        }
    }

    public class FavoriteViewModel
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public decimal Price { get; set; }
        public string ImageUrl { get; set; }
    }
}
