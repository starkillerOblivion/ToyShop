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
    /// Логика взаимодействия для AdminAgeGroupsPage.xaml
    /// </summary>
    public partial class AdminAgeGroupsPage : Page
    {
        private AgeGroups currentGroup = null;

        public AdminAgeGroupsPage()
        {
            InitializeComponent();
            LoadAgeGroups();
        }

        private void LoadAgeGroups()
        {
            var list = DBClass.connect.AgeGroups.OrderBy(a => a.MinAge).ToList();
            lvAgeGroups.ItemsSource = list;
        }

        private void LvAgeGroups_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (lvAgeGroups.SelectedItem is AgeGroups ag)
            {
                currentGroup = ag;
                tbName.Text = ag.Name;
                tbMinAge.Text = ag.MinAge?.ToString() ?? "";
                tbMaxAge.Text = ag.MaxAge?.ToString() ?? "";
            }
        }

        private void AddAgeGroup_Click(object sender, RoutedEventArgs e)
        {
            var newGrp = new AgeGroups { Name = "Новая группа" };
            DBClass.connect.AgeGroups.Add(newGrp);
            DBClass.connect.SaveChanges();
            LoadAgeGroups();
            lvAgeGroups.SelectedItem = newGrp;
        }

        private void SaveAgeGroup_Click(object sender, RoutedEventArgs e)
        {
            if (currentGroup == null) return;
            currentGroup.Name = tbName.Text;
            if (int.TryParse(tbMinAge.Text, out int min))
                currentGroup.MinAge = min;
            if (int.TryParse(tbMaxAge.Text, out int max))
                currentGroup.MaxAge = max;
            DBClass.connect.SaveChanges();
            LoadAgeGroups();
        }

        private void DeleteAgeGroup_Click(object sender, RoutedEventArgs e)
        {
            if (currentGroup == null) return;
            bool hasProducts = DBClass.connect.Products.Any(p => p.AgeGroupId == currentGroup.Id);
            if (hasProducts)
            {
                MessageBox.Show("Нельзя удалить возрастную группу, используемую товарами");
                return;
            }
            DBClass.connect.AgeGroups.Remove(currentGroup);
            DBClass.connect.SaveChanges();
            LoadAgeGroups();
            ClearForm();
        }

        private void ClearForm()
        {
            currentGroup = null;
            tbName.Text = "";
            tbMinAge.Text = "";
            tbMaxAge.Text = "";
        }
    }
}
