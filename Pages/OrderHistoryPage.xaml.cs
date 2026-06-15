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
    /// Логика взаимодействия для OrderHistoryPage.xaml
    /// </summary>
    public partial class OrderHistoryPage : Page
    {
        public OrderHistoryPage()
        {
            InitializeComponent();
            LoadOrders();
        }

        private void LoadOrders()
        {
            if (App.CurrentUser == null) return;

            var orders = DBClass.connect.Orders
                .Where(o => o.UserId == App.CurrentUser.Id)
                .OrderByDescending(o => o.CreatedAt)
                .ToList();

            var statuses = DBClass.connect.OrderStatuses.ToDictionary(s => s.Id, s => s);

            var orderViewModels = orders.Select(o => new OrderViewModel
            {
                Id = o.Id,
                OrderNumber = o.OrderNumber,
                CreatedAt = o.CreatedAt ?? DateTime.Now,
                TotalPrice = o.TotalPrice,
                StatusId = o.OrderStatusId,
                StatusName = statuses.ContainsKey(o.OrderStatusId) ? statuses[o.OrderStatusId].DisplayName : "Неизвестно",
                StatusColor = statuses.ContainsKey(o.OrderStatusId) ? statuses[o.OrderStatusId].ColorCode : "#000",
                CanCancel = CanOrderBeCancelled(o.OrderStatusId)
            }).ToList();

            lvOrders.ItemsSource = orderViewModels;
        }

        private bool CanOrderBeCancelled(int statusId)
        {
            var status = DBClass.connect.OrderStatuses.FirstOrDefault(s => s.Id == statusId);
            if (status == null) return false;
            string name = status.DisplayName.ToLower();
            return name != "доставлен" && name != "отменён" && name != "отменен";
        }

        private void CancelOrder_Click(object sender, RoutedEventArgs e)
        {
            int orderId = (int)((Button)sender).Tag;
            var order = DBClass.connect.Orders.FirstOrDefault(o => o.Id == orderId);
            if (order == null) return;

            if (!CanOrderBeCancelled(order.OrderStatusId))
            {
                MessageBox.Show("Этот заказ нельзя отменить.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show($"Вы уверены, что хотите отменить заказ №{order.OrderNumber}?",
                           "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result != MessageBoxResult.Yes) return;

            try
            {
                var cancelledStatus = DBClass.connect.OrderStatuses.FirstOrDefault(s => s.DisplayName == "Отменён");
                if (cancelledStatus == null)
                {
                    cancelledStatus = new OrderStatuses
                    {
                        DisplayName = "Отменён",
                        ColorCode = "#FF0000"
                    };
                    DBClass.connect.OrderStatuses.Add(cancelledStatus);
                    DBClass.connect.SaveChanges();
                }

                var orderItems = DBClass.connect.OrderItems.Where(oi => oi.OrderId == order.Id).ToList();
                foreach (var item in orderItems)
                {
                    var product = DBClass.connect.Products.FirstOrDefault(p => p.Id == item.ProductId);
                    if (product != null)
                    {
                        product.Quantity += item.Quantity;
                    }
                }

                order.OrderStatusId = cancelledStatus.Id;
                order.UpdatedAt = DateTime.Now;
                DBClass.connect.SaveChanges();

                MessageBox.Show($"Заказ №{order.OrderNumber} отменён.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                LoadOrders(); 
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при отмене заказа: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LvOrders_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (lvOrders.SelectedItem is OrderViewModel selected)
            {
                var orderItems = DBClass.connect.OrderItems
                    .Where(oi => oi.OrderId == selected.Id)
                    .Select(oi => new OrderItemDetailViewModel
                    {
                        ProductName = oi.ProductName,
                        Quantity = oi.Quantity,
                        TotalPrice = oi.TotalPrice
                    }).ToList();

                icOrderDetails.ItemsSource = orderItems;
                detailsPanel.Visibility = Visibility.Visible;
            }
            else
                detailsPanel.Visibility = Visibility.Collapsed;
        }
    }

    public class OrderViewModel
    {
        public int Id { get; set; }
        public string OrderNumber { get; set; }
        public DateTime CreatedAt { get; set; }
        public decimal TotalPrice { get; set; }
        public int StatusId { get; set; }      
        public string StatusName { get; set; }
        public string StatusColor { get; set; }
        public bool CanCancel { get; set; }      
    }

    public class OrderItemDetailViewModel
    {
        public string ProductName { get; set; }
        public int Quantity { get; set; }
        public decimal TotalPrice { get; set; }
    }
}
