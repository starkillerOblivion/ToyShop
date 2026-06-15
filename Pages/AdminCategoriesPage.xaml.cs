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
    /// Логика взаимодействия для AdminCategoriesPage.xaml
    /// </summary>
    public partial class AdminCategoriesPage : Page
    {
        private List<Categories> allCategories;
        private Categories currentCategory = null;

        public AdminCategoriesPage()
        {
            InitializeComponent();
            LoadCategories();
        }

        private void LoadCategories()
        {
            allCategories = DBClass.connect.Categories.OrderBy(c => c.SortOrder).ToList();
            BuildTree();
            LoadParentCombo();
        }

        private void BuildTree()
        {
            tvCategories.Items.Clear();
            var roots = allCategories.Where(c => c.ParentCategoryId == null).OrderBy(c => c.SortOrder);
            foreach (var root in roots)
                tvCategories.Items.Add(CreateTreeItem(root));
        }

        private TreeViewItem CreateTreeItem(Categories cat)
        {
            var item = new TreeViewItem();
            item.Header = cat.Name;
            item.Tag = cat;
            var children = allCategories.Where(c => c.ParentCategoryId == cat.Id).OrderBy(c => c.SortOrder);
            foreach (var child in children)
                item.Items.Add(CreateTreeItem(child));
            return item;
        }

        private void LoadParentCombo()
        {
            var parents = new List<Categories> { new Categories { Id = 0, Name = "Нет (корневая)" } };
            parents.AddRange(allCategories);
            cmbParent.ItemsSource = parents;
            cmbParent.SelectedValuePath = "Id";
            cmbParent.DisplayMemberPath = "Name";
        }

        private void TvCategories_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            if (tvCategories.SelectedItem is TreeViewItem selectedItem && selectedItem.Tag is Categories cat)
            {
                currentCategory = cat;
                tbName.Text = cat.Name;
                tbSortOrder.Text = cat.SortOrder?.ToString() ?? "0";
                tbIconUrl.Text = cat.IconUrl;
                cmbParent.SelectedValue = cat.ParentCategoryId ?? 0;
            }
        }

        private void AddCategory_Click(object sender, RoutedEventArgs e)
        {
            var newCat = new Categories
            {
                Name = "Новая категория",
                SortOrder = 0,
                ParentCategoryId = null
            };
            DBClass.connect.Categories.Add(newCat);
            DBClass.connect.SaveChanges();
            LoadCategories();
            var newItem = allCategories.First(c => c.Id == newCat.Id);
            //tvCategories.SelectedItem = FindTreeItem(tvCategories.Items, newItem);
        }

        private TreeViewItem FindTreeItem(ItemCollection items, Categories target)
        {
            foreach (TreeViewItem item in items)
            {
                if (item.Tag == target) return item;
                var found = FindTreeItem(item.Items, target);
                if (found != null) return found;
            }
            return null;
        }

        private void SaveCategory_Click(object sender, RoutedEventArgs e)
        {
            if (currentCategory == null) return;
            currentCategory.Name = tbName.Text;
            int? parentId = (int?)cmbParent.SelectedValue;
            if (parentId == 0) parentId = null;
            if (parentId.HasValue && IsDescendant(parentId.Value, currentCategory.Id))
            {
                MessageBox.Show("Нельзя сделать категорию потомком самой себя");
                return;
            }
            currentCategory.ParentCategoryId = parentId;
            if (int.TryParse(tbSortOrder.Text, out int sort))
                currentCategory.SortOrder = sort;
            else currentCategory.SortOrder = 0;
            currentCategory.IconUrl = string.IsNullOrWhiteSpace(tbIconUrl.Text) ? null : tbIconUrl.Text;
            DBClass.connect.SaveChanges();
            LoadCategories();
        }

        private bool IsDescendant(int parentId, int childId)
        {
            if (parentId == childId) return true;
            var parent = allCategories.FirstOrDefault(c => c.Id == parentId);
            if (parent == null) return false;
            return IsDescendant(parent.ParentCategoryId ?? 0, childId);
        }

        private void DeleteCategory_Click(object sender, RoutedEventArgs e)
        {
            if (currentCategory == null) return;
            bool hasProducts = DBClass.connect.Products.Any(p => p.CategoryId == currentCategory.Id);
            if (hasProducts)
            {
                MessageBox.Show("Нельзя удалить категорию, содержащую товары");
                return;
            }
            bool hasChildren = allCategories.Any(c => c.ParentCategoryId == currentCategory.Id);
            if (hasChildren)
            {
                MessageBox.Show("Сначала удалите или переназначьте подкатегории");
                return;
            }
            DBClass.connect.Categories.Remove(currentCategory);
            DBClass.connect.SaveChanges();
            LoadCategories();
            ClearForm();
        }

        private void ClearForm()
        {
            currentCategory = null;
            tbName.Text = "";
            tbSortOrder.Text = "";
            tbIconUrl.Text = "";
            cmbParent.SelectedValue = 0;
        }
    }
}
