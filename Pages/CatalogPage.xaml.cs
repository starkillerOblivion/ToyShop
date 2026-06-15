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
    /// Логика взаимодействия для CatalogPage.xaml
    /// </summary>
    public partial class CatalogPage : Page
    {
        private List<ProductViewModel> allProducts = new List<ProductViewModel>();
        private List<ProductViewModel> filteredProducts;
        private int currentPage = 1;
        private const int pageSize = 12;

        private List<Categories> categories;
        private List<Brands> brands;
        private List<AgeGroups> ageGroups;

        public CatalogPage()
        {
            InitializeComponent();
            LoadFilterData();
            LoadProducts(); 
            ApplyFiltersAndPaging(); 
        }

        private void LoadFilterData()
        {
            categories = DBClass.connect.Categories.OrderBy(c => c.SortOrder).ToList();
            categories.Insert(0, new Categories { Id = 0, Name = "Все категории" });
            cmbCategory.ItemsSource = categories;
            cmbCategory.SelectedIndex = 0;

            brands = DBClass.connect.Brands.ToList();
            brands.Insert(0, new Brands { Id = 0, Name = "Все бренды" });
            cmbBrand.ItemsSource = brands;
            cmbBrand.SelectedIndex = 0;

            ageGroups = DBClass.connect.AgeGroups.ToList();
            ageGroups.Insert(0, new AgeGroups { Id = 0, Name = "Все возрастные группы" });
            cmbAgeGroup.ItemsSource = ageGroups;
            cmbAgeGroup.SelectedIndex = 0;
        }

        private void LoadProducts()
        {
            var products = DBClass.connect.Products
                .Where(p => p.IsAvailable == true)
                .ToList();

            var mainImages = DBClass.connect.ProductImages
                .Where(pi => pi.IsMain == true)
                .ToDictionary(pi => pi.ProductId, pi => pi.ImageUrl);

            var brandsDict = DBClass.connect.Brands.ToDictionary(b => b.Id, b => b.Name);

            var today = DateTime.Now;
            var activeDiscounts = DBClass.connect.Discounts
                .Where(d => d.IsActive == true && d.StartDate <= today && d.EndDate >= today)
                .ToList();

            var productDiscounts = new Dictionary<int, decimal>();
            foreach (var disc in activeDiscounts)
            {
                var dpList = DBClass.connect.DiscountProducts.Where(dp => dp.DiscountId == disc.Id).ToList();
                foreach (var dp in dpList)
                {
                    if (dp.ProductId.HasValue)
                        productDiscounts[dp.ProductId.Value] = disc.DiscountPercent;
                    else if (dp.CategoryId.HasValue)
                    {
                        var prodsInCat = products.Where(p => p.CategoryId == dp.CategoryId.Value);
                        foreach (var p in prodsInCat)
                            if (!productDiscounts.ContainsKey(p.Id))
                                productDiscounts[p.Id] = disc.DiscountPercent;
                    }
                }
            }

            allProducts = products.Select(p => new ProductViewModel
            {
                Id = p.Id,
                Name = p.Name,
                BrandName = p.BrandId.HasValue && brandsDict.ContainsKey(p.BrandId.Value) ? brandsDict[p.BrandId.Value] : "Без бренда",
                BrandId = p.BrandId ?? 0,
                CategoryId = p.CategoryId,
                AgeGroupId = p.AgeGroupId ?? 0,
                Price = p.Price,
                OriginalPrice = p.Price,
                Views = p.Views ?? 0,
                CreatedAt = p.CreatedAt ?? DateTime.Now,
                MainImageUrl = mainImages.ContainsKey(p.Id) ? mainImages[p.Id] : "/Images/noimage.png",
                HasDiscount = productDiscounts.ContainsKey(p.Id),
                DiscountPercent = productDiscounts.ContainsKey(p.Id) ? productDiscounts[p.Id] : 0,
                IsNew = p.IsNew == true,
                IsHit = p.IsHit == true
            }).ToList();

            foreach (var p in allProducts)
            {
                if (p.HasDiscount)
                    p.FinalPrice = Math.Round(p.Price * (1 - p.DiscountPercent / 100), 2);
                else
                    p.FinalPrice = p.Price;
            }
        }

        private void ApplyFiltersAndPaging()
        {
            if (allProducts == null || allProducts.Count == 0)
            {
                icProducts.ItemsSource = null;
                tbPageInfo.Text = "Страница 0 из 0";
                btnPrev.IsEnabled = false;
                btnNext.IsEnabled = false;
                return;
            }

            IEnumerable<ProductViewModel> query = allProducts;

            string search = tbSearch.Text.Trim();
            if (!string.IsNullOrEmpty(search))
                query = query.Where(p => p.Name.ToLower().Contains(search.ToLower()));

            if (cmbCategory.SelectedItem is Categories cat && cat.Id != 0)
            {
                var allCatIds = GetAllSubCategoryIds(cat.Id);
                query = query.Where(p => allCatIds.Contains(p.CategoryId));
            }

            if (cmbBrand.SelectedItem is Brands brand && brand.Id != 0)
                query = query.Where(p => p.BrandId == brand.Id);

            if (cmbAgeGroup.SelectedItem is AgeGroups age && age.Id != 0)
                query = query.Where(p => p.AgeGroupId == age.Id);

            if (decimal.TryParse(tbMinPrice.Text, out decimal minPrice))
                query = query.Where(p => p.FinalPrice >= minPrice);
            if (decimal.TryParse(tbMaxPrice.Text, out decimal maxPrice))
                query = query.Where(p => p.FinalPrice <= maxPrice);

            if (chkNew.IsChecked == true)
                query = query.Where(p => p.IsNew);
            if (chkHit.IsChecked == true)
                query = query.Where(p => p.IsHit);

            string sort = (cmbSort.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "default";
            switch (sort)
            {
                case "price_asc":
                    query = query.OrderBy(p => p.FinalPrice);
                    break;
                case "price_desc":
                    query = query.OrderByDescending(p => p.FinalPrice);
                    break;
                //case "new":
                //    query = query.OrderByDescending(p => p.CreatedAt);
                //    break;
                //case "popular":
                //    query = query.OrderByDescending(p => p.Views);
                //    break;
                default:
                    query = query.OrderBy(p => p.Id);
                    break;
            }

            filteredProducts = query.ToList();

            int totalPages = (int)Math.Ceiling(filteredProducts.Count / (double)pageSize);
            if (totalPages == 0) totalPages = 1;
            if (currentPage > totalPages) currentPage = totalPages;
            if (currentPage < 1) currentPage = 1;

            var pagedProducts = filteredProducts.Skip((currentPage - 1) * pageSize).Take(pageSize).ToList();
            icProducts.ItemsSource = pagedProducts;

            tbPageInfo.Text = $"Страница {currentPage} из {totalPages}";
            btnPrev.IsEnabled = currentPage > 1;
            btnNext.IsEnabled = currentPage < totalPages;
        }

        private List<int> GetAllSubCategoryIds(int parentId)
        {
            var ids = new List<int> { parentId };
            var children = categories.Where(c => c.ParentCategoryId == parentId).ToList();
            foreach (var child in children)
                ids.AddRange(GetAllSubCategoryIds(child.Id));
            return ids;
        }

        private void TbSearch_TextChanged(object sender, TextChangedEventArgs e) => ApplyFiltersAndPaging();
        private void CmbCategory_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyFiltersAndPaging();
        private void CmbBrand_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyFiltersAndPaging();
        private void CmbAgeGroup_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyFiltersAndPaging();
        private void PriceFilter_Changed(object sender, TextChangedEventArgs e) => ApplyFiltersAndPaging();
        private void FilterCheckbox_Changed(object sender, RoutedEventArgs e) => ApplyFiltersAndPaging();
        private void CmbSort_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyFiltersAndPaging();

        private void BtnResetFilters_Click(object sender, RoutedEventArgs e)
        {
            tbSearch.Text = "";
            cmbCategory.SelectedIndex = 0;
            cmbBrand.SelectedIndex = 0;
            cmbAgeGroup.SelectedIndex = 0;
            tbMinPrice.Text = "";
            tbMaxPrice.Text = "";
            chkNew.IsChecked = false;
            chkHit.IsChecked = false;
            cmbSort.SelectedIndex = 0;
            currentPage = 1;
            ApplyFiltersAndPaging();
        }

        private void BtnPrev_Click(object sender, RoutedEventArgs e)
        {
            if (currentPage > 1)
            {
                currentPage--;
                ApplyFiltersAndPaging();
            }
        }

        private void BtnNext_Click(object sender, RoutedEventArgs e)
        {
            currentPage++;
            ApplyFiltersAndPaging();
        }

        private void AddToCart_Click(object sender, RoutedEventArgs e)
        {
            if (App.CurrentUser == null)
            {
                MessageBox.Show("Для добавления в корзину необходимо войти.");
                return;
            }
            int productId = (int)((Button)sender).Tag;
            var cart = DBClass.connect.Carts.FirstOrDefault(c => c.UserId == App.CurrentUser.Id);
            if (cart == null)
            {
                cart = new Carts { UserId = App.CurrentUser.Id, CreatedAt = DateTime.Now };
                DBClass.connect.Carts.Add(cart);
                DBClass.connect.SaveChanges();
            }
            var cartItem = DBClass.connect.CartItems.FirstOrDefault(ci => ci.CartId == cart.Id && ci.ProductId == productId);
            if (cartItem != null)
                cartItem.Quantity++;
            else
            {
                cartItem = new CartItems
                {
                    CartId = cart.Id,
                    ProductId = productId,
                    Quantity = 1,
                    AddedAt = DateTime.Now
                };
                DBClass.connect.CartItems.Add(cartItem);
            }
            DBClass.connect.SaveChanges();
            MessageBox.Show("Товар добавлен в корзину");
        }

        private void AddToCompare_Click(object sender, RoutedEventArgs e)
        {
            int productId = (int)((Button)sender).Tag;

            if (App.CompareProductIds == null)
                App.CompareProductIds = new System.Collections.Generic.List<int>();

            if (App.CompareProductIds.Contains(productId))
            {
                MessageBox.Show("Товар уже добавлен для сравнения");
                return;
            }
            if (App.CompareProductIds.Count >= 4)
            {
                MessageBox.Show("Можно сравнить не более 4 товаров");
                return;
            }
            App.CompareProductIds.Add(productId);
            MessageBox.Show("Товар добавлен для сравнения. Перейдите на страницу сравнения.");
        }

        private void Details_Click(object sender, RoutedEventArgs e)
        {
            int productId = (int)((Button)sender).Tag;
            NavigationService?.Navigate(new ProductDetailsPage(productId));
        }
    }

    public class ProductViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string BrandName { get; set; }
        public int CategoryId { get; set; }
        public int BrandId { get; set; }
        public int AgeGroupId { get; set; }
        public decimal Price { get; set; }
        public decimal FinalPrice { get; set; }
        public decimal OriginalPrice { get; set; }
        public string MainImageUrl { get; set; }
        public bool HasDiscount { get; set; }
        public decimal DiscountPercent { get; set; }
        public bool IsNew { get; set; }
        public bool IsHit { get; set; }
        public int Views { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}