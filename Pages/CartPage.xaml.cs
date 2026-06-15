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
    /// Логика взаимодействия для CartPage.xaml
    /// </summary>
    public partial class CartPage : Page
    {
        private List<CartItemViewModel> cartItems;
        private int cartId;

        public CartPage()
        {
            InitializeComponent();
            LoadCart();
        }

        private void LoadCart()
        {
            if (App.CurrentUser == null)
            {
                MessageBox.Show("Войдите, чтобы просмотреть корзину");
                NavigationService?.GoBack();
                return;
            }

            var cart = DBClass.connect.Carts.FirstOrDefault(c => c.UserId == App.CurrentUser.Id);
            if (cart == null)
            {
                cart = new Carts { UserId = App.CurrentUser.Id, CreatedAt = DateTime.Now };
                DBClass.connect.Carts.Add(cart);
                DBClass.connect.SaveChanges();
            }
            cartId = cart.Id;

            var items = DBClass.connect.CartItems.Where(ci => ci.CartId == cartId).ToList();
            var productIds = items.Select(i => i.ProductId).Distinct().ToList();
            var products = DBClass.connect.Products
                .Where(p => productIds.Contains(p.Id))
                .ToDictionary(p => p.Id, p => p);
            var brands = DBClass.connect.Brands.ToDictionary(b => b.Id, b => b.Name);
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
                        var prodsInCat = products.Values.Where(p => p.CategoryId == dp.CategoryId.Value);
                        foreach (var p in prodsInCat)
                            if (!productDiscounts.ContainsKey(p.Id))
                                productDiscounts[p.Id] = disc.DiscountPercent;
                    }
                }
            }

            cartItems = new List<CartItemViewModel>();
            foreach (var ci in items)
            {
                var product = products[ci.ProductId];
                decimal discount = productDiscounts.ContainsKey(product.Id) ? productDiscounts[product.Id] : 0;
                decimal price = product.Price;
                decimal finalPrice = discount > 0 ? Math.Round(price * (1 - discount / 100), 2) : price;

                cartItems.Add(new CartItemViewModel
                {
                    Id = ci.Id,
                    ProductId = product.Id,
                    ProductName = product.Name,
                    BrandName = product.BrandId.HasValue && brands.ContainsKey(product.BrandId.Value) ? brands[product.BrandId.Value] : "Без бренда",
                    Quantity = ci.Quantity,
                    Price = price,
                    FinalPrice = finalPrice,
                    ImageUrl = mainImages.ContainsKey(product.Id) ? mainImages[product.Id] : "/Images/noimage.png",
                    MaxQuantity = product.Quantity
                });
            }

            icCartItems.ItemsSource = cartItems;
            UpdateTotal();
        }

        private void UpdateTotal()
        {
            decimal total = cartItems.Sum(ci => ci.FinalPrice * ci.Quantity);
            tbTotal.Text = string.Format("{0:f2} ₽", total);
        }

        private void IncreaseQuantity_Click(object sender, RoutedEventArgs e)
        {
            int cartItemId = (int)((Button)sender).Tag;
            var item = cartItems.First(i => i.Id == cartItemId);
            if (item.Quantity < item.MaxQuantity)
            {
                item.Quantity++;
                UpdateDatabaseQuantity(cartItemId, item.Quantity);
                UpdateTotal();
                RefreshItemDisplay();
            }
            else
                MessageBox.Show($"Недостаточно товара на складе. Доступно: {item.MaxQuantity} шт.");
        }

        private void DecreaseQuantity_Click(object sender, RoutedEventArgs e)
        {
            int cartItemId = (int)((Button)sender).Tag;
            var item = cartItems.First(i => i.Id == cartItemId);
            if (item.Quantity > 1)
            {
                item.Quantity--;
                UpdateDatabaseQuantity(cartItemId, item.Quantity);
                UpdateTotal();
                RefreshItemDisplay();
            }
        }

        private void Quantity_LostFocus(object sender, RoutedEventArgs e)
        {
            var tb = sender as TextBox;
            int cartItemId = (int)tb.Tag;
            var item = cartItems.First(i => i.Id == cartItemId);
            if (int.TryParse(tb.Text, out int newQty))
            {
                if (newQty < 1) newQty = 1;
                if (newQty > item.MaxQuantity)
                {
                    MessageBox.Show($"Максимум: {item.MaxQuantity} шт.");
                    newQty = item.MaxQuantity;
                }
                if (newQty != item.Quantity)
                {
                    item.Quantity = newQty;
                    UpdateDatabaseQuantity(cartItemId, newQty);
                    UpdateTotal();
                    RefreshItemDisplay();
                }
            }
            else
                tb.Text = item.Quantity.ToString();
        }

        private void UpdateDatabaseQuantity(int cartItemId, int newQuantity)
        {
            var cartItem = DBClass.connect.CartItems.First(ci => ci.Id == cartItemId);
            cartItem.Quantity = newQuantity;
            DBClass.connect.SaveChanges();
        }

        private void RefreshItemDisplay()
        {
            icCartItems.ItemsSource = null;
            icCartItems.ItemsSource = cartItems;
        }

        private void RemoveItem_Click(object sender, RoutedEventArgs e)
        {
            int cartItemId = (int)((Button)sender).Tag;
            var item = DBClass.connect.CartItems.First(ci => ci.Id == cartItemId);
            DBClass.connect.CartItems.Remove(item);
            DBClass.connect.SaveChanges();
            cartItems.RemoveAll(i => i.Id == cartItemId);
            RefreshItemDisplay();
            UpdateTotal();
            if (cartItems.Count == 0)
                MessageBox.Show("Корзина пуста");
        }

        private void BtnCheckout_Click(object sender, RoutedEventArgs e)
        {
            if (cartItems.Count == 0)
            {
                MessageBox.Show("Корзина пуста");
                return;
            }
            NavigationService?.Navigate(new CheckoutPage());
        }
    }

    public class CartItemViewModel
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public string BrandName { get; set; }
        public int Quantity { get; set; }
        public decimal Price { get; set; }
        public decimal FinalPrice { get; set; }
        public string ImageUrl { get; set; }
        public int MaxQuantity { get; set; }
        public decimal TotalPrice => FinalPrice * Quantity;
    }
}