using AngkasMaui.Services;
using AngkasMaui.Models;

namespace AngkasMaui.Views
{
    public partial class DriverDashboardPage : ContentPage
    {
        private readonly FirebaseAuthService _auth;
        private readonly FirebaseDbService _db;
        private Biker _biker;
        private Booking _currentJob;
        private string _driverState = "offline";
        private IDispatcherTimer _pollTimer;

        public DriverDashboardPage()
        {
            InitializeComponent();
            _auth = new FirebaseAuthService();
            _db = new FirebaseDbService();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await InitBiker();
            await LoadDriverHistory();
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            StopPolling();
        }

        private async Task InitBiker()
        {
            if (!_auth.IsLoggedIn) return;
            _biker = await _db.GetBikerByUserIdAsync(_auth.CurrentUserId);
            if (_biker == null) return;

            DriverNameLabel.Text = _biker.Name;
            DriverPlateLabel.Text = $"Plate: {_biker.MotorcyclePlateNumber ?? "N/A"} • Lic: {_biker.LicenseNumber ?? "N/A"}";

            if (_biker.AvailabilityStatus == "Available" || _biker.AvailabilityStatus == "Busy")
            {
                OnlineSwitch.IsToggled = true;
            }

            await RestoreActiveJob();
        }

        private async Task RestoreActiveJob()
        {
            if (_biker == null) return;
            var bookings = await _db.GetBookingsByBikerAsync(_biker.BikerID);
            var active = bookings.FirstOrDefault(b =>
                b.BookingStatus == "Confirmed" || b.BookingStatus == "In Progress");

            if (active != null)
            {
                _currentJob = active;
                if (active.BookingStatus == "Confirmed")
                {
                    SetDriverState("accepted");
                    AcceptedPickupLabel.Text = active.PickupLocation;
                }
                else if (active.BookingStatus == "In Progress")
                {
                    SetDriverState("inprogress");
                    InProgressFareLabel.Text = $"₱{active.TotalFare:F2}";
                }
            }
        }

        private async void OnToggleOnline(object sender, ToggledEventArgs e)
        {
            if (_biker == null) return;

            if (e.Value)
            {
                await _db.UpdateBikerStatusAsync(_biker.BikerID, "Available");
                StatusLabel.Text = "Online";
                StatusLabel.TextColor = Color.FromArgb("#4ADE80");
                SetDriverState("waiting");
                StartPolling();
            }
            else
            {
                await _db.UpdateBikerStatusAsync(_biker.BikerID, "Offline");
                StatusLabel.Text = "Offline";
                StatusLabel.TextColor = Color.FromArgb("#F87171");
                SetDriverState("offline");
                StopPolling();
            }
        }

        private void StartPolling()
        {
            _pollTimer = Dispatcher.CreateTimer();
            _pollTimer.Interval = TimeSpan.FromSeconds(2);
            _pollTimer.Tick += async (s, e) => await PollForJobs();
            _pollTimer.Start();
        }

        private void StopPolling()
        {
            _pollTimer?.Stop();
        }

