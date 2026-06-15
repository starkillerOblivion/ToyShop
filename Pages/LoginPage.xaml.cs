using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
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
    /// Логика взаимодействия для LoginPage.xaml
    /// </summary>
    public partial class LoginPage : Page
    {
        public LoginPage()
        {
            InitializeComponent();
        }
        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            string login = tbLogin.Text.Trim();
            string password = pbPassword.Password;

            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
            {
                tbError.Text = "Заполните все поля";
                return;
            }
            if (!IsValidEmail(login))
            {
                tbError.Text = "Логин должен быть email (например, user@example.com)";
                return;
            }
            var user = DBClass.connect.Users
                .FirstOrDefault(u => u.Email == login);

            if (user == null)
            {
                tbError.Text = "Неверный email или пароль";
                return;
            }

            if (user.PasswordHash != password)
            {
                tbError.Text = "Неверный email или пароль";
                return;
            }

            if (user.IsActive != true)
            {
                tbError.Text = "Аккаунт заблокирован";
                return;
            }

            App.CurrentUser = user;
            App.CurrentUserRole = DBClass.connect.Roles.FirstOrDefault(r => r.Id == user.RoleId)?.Name;

            var mainWindow = Application.Current.MainWindow as MainWindow;
            if (mainWindow != null)
            {
                mainWindow.SetMainFrameContent(new CatalogPage());
            }
            else
            {
                var newMainWindow = new MainWindow();
                newMainWindow.Show();
            }
        }

        private void BtnRegister_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new RegisterPage());
        }
        public bool IsValidEmail(string email)
        {
            try
            {
                var addr = new System.Net.Mail.MailAddress(email);
                return addr.Address == email;
            }
            catch
            {
                return false;
            }
        }
    }
}