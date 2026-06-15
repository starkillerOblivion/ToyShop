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
    /// Логика взаимодействия для AdminDiscountsPage.xaml
    /// </summary>
    public partial class AdminDiscountsPage : Page
    {
        private List<Discounts> allDiscounts;
        private Discounts currentDiscount = null;

        public AdminDiscountsPage()
        {
            InitializeComponent();
            LoadDiscounts();
            LoadProductsAndCategories();
            rbProduct.Checked += (s, e) => SwitchVisibility();
            rbCategory.Checked += (s, e) => SwitchVisibility();
        }

        private void LoadDiscounts()
        {
            allDiscounts = DBClass.connect.Discounts.OrderByDescending(d => d.Id).ToList();
            lvDiscounts.ItemsSource = allDiscounts;
        }

        private void LoadProductsAndCategories()
        {
            var products = DBClass.connect.Products.Select(p => new { p.Id, p.Name }).ToList();
            cmbProduct.ItemsSource = products;
            cmbProduct.DisplayMemberPath = "Name";
            cmbProduct.SelectedValuePath = "Id";

            var cats = DBClass.connect.Categories.Select(c => new { c.Id, c.Name }).ToList();
            cmbCategoryForDiscount.ItemsSource = cats;
            cmbCategoryForDiscount.DisplayMemberPath = "Name";
            cmbCategoryForDiscount.SelectedValuePath = "Id";
        }

        private void SwitchVisibility()
        {
            cmbProduct.Visibility = rbProduct.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            cmbCategoryForDiscount.Visibility = rbCategory.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        }

        private void LvDiscounts_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (lvDiscounts.SelectedItem is Discounts disc)
            {
                currentDiscount = disc;
                tbName.Text = disc.Name;
                tbDescription.Text = disc.Description;
                tbPercent.Text = disc.DiscountPercent.ToString();
                dpStart.SelectedDate = disc.StartDate;
                dpEnd.SelectedDate = disc.EndDate;
                chkActive.IsChecked = disc.IsActive ?? false;

                var linked = DBClass.connect.DiscountProducts.FirstOrDefault(dp => dp.DiscountId == disc.Id);
                if (linked != null)
                {
                    if (linked.ProductId.HasValue)
                    {
                        rbProduct.IsChecked = true;
                        cmbProduct.SelectedValue = linked.ProductId.Value;
                    }
                    else if (linked.CategoryId.HasValue)
                    {
                        rbCategory.IsChecked = true;
                        cmbCategoryForDiscount.SelectedValue = linked.CategoryId.Value;
                    }
                }
                SwitchVisibility();
            }
        }

        private void AddDiscount_Click(object sender, RoutedEventArgs e)
        {
            var newDisc = new Discounts
            {
                Name = "Новая скидка",
                DiscountPercent = 0,
                StartDate = DateTime.Now,
                EndDate = DateTime.Now.AddMonths(1),
                IsActive = true
            };
            DBClass.connect.Discounts.Add(newDisc);
            DBClass.connect.SaveChanges();
            LoadDiscounts();
            lvDiscounts.SelectedItem = newDisc;
        }

        private void SaveDiscount_Click(object sender, RoutedEventArgs e)
        {
            if (currentDiscount == null) return;
            if (!decimal.TryParse(tbPercent.Text, out decimal percent) || percent < 0 || percent > 100)
            {
                MessageBox.Show("Процент скидки от 0 до 100");
                return;
            }
            if (!dpStart.SelectedDate.HasValue || !dpEnd.SelectedDate.HasValue)
            {
                MessageBox.Show("Выберите даты начала и окончания");
                return;
            }

            currentDiscount.Name = tbName.Text;
            currentDiscount.Description = string.IsNullOrWhiteSpace(tbDescription.Text) ? null : tbDescription.Text;
            currentDiscount.DiscountPercent = percent;
            currentDiscount.StartDate = dpStart.SelectedDate.Value;
            currentDiscount.EndDate = dpEnd.SelectedDate.Value;
            currentDiscount.IsActive = chkActive.IsChecked;

            DBClass.connect.SaveChanges();

            var existing = DBClass.connect.DiscountProducts.FirstOrDefault(dp => dp.DiscountId == currentDiscount.Id);
            if (existing != null)
                DBClass.connect.DiscountProducts.Remove(existing);

            DiscountProducts newLink = null;
            if (rbProduct.IsChecked == true && cmbProduct.SelectedValue != null)
            {
                newLink = new DiscountProducts
                {
                    DiscountId = currentDiscount.Id,
                    ProductId = (int)cmbProduct.SelectedValue,
                    CategoryId = null
                };
            }
            else if (rbCategory.IsChecked == true && cmbCategoryForDiscount.SelectedValue != null)
            {
                newLink = new DiscountProducts
                {
                    DiscountId = currentDiscount.Id,
                    ProductId = null,
                    CategoryId = (int)cmbCategoryForDiscount.SelectedValue
                };
            }
            if (newLink != null)
                DBClass.connect.DiscountProducts.Add(newLink);

            DBClass.connect.SaveChanges();
            MessageBox.Show("Скидка сохранена");
            LoadDiscounts();
        }

        private void DeleteDiscount_Click(object sender, RoutedEventArgs e)
        {
            if (currentDiscount == null) return;
            if (MessageBox.Show("Удалить скидку?", "Подтверждение", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                var links = DBClass.connect.DiscountProducts.Where(dp => dp.DiscountId == currentDiscount.Id).ToList();
                foreach (var link in links)
                    DBClass.connect.DiscountProducts.Remove(link);
                DBClass.connect.Discounts.Remove(currentDiscount);
                DBClass.connect.SaveChanges();
                LoadDiscounts();
                ClearForm();
            }
        }

        private void ClearForm()
        {
            currentDiscount = null;
            tbName.Text = "";
            tbDescription.Text = "";
            tbPercent.Text = "";
            dpStart.SelectedDate = null;
            dpEnd.SelectedDate = null;
            chkActive.IsChecked = false;
            cmbProduct.SelectedValue = null;
            cmbCategoryForDiscount.SelectedValue = null;
        }
    }
}
