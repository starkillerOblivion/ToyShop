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
    /// Логика взаимодействия для UserReviewsPage.xaml
    /// </summary>
    public partial class UserReviewsPage : Page
    {
        private int editingReviewId = 0;

        public UserReviewsPage()
        {
            InitializeComponent();
            LoadReviews();
        }

        private void LoadReviews()
        {
            if (App.CurrentUser == null) return;

            var reviews = DBClass.connect.Reviews
                .Where(r => r.UserId == App.CurrentUser.Id)
                .OrderByDescending(r => r.CreatedAt)
                .ToList();

            var productIds = reviews.Select(r => r.ProductId).Distinct().ToList();
            var products = DBClass.connect.Products
                .Where(p => productIds.Contains(p.Id))
                .ToDictionary(p => p.Id, p => p.Name);

            var viewModels = reviews.Select(r => new UserReviewViewModel
            {
                Id = r.Id,
                ProductName = products.ContainsKey(r.ProductId) ? products[r.ProductId] : "Неизвестно",
                Rating = r.Rating,
                Comment = r.Comment,
                Advantages = r.Advantages,
                Disadvantages = r.Disadvantages,
                CreatedAt = r.CreatedAt ?? DateTime.Now
            }).ToList();

            lvReviews.ItemsSource = viewModels;
        }

        private void EditReview_Click(object sender, RoutedEventArgs e)
        {
            int reviewId = (int)((Button)sender).Tag;
            var review = DBClass.connect.Reviews.First(r => r.Id == reviewId);
            editingReviewId = reviewId;
            cmbRating.SelectedItem = cmbRating.Items.Cast<ComboBoxItem>().First(i => i.Content.ToString() == review.Rating.ToString());
            tbComment.Text = review.Comment;
            tbAdvantages.Text = review.Advantages;     
            tbDisadvantages.Text = review.Disadvantages;
            editPanel.Visibility = Visibility.Visible;
        }

        private void DeleteReview_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Удалить отзыв?", "Подтверждение", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                int reviewId = (int)((Button)sender).Tag;
                var review = DBClass.connect.Reviews.First(r => r.Id == reviewId);

                var likes = DBClass.connect.ReviewLikes.Where(l => l.ReviewId == reviewId).ToList();
                foreach (var like in likes)
                    DBClass.connect.ReviewLikes.Remove(like);

                DBClass.connect.Reviews.Remove(review);
                DBClass.connect.SaveChanges();
                LoadReviews();
            }
        }

        private void SaveReview_Click(object sender, RoutedEventArgs e)
        {
            var review = DBClass.connect.Reviews.First(r => r.Id == editingReviewId);
            review.Rating = int.Parse(((ComboBoxItem)cmbRating.SelectedItem).Content.ToString());
            review.Comment = tbComment.Text.Trim();
            review.Advantages = string.IsNullOrWhiteSpace(tbAdvantages.Text) ? null : tbAdvantages.Text.Trim();
            review.Disadvantages = string.IsNullOrWhiteSpace(tbDisadvantages.Text) ? null : tbDisadvantages.Text.Trim();
            DBClass.connect.SaveChanges();
            editPanel.Visibility = Visibility.Collapsed;
            LoadReviews();
        }

        private void CancelEdit_Click(object sender, RoutedEventArgs e)
        {
            editPanel.Visibility = Visibility.Collapsed;
        }
    }

    public class UserReviewViewModel
    {
        public int Id { get; set; }
        public string ProductName { get; set; }
        public int Rating { get; set; }
        public string Comment { get; set; }
        public DateTime CreatedAt { get; set; }
        public string Advantages { get; set; }
        public string Disadvantages { get; set; }
    }
}
