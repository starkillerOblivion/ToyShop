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
    /// Логика взаимодействия для AdminOrdersPage.xaml
    /// </summary>
    public partial class AdminOrdersPage : Page
    {
        private List<OrderStatuses> statuses;
        private List<Users> users;
        private List<OrderViewModelAdmin> allOrders;

        public AdminOrdersPage()
        {
            InitializeComponent();
            LoadStatuses();
            LoadUsers();
            LoadOrders();
            cmbOrderStatus.ItemsSource = statuses;
            cmbOrderStatus.DisplayMemberPath = "DisplayName";
            cmbOrderStatus.SelectedValuePath = "Id";
        }

        private void LoadStatuses()
        {
            statuses = DBClass.connect.OrderStatuses.ToList();
            var allStatuses = new List<OrderStatuses> { new OrderStatuses { Id = 0, DisplayName = "Все статусы" } };
            allStatuses.AddRange(statuses);
            cmbStatus.ItemsSource = allStatuses;
            cmbStatus.SelectedValuePath = "Id";
            cmbStatus.DisplayMemberPath = "DisplayName";
            cmbStatus.SelectedValue = 0;
        }

        private void LoadUsers()
        {
            users = DBClass.connect.Users.ToList();
            var allUsers = new List<Users> { new Users { Id = 0, FullName = "Все пользователи" } };
            allUsers.AddRange(users);
            cmbUser.ItemsSource = allUsers;
            cmbUser.SelectedValuePath = "Id";
            cmbUser.DisplayMemberPath = "FullName";
            cmbUser.SelectedValue = 0;
        }

        private void LoadOrders()
        {
            var orders = DBClass.connect.Orders.ToList();
            var usersDict = DBClass.connect.Users.ToDictionary(u => u.Id, u => u.FullName);
            allOrders = orders.Select(o => new OrderViewModelAdmin
            {
                Id = o.Id,
                OrderNumber = o.OrderNumber,
                CreatedAt = o.CreatedAt ?? DateTime.Now,
                UserId = o.UserId,          
                UserName = usersDict.ContainsKey(o.UserId) ? usersDict[o.UserId] : "Неизвестно",
                TotalPrice = o.TotalPrice,
                StatusId = o.OrderStatusId
            }).OrderByDescending(o => o.CreatedAt).ToList();

            ApplyFilters();
        }

        private void ApplyFilters()
        {
            if (allOrders == null)
            {
                lvOrders.ItemsSource = null;
                return;
            }

            var filtered = allOrders.AsEnumerable();

            if (cmbStatus.SelectedValue != null && int.TryParse(cmbStatus.SelectedValue.ToString(), out int statusId) && statusId != 0)
                filtered = filtered.Where(o => o.StatusId == statusId);

            if (cmbUser.SelectedValue != null && int.TryParse(cmbUser.SelectedValue.ToString(), out int userId) && userId != 0)
                filtered = filtered.Where(o => o.UserId == userId);

            if (dpFrom.SelectedDate.HasValue)
                filtered = filtered.Where(o => o.CreatedAt.Date >= dpFrom.SelectedDate.Value.Date);
            if (dpTo.SelectedDate.HasValue)
                filtered = filtered.Where(o => o.CreatedAt.Date <= dpTo.SelectedDate.Value.Date);

            lvOrders.ItemsSource = filtered.ToList();
            lvOrders.SelectedItem = null;
            detailsPanel.Visibility = Visibility.Collapsed;
        }

        private void CmbStatus_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyFilters();
        private void CmbUser_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyFilters();
        private void DateFilter_Changed(object sender, SelectionChangedEventArgs e) => ApplyFilters();
        private void BtnResetFilter_Click(object sender, RoutedEventArgs e)
        {
            cmbStatus.SelectedValue = 0;
            cmbUser.SelectedValue = 0;
            dpFrom.SelectedDate = null;
            dpTo.SelectedDate = null;
            ApplyFilters();
        }

        private void LvOrders_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (lvOrders.SelectedItem is OrderViewModelAdmin selected)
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

                var currentStatus = statuses.FirstOrDefault(s => s.Id == selected.StatusId);
                if (currentStatus != null)
                    cmbOrderStatus.SelectedValue = currentStatus.Id;
            }
            else
            {
                detailsPanel.Visibility = Visibility.Collapsed;
            }
        }

        private void BtnChangeStatus_Click(object sender, RoutedEventArgs e)
        {
            if (lvOrders.SelectedItem is OrderViewModelAdmin selected && cmbOrderStatus.SelectedItem is OrderStatuses newStatus)
            {
                var order = DBClass.connect.Orders.FirstOrDefault(o => o.Id == selected.Id);
                if (order != null)
                {
                    order.OrderStatusId = newStatus.Id;
                    order.UpdatedAt = DateTime.Now;
                    DBClass.connect.SaveChanges();
                    LoadOrders(); 
                    MessageBox.Show("Статус заказа изменён", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            else
            {
                MessageBox.Show("Выберите заказ и новый статус", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }

    public class OrderViewModelAdmin
    {
        public int Id { get; set; }
        public string OrderNumber { get; set; }
        public DateTime CreatedAt { get; set; }
        public int UserId { get; set; }     
        public string UserName { get; set; }
        public decimal TotalPrice { get; set; }
        public int StatusId { get; set; }
    }

    //public class OrderItemDetailViewModel
    //{
    //    public string ProductName { get; set; }
    //    public int Quantity { get; set; }
    //    public decimal TotalPrice { get; set; }
    //}
}
