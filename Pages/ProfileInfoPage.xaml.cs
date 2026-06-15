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
    /// Логика взаимодействия для ProfileInfoPage.xaml
    /// </summary>
    public partial class ProfileInfoPage : Page
    {
        public ProfileInfoPage()
        {
            InitializeComponent();
            LoadUserData();
        }

        private void LoadUserData()
        {
            var user = App.CurrentUser;
            if (user == null) return;

            tbEmail.Text = user.Email;
            tbFullName.Text = user.FullName;
            tbPhone.Text = user.Phone;
            tbAddress.Text = user.Address;
            dpBirthday.SelectedDate = user.Birthday;
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (App.CurrentUser == null) return;

            string newPassword = pbNewPassword.Password;
            string confirm = pbConfirmPassword.Password;

            if (!string.IsNullOrEmpty(newPassword) && newPassword != confirm)
            {
                tbMessage.Text = "Пароли не совпадают";
                return;
            }

            var user = DBClass.connect.Users.First(u => u.Id == App.CurrentUser.Id);
            user.FullName = tbFullName.Text.Trim();
            user.Phone = tbPhone.Text.Trim();
            user.Address = string.IsNullOrWhiteSpace(tbAddress.Text) ? null : tbAddress.Text.Trim();
            user.Birthday = dpBirthday.SelectedDate;

            if (!string.IsNullOrEmpty(newPassword))
                user.PasswordHash = newPassword; 

            DBClass.connect.SaveChanges();

            App.CurrentUser = user;

            tbMessage.Text = "Данные успешно сохранены";
            pbNewPassword.Password = "";
            pbConfirmPassword.Password = "";
        }
    }
}
