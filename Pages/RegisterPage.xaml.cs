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
    /// Логика взаимодействия для RegisterPage.xaml
    /// </summary>
    public partial class RegisterPage : Page
    {
        public RegisterPage()
        {
            InitializeComponent();
        }
        private void BtnRegister_Click(object sender, RoutedEventArgs e)
        {
            string email = tbEmail.Text.Trim();
            string fullName = tbFullName.Text.Trim();
            string phone = tbPhone.Text.Trim();
            string address = tbAddress.Text.Trim();
            DateTime? birthday = dpBirthday.SelectedDate;
            string password = pbPassword.Password;
            string confirm = pbConfirmPassword.Password;

            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(fullName) ||
                string.IsNullOrEmpty(phone) || string.IsNullOrEmpty(password))
            {
                tbError.Text = "Все поля со звёздочкой (*) обязательны";
                return;
            }

            if (password != confirm)
            {
                tbError.Text = "Пароли не совпадают";
                return;
            }

            if (DBClass.connect.Users.Any(u => u.Email == email))
            {
                tbError.Text = "Пользователь с таким Email уже существует";
                return;
            }
            if (!IsValidEmail(email))
            {
                tbError.Text = "Введите корректный email (должен содержать @)";
                return;
            }

            if (!IsValidPhone(phone))
            {
                tbError.Text = "Введите корректный номер телефона (допустимы цифры, +, -, скобки). Пример: +7 123 456-78-90";
                return;
            }
            var newUser = new Users
            {
                Email = email,
                PasswordHash = password, 
                FullName = fullName,
                Phone = phone,
                Address = string.IsNullOrEmpty(address) ? null : address,
                Birthday = birthday,
                RegistrationDate = DateTime.Now,
                IsActive = true,
                RoleId = 2 
            };

            DBClass.connect.Users.Add(newUser);
            DBClass.connect.SaveChanges();

            var newCart = new Carts
            {
                UserId = newUser.Id,
                CreatedAt = DateTime.Now,
                UpdatedAt = null
            };
            DBClass.connect.Carts.Add(newCart);
            DBClass.connect.SaveChanges();

            MessageBox.Show("Регистрация успешна! Теперь войдите.", "Успех",
                            MessageBoxButton.OK, MessageBoxImage.Information);
           var mainWindow = Application.Current.MainWindow as MainWindow;
            mainWindow?.SetMainFrameContent(new LoginPage());
        }

        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new LoginPage());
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

        public bool IsValidPhone(string phone)
        {
            if (string.IsNullOrWhiteSpace(phone))
                return false;
            return System.Text.RegularExpressions.Regex.IsMatch(phone, @"^[\+\d\s\-\(\)]{5,}$");
        }
    }
}