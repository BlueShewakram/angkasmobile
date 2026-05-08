using AngkasMaui.Services;
using AngkasMaui.Models;

namespace AngkasMaui.Views
{
    public partial class PassengerDashboardPage : ContentPage
    {
        private readonly FirebaseAuthService _auth;
        private readonly FirebaseDbService _db;
        private Passenger _passenger;
        private string _currentBookingId;
        private string _bookingState = "idle";
        private IDispatcherTimer _pollTimer;

        public PassengerDashboardPage()
        {
            InitializeComponent();
            _auth = new FirebaseAuthService();
            _db = new FirebaseDbService();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await InitPassenger();
            await LoadHistory();
            await RestoreActiveBooking();
            StartPolling();
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            StopPolling();
        }

        private async Task InitPassenger()
        {
            if (!_auth.IsLoggedIn) return;
            _passenger = await _db.GetPassengerByUserIdAsync(_auth.CurrentUserId);
            if (_passenger == null)
            {
                _passenger = new Passenger
                {
                    UserId = _auth.CurrentUserId,
                    Name = _auth.CurrentUserEmail?.Split('@')[0] ?? "User",
                    Email = _auth.CurrentUserEmail ?? ""
                };
                var key = await _db.AddPassengerAsync(_passenger);
                _passenger.PassengerID = key;
            }
            GreetingLabel.Text = $"Hello, {_passenger.Name}!";
        }

        private async Task LoadHistory()
        {
            if (_passenger == null) return;
            var bookings = await _db.GetBookingsByPassengerAsync(_passenger.PassengerID);
            var completed = bookings.Where(b => b.BookingStatus == "Completed").ToList();

            TotalRidesLabel.Text = completed.Count.ToString();
            MemberLevelLabel.Text = completed.Count >= 50 ? "Gold" : completed.Count >= 20 ? "Silver" : "Bronze";

            HistoryList.Children.Clear();
            foreach (var b in completed.Take(5))
            {
                var frame = new Frame
                {
                    BackgroundColor = Color.FromArgb("#1A1F2E"),
                    CornerRadius = 10,
                    Padding = new Thickness(14),
                    HasShadow = false,
                    BorderColor = Color.FromArgb("#2A2F3E")
                };
                var stack = new VerticalStackLayout { Spacing = 2 };
                stack.Children.Add(new Label
                {
                    Text = $"{b.PickupLocation} → {b.DropoffLocation}",
                    FontSize = 14, FontAttributes = FontAttributes.Bold, TextColor = Colors.White
                });
                stack.Children.Add(new Label
                {
                    Text = $"{b.BookingDate} • ₱{b.TotalFare:F2}",
                    FontSize = 12, TextColor = Color.FromArgb("#9CA3AF")
                });
                frame.Content = stack;
                HistoryList.Children.Add(frame);
            }
        }

        private async Task RestoreActiveBooking()
        {
            if (_passenger == null) return;
            var bookings = await _db.GetBookingsByPassengerAsync(_passenger.PassengerID);
            var active = bookings.FirstOrDefault(b =>
                b.BookingStatus == "Pending" || b.BookingStatus == "Confirmed" || b.BookingStatus == "In Progress");

            if (active == null) return;

            _currentBookingId = active.BookingID;
            switch (active.BookingStatus)
            {
                case "Pending": SetState("searching"); break;
                case "Confirmed": SetState("found", active.BikerName, active.BikerID); break;
                case "In Progress": SetState("active", dest: active.DropoffLocation); break;
            }
        }

        private async void OnBookRide(object sender, EventArgs e)
        {
            try
            {
                var dropoff = DropoffEntry.Text?.Trim();
                if (string.IsNullOrEmpty(dropoff) || _passenger == null)
                {
                    await DisplayAlert("Error", "Please enter a destination.", "OK");
                    return;
                }

                var pickup = PickupEntry.Text?.Trim();
                if (string.IsNullOrEmpty(pickup)) pickup = "Current Location";

                var fare = new Random().Next(50, 151);

                var booking = new Booking
                {
                    PassengerID = _passenger.PassengerID,
                    PassengerName = _passenger.Name,
                    PickupLocation = pickup,
                    DropoffLocation = dropoff,
                    TotalFare = fare,
                    BookingStatus = "Pending"
                };

                _currentBookingId = await _db.AddBookingAsync(booking);
                SetState("searching");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Could not book ride: {ex.Message}", "OK");
            }
        }

        private void StartPolling()
        {
            _pollTimer = Dispatcher.CreateTimer();
            _pollTimer.Interval = TimeSpan.FromSeconds(2);
            _pollTimer.Tick += async (s, e) => await PollBookingStatus();
            _pollTimer.Start();
        }

        private void StopPolling()
        {
            _pollTimer?.Stop();
        }

        private async Task PollBookingStatus()
        {
            if (string.IsNullOrEmpty(_currentBookingId) || _bookingState == "idle" || _bookingState == "completed") return;

            try
            {
                var booking = await _db.GetBookingByIdAsync(_currentBookingId);
                if (booking == null) return;

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    if (booking.BookingStatus == "Confirmed" && _bookingState == "searching")
                        SetState("found", booking.BikerName, booking.BikerID);
                    else if (booking.BookingStatus == "In Progress" && _bookingState != "active")
                        SetState("active", dest: booking.DropoffLocation);
                    else if (booking.BookingStatus == "Completed")
                        SetState("completed");
                    else if (booking.BookingStatus == "Cancelled")
                        SetState("idle");
                });
            }
            catch { }
        }

        private void SetState(string state, string bikerName = null, string bikerPlate = null, string dest = null)
        {
            _bookingState = state;
            BookingCard.IsVisible = state == "idle";
            SearchingCard.IsVisible = state == "searching";
            FoundCard.IsVisible = state == "found";
            ActiveCard.IsVisible = state == "active";
            CompletedCard.IsVisible = state == "completed";

            if (state == "found")
            {
                FoundBikerName.Text = bikerName ?? "Driver";
                FoundBikerPlate.Text = $"Plate: {bikerPlate ?? "N/A"}";
            }
            if (state == "active")
                ActiveDestLabel.Text = $"Heading to {dest ?? DropoffEntry.Text}";

            if (state == "completed")
            {
                Device.StartTimer(TimeSpan.FromSeconds(5), () =>
                {
                    MainThread.BeginInvokeOnMainThread(async () =>
                    {
                        SetState("idle");
                        _currentBookingId = null;
                        PickupEntry.Text = "";
                        DropoffEntry.Text = "";
                        await LoadHistory();
                    });
                    return false;
                });
            }
        }

        private async void OnRateRide(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(_currentBookingId) || _passenger == null) return;
            await Navigation.PushAsync(new RatingPage(_currentBookingId, _passenger.PassengerID));
        }

        private async void OnViewHistory(object sender, EventArgs e)
        {
            if (_passenger == null) return;
            await Navigation.PushAsync(new BookingHistoryPage(_passenger.PassengerID));
        }

        private void OnLogout(object sender, EventArgs e)
        {
            StopPolling();
            _auth.SignOut();
            Application.Current.MainPage = new NavigationPage(new LoginPage());
        }
    }
}
