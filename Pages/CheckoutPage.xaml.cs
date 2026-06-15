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
    /// Логика взаимодействия для CheckoutPage.xaml
    /// </summary>
    public partial class CheckoutPage : Page
    {
        private List<CheckoutItemViewModel> cartItems;
        private decimal subtotal = 0;
        private decimal deliveryPrice = 0;
        private int? selectedDeliveryId = null;
        private int? selectedPaymentId = null;

        public CheckoutPage()
        {
            InitializeComponent();
            LoadCartData();
            LoadDeliveryMethods();
            //LoadPaymentMethods();
            PrefillUserData();
            SetFixedPaymentMethod();
        }
        private void SetFixedPaymentMethod()
        {
            var cashMethod = DBClass.connect.PaymentMethods
                .FirstOrDefault(pm => pm.Name.Contains("Наличные") || pm.Name.Contains("При получении"));

            if (cashMethod == null)
            {
                cashMethod = new PaymentMethods { Name = "Наличные при получении" };
                DBClass.connect.PaymentMethods.Add(cashMethod);
                DBClass.connect.SaveChanges();
            }
            selectedPaymentId = cashMethod.Id;
        }
        private void LoadCartData()
        {
            if (App.CurrentUser == null)
            {
                MessageBox.Show("Необходимо войти в систему");
                NavigationService?.GoBack();
                return;
            }

            var cart = DBClass.connect.Carts.FirstOrDefault(c => c.UserId == App.CurrentUser.Id);
            if (cart == null)
            {
                MessageBox.Show("Корзина пуста");
                NavigationService?.GoBack();
                return;
            }

            var items = DBClass.connect.CartItems.Where(ci => ci.CartId == cart.Id).ToList();
            if (!items.Any())
            {
                MessageBox.Show("Корзина пуста");
                NavigationService?.GoBack();
                return;
            }

            var productIds = items.Select(i => i.ProductId).Distinct().ToList();
            var products = DBClass.connect.Products
                .Where(p => productIds.Contains(p.Id))
                .ToDictionary(p => p.Id, p => p);

            var today = DateTime.Now;
            // Материализуем активные скидки и связанные DiscountProducts на клиенте
            var activeDiscounts = DBClass.connect.Discounts
                .Where(d => d.IsActive == true && d.StartDate <= today && d.EndDate >= today)
                .ToList();

            var allDiscountProducts = DBClass.connect.DiscountProducts.ToList(); // загружаем все связи

            var productDiscounts = new Dictionary<int, decimal>();
            foreach (var disc in activeDiscounts)
            {
                var dpList = allDiscountProducts.Where(dp => dp.DiscountId == disc.Id).ToList();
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

            cartItems = new List<CheckoutItemViewModel>();
            subtotal = 0;
            foreach (var ci in items)
            {
                var prod = products[ci.ProductId];
                decimal discount = productDiscounts.ContainsKey(prod.Id) ? productDiscounts[prod.Id] : 0;
                decimal finalPrice = discount > 0 ? Math.Round(prod.Price * (1 - discount / 100), 2) : prod.Price;
                decimal total = finalPrice * ci.Quantity;
                subtotal += total;
                cartItems.Add(new CheckoutItemViewModel
                {
                    ProductName = prod.Name,
                    Quantity = ci.Quantity,
                    Price = finalPrice,
                    Total = total
                });
            }

            icOrderItems.ItemsSource = cartItems;
            tbSubtotal.Text = string.Format("{0:f2} ₽", subtotal);
            UpdateTotal();
        }

        private void LoadDeliveryMethods()
        {
            var methods = DBClass.connect.DeliveryMethods.ToList();
            lbDeliveryMethods.ItemsSource = methods;
        }

        //private void LoadPaymentMethods()
        //{
        //    var methods = DBClass.connect.PaymentMethods.ToList();
        //    lbPaymentMethods.ItemsSource = methods;
        //}

        private void PrefillUserData()
        {
            var user = App.CurrentUser;
            if (user != null)
            {
                tbRecipientName.Text = user.FullName;
                tbRecipientPhone.Text = user.Phone;
                tbDeliveryAddress.Text = user.Address;
            }
        }

        private void LbDeliveryMethods_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (lbDeliveryMethods.SelectedItem is DeliveryMethods selected)
            {
                selectedDeliveryId = selected.Id;
                deliveryPrice = selected.Price;
                tbDeliveryPrice.Text = string.Format("Стоимость доставки: {0:f2} ₽", deliveryPrice);
                tbDelivery.Text = string.Format("{0:f2} ₽", deliveryPrice);
                UpdateTotal();
            }
        }

        //private void LbPaymentMethods_SelectionChanged(object sender, SelectionChangedEventArgs e)
        //{
        //    if (lbPaymentMethods.SelectedItem is PaymentMethods selected)
        //        selectedPaymentId = selected.Id;
        //}

        private void UpdateTotal()
        {
            decimal total = subtotal + deliveryPrice;
            tbTotal.Text = string.Format("{0:f2} ₽", total);
        }

        private void BtnConfirmOrder_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(tbRecipientName.Text))
            {
                MessageBox.Show("Укажите получателя");
                return;
            }
            if (string.IsNullOrWhiteSpace(tbRecipientPhone.Text))
            {
                MessageBox.Show("Укажите телефон");
                return;
            }
            if (string.IsNullOrWhiteSpace(tbDeliveryAddress.Text))
            {
                MessageBox.Show("Укажите адрес доставки");
                return;
            }
            if (selectedDeliveryId == null)
            {
                MessageBox.Show("Выберите способ доставки");
                return;
            }
            //if (selectedPaymentId == null)
            //{
            //    MessageBox.Show("Выберите способ оплаты");
            //    return;
            //}

            try
            {
                string orderNumber = GenerateOrderNumber();

                var order = new Orders
                {
                    OrderNumber = orderNumber,
                    UserId = App.CurrentUser.Id,
                    DeliveryAddress = tbDeliveryAddress.Text.Trim(),
                    RecipientName = tbRecipientName.Text.Trim(),
                    RecipientPhone = tbRecipientPhone.Text.Trim(),
                    Comment = string.IsNullOrWhiteSpace(tbComment.Text) ? null : tbComment.Text.Trim(),
                    Subtotal = subtotal,
                    DeliveryPrice = deliveryPrice,
                    TotalPrice = subtotal + deliveryPrice,
                    OrderStatusId = 1, // "Новый"
                    DeliveryMethodId = selectedDeliveryId.Value,
                    PaymentMethodId = selectedPaymentId.Value,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                };

                DBClass.connect.Orders.Add(order);
                DBClass.connect.SaveChanges();

                var cart = DBClass.connect.Carts.First(c => c.UserId == App.CurrentUser.Id);
                var cartItemsDb = DBClass.connect.CartItems.Where(ci => ci.CartId == cart.Id).ToList();

                var today = DateTime.Now;
                var activeDiscounts = DBClass.connect.Discounts
                    .Where(d => d.IsActive == true && d.StartDate <= today && d.EndDate >= today)
                    .ToList();
                var allDiscountProducts = DBClass.connect.DiscountProducts.ToList();

                foreach (var ci in cartItemsDb)
                {
                    var product = DBClass.connect.Products.First(p => p.Id == ci.ProductId);
                    if (product.Quantity < ci.Quantity)
                    {
                        DBClass.connect.Orders.Remove(order);
                        DBClass.connect.SaveChanges();
                        MessageBox.Show($"Недостаточно товара '{product.Name}'. Доступно: {product.Quantity}");
                        return;
                    }

                    product.Quantity -= ci.Quantity;

                    decimal discount = GetProductDiscountSafe(product.Id, activeDiscounts, allDiscountProducts);
                    decimal finalPrice = discount > 0 ? Math.Round(product.Price * (1 - discount / 100), 2) : product.Price;

                    var orderItem = new OrderItems
                    {
                        OrderId = order.Id,
                        ProductId = product.Id,
                        ProductName = product.Name,
                        ProductPrice = finalPrice,
                        Quantity = ci.Quantity,
                        TotalPrice = finalPrice * ci.Quantity
                    };
                    DBClass.connect.OrderItems.Add(orderItem);
                }

                foreach (var ci in cartItemsDb)
                    DBClass.connect.CartItems.Remove(ci);

                DBClass.connect.SaveChanges();

                MessageBox.Show($"Заказ №{orderNumber} успешно оформлен!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                NavigationService?.Navigate(new CatalogPage());
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при оформлении заказа: {ex.Message}");
            }
        }

        private decimal GetProductDiscountSafe(int productId, List<Discounts> activeDiscounts, List<DiscountProducts> allDiscountProducts)
        {
            foreach (var disc in activeDiscounts)
            {
                var dp = allDiscountProducts.FirstOrDefault(d => d.DiscountId == disc.Id && d.ProductId == productId);
                if (dp != null)
                    return disc.DiscountPercent;
            }

            var product = DBClass.connect.Products.First(p => p.Id == productId);
            foreach (var disc in activeDiscounts)
            {
                var dp = allDiscountProducts.FirstOrDefault(d => d.DiscountId == disc.Id && d.CategoryId == product.CategoryId);
                if (dp != null)
                    return disc.DiscountPercent;
            }
            return 0;
        }

        private string GenerateOrderNumber()
        {
            string prefix = "ORD";
            string datePart = DateTime.Now.ToString("yyyyMMdd");
            var lastOrder = DBClass.connect.Orders
                .Where(o => o.OrderNumber.StartsWith(prefix + "-" + datePart))
                .OrderByDescending(o => o.OrderNumber)
                .FirstOrDefault();

            int nextNum = 1;
            if (lastOrder != null)
            {
                string[] parts = lastOrder.OrderNumber.Split('-');
                if (parts.Length == 3 && int.TryParse(parts[2], out int lastNum))
                    nextNum = lastNum + 1;
            }
            return $"{prefix}-{datePart}-{nextNum:D4}";
        }
    }

    public class CheckoutItemViewModel
    {
        public string ProductName { get; set; }
        public int Quantity { get; set; }
        public decimal Price { get; set; }
        public decimal Total { get; set; }
    }
}
