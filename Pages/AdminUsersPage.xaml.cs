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
    /// Логика взаимодействия для AdminUsersPage.xaml
    /// </summary>
    public partial class AdminUsersPage : Page
    {
        public List<Roles> Roles { get; set; }
        private List<UserViewModelAdmin> users;

        public AdminUsersPage()
        {
            InitializeComponent();
            LoadRoles();
            LoadUsers();
            DataContext = this;
        }

        private void LoadRoles()
        {
            Roles = DBClass.connect.Roles.ToList();
        }

        private void LoadUsers()
        {
            var list = DBClass.connect.Users.Select(u => new UserViewModelAdmin
            {
                Id = u.Id,
                Email = u.Email,
                FullName = u.FullName,
                Phone = u.Phone,
                IsActive = u.IsActive ?? true,
                RoleId = u.RoleId
            }).ToList();
            users = list;
            lvUsers.ItemsSource = users;
        }

        private void ActiveCheck_Click(object sender, RoutedEventArgs e)
        {
            var cb = sender as CheckBox;
            int userId = (int)cb.Tag;
            var user = DBClass.connect.Users.First(u => u.Id == userId);
            user.IsActive = cb.IsChecked;
            DBClass.connect.SaveChanges();
        }

        private void RoleCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var combo = sender as ComboBox;
            if (combo?.Tag is int userId && combo.SelectedItem is Roles newRole)
            {
                var user = DBClass.connect.Users.First(u => u.Id == userId);
                if (user.RoleId != newRole.Id)
                {
                    user.RoleId = newRole.Id;
                    DBClass.connect.SaveChanges();
                }
            }
        }
    }

    public class UserViewModelAdmin
    {
        public int Id { get; set; }
        public string Email { get; set; }
        public string FullName { get; set; }
        public string Phone { get; set; }
        public bool IsActive { get; set; }
        public int RoleId { get; set; }
    }
}
