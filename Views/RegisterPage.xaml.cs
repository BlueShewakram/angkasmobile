using AngkasMaui.Services;
using AngkasMaui.Models;

namespace AngkasMaui.Views
{
    public partial class RegisterPage : ContentPage
    {
        private readonly FirebaseAuthService _auth;
        private readonly FirebaseDbService _db;
        private string _selectedRole = "passenger";

        public RegisterPage()
        {
            InitializeComponent();
            _auth = new FirebaseAuthService();
            _db = new FirebaseDbService();
        }

        private void OnTogglePassword(object sender, EventArgs e)
        {
            PasswordEntry.IsPassword = !PasswordEntry.IsPassword;
            TogglePasswordBtn.Text = PasswordEntry.IsPassword ? "👁️" : "🙈";
        }

        private void OnSelectPassenger(object sender, EventArgs e)
        {
            _selectedRole = "passenger";
            PassengerRoleBtn.BackgroundColor = Color.FromArgb("#F97316");
            PassengerRoleBtn.TextColor = Colors.White;
            BikerRoleBtn.BackgroundColor = Color.FromArgb("#2A2F3E");
            BikerRoleBtn.TextColor = Color.FromArgb("#9CA3AF");
            BikerFieldsFrame.IsVisible = false;
        }

        private void OnSelectBiker(object sender, EventArgs e)
        {
            _selectedRole = "biker";
            BikerRoleBtn.BackgroundColor = Color.FromArgb("#F97316");
            BikerRoleBtn.TextColor = Colors.White;
            PassengerRoleBtn.BackgroundColor = Color.FromArgb("#2A2F3E");
            PassengerRoleBtn.TextColor = Color.FromArgb("#9CA3AF");
            BikerFieldsFrame.IsVisible = true;
        }

        private async void OnRegisterClicked(object sender, EventArgs e)
        {
            var name = NameEntry.Text?.Trim();
            var email = EmailEntry.Text?.Trim();
            var phone = PhoneEntry.Text?.Trim();
            var password = PasswordEntry.Text;


            if (string.IsNullOrEmpty(name))
            {
                ShowError("Please enter your full name.");
                return;
            }
            if (string.IsNullOrEmpty(email))
            {
                ShowError("Please enter your email address.");
                return;
            }
            if (!email.Contains("@") || !email.Contains("."))
            {
                ShowError("Please enter a valid email address (e.g. name@email.com).");
                return;
            }
            if (string.IsNullOrEmpty(password))
            {
                ShowError("Please create a password.");
                return;
            }
            if (password.Length < 6)
            {
                ShowError("Password must be at least 6 characters long.");
                return;
            }

            if (_selectedRole == "biker")
            {
                var license = LicenseEntry.Text?.Trim();
                var plate = PlateEntry.Text?.Trim();
                if (string.IsNullOrEmpty(license))
                {
                    ShowError("Please enter your license number to register as a biker.");
                    return;
                }
                if (string.IsNullOrEmpty(plate))
                {
                    ShowError("Please enter your motorcycle plate number.");
                    return;
                }
            }

            SetLoading(true);
            try
            {
                var uid = await _auth.RegisterAsync(email, password);

                if (_selectedRole == "passenger")
                {
                    await _db.AddPassengerAsync(new Passenger
                    {
                        UserId = uid,
                        Name = name,
                        Email = email,
                        PhoneNumber = phone ?? ""
                    });
                    Application.Current.MainPage = new NavigationPage(new PassengerDashboardPage());
                }
                else
                {
                    await _db.AddBikerAsync(new Biker
                    {
                        UserId = uid,
                        Name = name,
                        PhoneNumber = phone ?? "",
                        LicenseNumber = LicenseEntry.Text?.Trim(),
                        MotorcyclePlateNumber = PlateEntry.Text?.Trim(),
                        AvailabilityStatus = "Available"
                    });
                    Application.Current.MainPage = new NavigationPage(new DriverDashboardPage());
                }
            }
            catch (Exception ex)
            {
                var errorString = ex.ToString().ToLower();
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    if (errorString.Contains("email_exists") || errorString.Contains("email-already-in-use"))
                        ShowError("This email is already registered. Please sign in instead.");
                    else if (errorString.Contains("invalid_email"))
                        ShowError("The email address format is invalid. Please check your email.");
                    else if (errorString.Contains("weak_password"))
                        ShowError("Password is too weak. Use at least 6 characters with letters and numbers.");
                    else if (errorString.Contains("too_many_attempts") || errorString.Contains("blocked"))
                        ShowError("Too many attempts. Please wait a few minutes and try again.");
                    else if (errorString.Contains("network") || errorString.Contains("timeout") || errorString.Contains("unreachable"))
                        ShowError("No internet connection. Please check your network and try again.");
                    else if (errorString.Contains("permission") || errorString.Contains("denied"))
                        ShowError("Access denied. Please check your Firebase database rules are configured.");
                    else
                        ShowError($"Registration failed: {ex.Message}");
                });
            }
            finally
            {
                MainThread.BeginInvokeOnMainThread(() => SetLoading(false));
            }
        }

        private async void OnGoToLogin(object sender, EventArgs e)
        {
            Application.Current.MainPage = new NavigationPage(new LoginPage());
        }

        private void ShowError(string msg)
        {
            ErrorLabel.Text = msg;
            ErrorFrame.IsVisible = true;
        }

        private void SetLoading(bool loading)
        {
            LoadingIndicator.IsVisible = loading;
            LoadingIndicator.IsRunning = loading;
            RegisterBtn.IsEnabled = !loading;
            ErrorFrame.IsVisible = false;
        }
    }
}
