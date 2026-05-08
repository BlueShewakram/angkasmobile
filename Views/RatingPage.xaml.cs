using AngkasMaui.Services;
using AngkasMaui.Models;

namespace AngkasMaui.Views
{
    public partial class RatingPage : ContentPage
    {
        private readonly FirebaseDbService _db;
        private readonly string _bookingId;
        private readonly string _passengerId;
        private int _score = 0;

        public RatingPage(string bookingId, string passengerId)
        {
            InitializeComponent();
            _db = new FirebaseDbService();
            _bookingId = bookingId;
            _passengerId = passengerId;
        }

        private void SetStars(int count)
        {
            _score = count;
            for (int i = 0; i < StarRow.Children.Count; i++)
            {
                if (StarRow.Children[i] is Label star)
                    star.Opacity = i < count ? 1.0 : 0.3;
            }

            string[] labels = { "", "Poor", "Fair", "Good", "Very Good", "Excellent" };
            ScoreLabel.Text = $"{count}/5 — {labels[count]}";
            ScoreLabel.TextColor = Color.FromArgb("#F97316");
        }

        private void OnStar1(object sender, EventArgs e) => SetStars(1);
        private void OnStar2(object sender, EventArgs e) => SetStars(2);
        private void OnStar3(object sender, EventArgs e) => SetStars(3);
        private void OnStar4(object sender, EventArgs e) => SetStars(4);
        private void OnStar5(object sender, EventArgs e) => SetStars(5);

        private async void OnSubmitRating(object sender, EventArgs e)
        {
            if (_score == 0)
            {
                await DisplayAlert("Error", "Please select a rating.", "OK");
                return;
            }

            LoadingIndicator.IsVisible = true;
            LoadingIndicator.IsRunning = true;
            SubmitBtn.IsEnabled = false;

            try
            {
                await _db.AddRatingAsync(new Rating
                {
                    BookingID = _bookingId,
                    PassengerID = _passengerId,
                    Score = _score,
                    Comment = CommentEditor.Text?.Trim() ?? ""
                });

                await DisplayAlert("Thank You!", "Your rating has been submitted.", "OK");
                await Navigation.PopAsync();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", "Failed to submit rating. Please try again.", "OK");
            }
            finally
            {
                LoadingIndicator.IsVisible = false;
                LoadingIndicator.IsRunning = false;
                SubmitBtn.IsEnabled = true;
            }
        }
    }
}
