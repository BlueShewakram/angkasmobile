using AngkasMaui.Services;

namespace AngkasMaui.Views
{
    public partial class LoginPage : ContentPage
    {
        private readonly FirebaseAuthService _auth;
        private readonly FirebaseDbService _db;

        public LoginPage()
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

        private async void OnLoginClicked(object sender, EventArgs e)
        {
            var email = EmailEntry.Text?.Trim();
            var password = PasswordEntry.Text;


            if (string.IsNullOrEmpty(email) && string.IsNullOrEmpty(password))
            {
                ShowError("Please enter your email and password to sign in.");
                return;
            }
            if (string.IsNullOrEmpty(email))
            {
                ShowError("Please enter your email address.");
                return;
            }
            if (string.IsNullOrEmpty(password))
            {
                ShowError("Please enter your password.");
                return;
            }
            if (!email.Contains("@") || !email.Contains("."))
            {
                ShowError("Please enter a valid email address (e.g. name@email.com).");
                return;
            }
            if (password.Length < 6)
            {
                ShowError("Password must be at least 6 characters long.");
                return;
            }

            SetLoading(true);
            try
            {
                var uid = await _auth.LoginAsync(email, password);

                var biker = await _db.GetBikerByUserIdAsync(uid);
                if (biker != null)
                {
                    Application.Current.MainPage = new NavigationPage(new DriverDashboardPage());
                    return;
                }

                var passenger = await _db.GetPassengerByUserIdAsync(uid);
                if (passenger == null)
                {
                    passenger = new Models.Passenger
                    {
                        UserId = uid,
                        Name = email.Split('@')[0],
                        Email = email
                    };
                    await _db.AddPassengerAsync(passenger);
                }
                Application.Current.MainPage = new NavigationPage(new PassengerDashboardPage());
            }
            catch (Exception ex)
            {
                var errorString = ex.ToString().ToLower();
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    if (errorString.Contains("invalid_password") || errorString.Contains("invalid_login_credentials"))
                        ShowError("Incorrect password. Please check and try again.");
                    else if (errorString.Contains("email_not_found") || errorString.Contains("user_not_found"))
                        ShowError("No account found with this email. Please sign up first.");
                    else if (errorString.Contains("invalid_email"))
                        ShowError("The email address format is invalid. Please check your email.");
                    else if (errorString.Contains("user_disabled"))
                        ShowError("This account has been disabled. Please contact support.");
                    else if (errorString.Contains("too_many_attempts") || errorString.Contains("blocked"))
                        ShowError("Too many failed attempts. Please wait a few minutes and try again.");
                    else if (errorString.Contains("network") || errorString.Contains("timeout") || errorString.Contains("unreachable"))
                        ShowError("No internet connection. Please check your network and try again.");
                    else if (errorString.Contains("permission") || errorString.Contains("denied"))
                        ShowError("Access denied. Please check your Firebase database rules are configured.");
                    else
                        ShowError($"Login failed: {ex.Message}");
                });
            }
            finally
            {
                MainThread.BeginInvokeOnMainThread(() => SetLoading(false));
            }
        }

        private async void OnGoToRegister(object sender, EventArgs e)
        {
            Application.Current.MainPage = new NavigationPage(new RegisterPage());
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
            LoginBtn.IsEnabled = !loading;
            ErrorFrame.IsVisible = false;
        }
    }
}