        private async Task PollForJobs()
        {
            if (_driverState != "waiting" || _biker == null) return;

            try
            {
                var pendingBookings = await _db.GetPendingBookingsAsync();
                var job = pendingBookings.FirstOrDefault();

                if (job != null)
                {
                    _currentJob = job;
                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        JobPassengerName.Text = job.PassengerName ?? "Passenger";
                        JobPickup.Text = job.PickupLocation;
                        JobDropoff.Text = job.DropoffLocation;
                        JobFare.Text = $"₱{job.TotalFare:F2}";
                        SetDriverState("incoming");
                    });
                }
            }
            catch { }
        }

        private async void OnAcceptJob(object sender, EventArgs e)
        {
            if (_currentJob == null || _biker == null) return;

            try
            {
                await _db.UpdateBookingStatusAsync(_currentJob.BookingID, "Confirmed", _biker.BikerID, _biker.Name);
                await _db.UpdateBikerStatusAsync(_biker.BikerID, "Busy");

                AcceptedPickupLabel.Text = _currentJob.PickupLocation;
                SetDriverState("accepted");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Could not accept job: {ex.Message}", "OK");
            }
        }

        private async void OnDeclineJob(object sender, EventArgs e)
        {
            _currentJob = null;
            SetDriverState("waiting");
        }

        private async void OnPickedUp(object sender, EventArgs e)
        {
            if (_currentJob == null) return;
            try
            {
                await _db.UpdateBookingStatusAsync(_currentJob.BookingID, "In Progress");
                InProgressFareLabel.Text = $"₱{_currentJob.TotalFare:F2}";
                SetDriverState("inprogress");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Could not update status: {ex.Message}", "OK");
            }
        }

        private async void OnCompleteRide(object sender, EventArgs e)
        {
            if (_currentJob == null || _biker == null) return;

            try
            {
                await _db.UpdateBookingStatusAsync(_currentJob.BookingID, "Completed");
                await _db.UpdateBikerStatusAsync(_biker.BikerID, "Available");

                await _db.AddPaymentAsync(new Payment
                {
                    BookingID = _currentJob.BookingID,
                    PaymentMethod = "Cash",
                    PaymentStatus = "Completed"
                });

                _currentJob = null;
                SetDriverState("waiting");
                await LoadDriverHistory();
                await DisplayAlert("Ride Complete", "Fare collected! Returning to polling...", "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Could not complete ride: {ex.Message}", "OK");
            }
        }

        private async Task LoadDriverHistory()
        {
            if (_biker == null) return;
            var bookings = await _db.GetBookingsByBikerAsync(_biker.BikerID);
            var completed = bookings.Where(b => b.BookingStatus == "Completed").ToList();

            var todayStr = DateTime.Now.ToString("yyyy-MM-dd");
            var todayRides = completed.Where(b => b.BookingDate?.StartsWith(todayStr) == true).ToList();
            TodayEarningsLabel.Text = $"₱{todayRides.Sum(b => b.TotalFare):F2}";
            TodayRidesLabel.Text = todayRides.Count.ToString();
            HoursLabel.Text = todayRides.Count > 0 ? Math.Ceiling(todayRides.Count * 0.4).ToString() : "0";

            DriverHistoryList.Children.Clear();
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
                var stack = new HorizontalStackLayout { Spacing = 10 };
                var info = new VerticalStackLayout { Spacing = 2, HorizontalOptions = LayoutOptions.StartAndExpand };
                info.Children.Add(new Label
                {
                    Text = $"{b.PickupLocation} → {b.DropoffLocation}",
                    FontSize = 13, TextColor = Colors.White
                });
                info.Children.Add(new Label
                {
                    Text = b.BookingDate ?? "", FontSize = 11, TextColor = Color.FromArgb("#6B7280")
                });
                stack.Children.Add(info);
                stack.Children.Add(new Label
                {
                    Text = $"₱{b.TotalFare:F2}",
                    FontSize = 14, FontAttributes = FontAttributes.Bold,
                    TextColor = Color.FromArgb("#4ADE80"), VerticalOptions = LayoutOptions.Center
                });
                frame.Content = stack;
                DriverHistoryList.Children.Add(frame);
            }
        }

        private void SetDriverState(string state)
        {
            _driverState = state;
            OfflineCard.IsVisible = state == "offline";
            WaitingCard.IsVisible = state == "waiting";
            IncomingJobCard.IsVisible = state == "incoming";
            AcceptedCard.IsVisible = state == "accepted";
            InProgressCard.IsVisible = state == "inprogress";
        }

        private void OnLogout(object sender, EventArgs e)
        {
            StopPolling();
            if (_biker != null)
                _ = _db.UpdateBikerStatusAsync(_biker.BikerID, "Offline");
            _auth.SignOut();
            Application.Current.MainPage = new NavigationPage(new LoginPage());
        }
    }
}
