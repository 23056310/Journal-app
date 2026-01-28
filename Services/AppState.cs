using journal_app.Models;

namespace journal_app.Services
{
    public static class AppState
    {
        private static User? _currentUser;
        private static bool _isLoggedIn = false;

        public static event Action? OnUserStateChanged;

        public static bool IsUserLoggedIn => _isLoggedIn;

        public static User? CurrentUser => _currentUser;

        public static void Login(User user)
        {
            _currentUser = user;
            _isLoggedIn = true;
            
            // Update services with the user ID
            UpdateServicesWithUserId(user.Id);
            
            // Notify subscribers of state change
            OnUserStateChanged?.Invoke();
        }

        public static void Logout()
        {
            _currentUser = null;
            _isLoggedIn = false;
            
            // Reset services
            ResetServices();
            
            // Notify subscribers of state change
            OnUserStateChanged?.Invoke();
        }

        public static void SetCurrentUser(User? user)
        {
            _currentUser = user;
            _isLoggedIn = user != null;
            
            if (user != null)
            {
                UpdateServicesWithUserId(user.Id);
            }
            else
            {
                ResetServices();
            }
            
            // Notify subscribers of state change
            OnUserStateChanged?.Invoke();
        }
        
        private static void UpdateServicesWithUserId(int userId)
        {
            // This is where we would update services with the user ID
            // Since services are injected as Scoped, we'll rely on the GetCurrentUserId method
            // that checks AppState.CurrentUser.Id
        }
        
        private static void ResetServices()
        {
            // Reset services when user logs out
        }
    }
}