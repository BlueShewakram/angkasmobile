using AngkasMaui.Services;

namespace AngkasMaui.Views
{
    public partial class BookingHistoryPage : ContentPage
    {
        private readonly FirebaseDbService _db;
        private readonly string _passengerId;

        public BookingHistoryPage(string passengerId)
        {
            InitializeComponent();
            _db = new FirebaseDbService();
            _passengerId = passengerId;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadBookings();
        }

        private async Task LoadBookings()
        {
            var bookings = await _db.GetBookingsByPassengerAsync(_passengerId);

            LoadingIndicator.IsVisible = false;
            LoadingIndicator.IsRunning = false;

            if (bookings.Count == 0)
            {
                EmptyLabel.IsVisible = true;
                return;
            }

            BookingList.Children.Clear();
            foreach (var b in bookings)
            {
                var statusColor = b.BookingStatus switch
                {
                    "Completed" => "#4ADE80",
                    "In Progress" => "#3B82F6",
                    "Confirmed" => "#F97316",
                    "Pending" => "#FACC15",
                    "Cancelled" => "#F87171",
                    _ => "#9CA3AF"
                };

                var frame = new Frame
                {
                    BackgroundColor = Color.FromArgb("#1A1F2E"),
                    CornerRadius = 14,
                    Padding = new Thickness(16),
                    HasShadow = false,
                    BorderColor = Color.FromArgb("#2A2F3E")
                };

                var grid = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitionCollection
                    {
                        new ColumnDefinition(GridLength.Star),
                        new ColumnDefinition(GridLength.Auto)
                    }
                };

                var info = new VerticalStackLayout { Spacing = 4 };
                info.Children.Add(new Label
                {
                    Text = $"{b.PickupLocation} → {b.DropoffLocation}",
                    FontSize = 14, FontAttributes = FontAttributes.Bold, TextColor = Colors.White
                });
                info.Children.Add(new Label
                {
                    Text = $"{b.BookingDate} • ₱{b.TotalFare:F2}",
                    FontSize = 12, TextColor = Color.FromArgb("#9CA3AF")
                });
                if (!string.IsNullOrEmpty(b.BikerName))
                {
                    info.Children.Add(new Label
                    {
                        Text = $"Biker: {b.BikerName}",
                        FontSize = 12, TextColor = Color.FromArgb("#6B7280")
                    });
                }

                var badge = new Frame
                {
                    BackgroundColor = Color.FromArgb(statusColor + "20"),
                    CornerRadius = 12,
                    Padding = new Thickness(10, 4),
                    HasShadow = false,
                    BorderColor = Colors.Transparent,
                    VerticalOptions = LayoutOptions.Start,
                    Content = new Label
                    {
                        Text = b.BookingStatus,
                        FontSize = 11,
                        FontAttributes = FontAttributes.Bold,
                        TextColor = Color.FromArgb(statusColor)
                    }
                };

                grid.Children.Add(info);
                Grid.SetColumn(info, 0);
                grid.Children.Add(badge);
                Grid.SetColumn(badge, 1);

                frame.Content = grid;
                BookingList.Children.Add(frame);
            }
        }
    }
}
