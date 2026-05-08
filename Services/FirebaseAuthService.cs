using Firebase.Auth;
using Firebase.Auth.Providers;

namespace AngkasMaui.Services
{
    public class FirebaseAuthService
    {
        public static FirebaseAuthClient AuthClient { get; private set; }

        public FirebaseAuthService()
        {
            if (AuthClient == null)
            {
                var config = new FirebaseAuthConfig
                {
                    ApiKey = FirebaseConfig.ApiKey,
                    AuthDomain = FirebaseConfig.AuthDomain,
                    Providers = new FirebaseAuthProvider[]
                    {
                        new EmailProvider()
                    }
                };
                AuthClient = new FirebaseAuthClient(config);
            }
        }

        public string CurrentUserId => AuthClient.User?.Uid;
        public string CurrentUserEmail => AuthClient.User?.Info?.Email;
        public bool IsLoggedIn => AuthClient.User != null;

        public async Task<string> RegisterAsync(string email, string password)
        {
            var result = await AuthClient.CreateUserWithEmailAndPasswordAsync(email, password);
            return result.User.Uid;
        }

        public async Task<string> LoginAsync(string email, string password)
        {
            var result = await AuthClient.SignInWithEmailAndPasswordAsync(email, password);
            return result.User.Uid;
        }

        public void SignOut()
        {
            AuthClient.SignOut();
        }
    }
}
