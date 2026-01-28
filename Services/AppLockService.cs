using System;
using System.Threading.Tasks;

namespace journal_app.Services
{
    public class AppLockService : IDisposable
    {
        public event Action? OnLockStateChanged;
        public event Action? OnPinVerified;
        
        private bool _isLocked = false;
        private bool _pinEnabled = false;
        private DateTime? _lastActiveTime;
        private TimeSpan _lockTimeout = TimeSpan.FromMinutes(5); // Lock after 5 minutes of inactivity
        private Timer? _timer;

        public bool IsLocked => _isLocked;
        public bool PinEnabled 
        { 
            get => _pinEnabled;
            set 
            { 
                _pinEnabled = value;
                OnLockStateChanged?.Invoke();
            }
        }

        public AppLockService()
        {
            // Set up a timer to periodically check the lock status
            _timer = new Timer(CheckLockStatusCallback, null, TimeSpan.Zero, TimeSpan.FromMinutes(1));
        }

        private void CheckLockStatusCallback(object? state)
        {
            CheckLockStatus();
        }

        public void SetLockTimeout(TimeSpan timeout)
        {
            _lockTimeout = timeout;
        }

        public void LockApp()
        {
            if (_pinEnabled)
            {
                _isLocked = true;
                OnLockStateChanged?.Invoke();
            }
        }

        public void UnlockApp()
        {
            _isLocked = false;
            _lastActiveTime = DateTime.Now;
            OnLockStateChanged?.Invoke();
            OnPinVerified?.Invoke();
        }

        public void RecordActivity()
        {
            _lastActiveTime = DateTime.Now;
            
            // If the app is locked, unlock it temporarily
            if (_isLocked && _pinEnabled)
            {
                _isLocked = false;
                OnLockStateChanged?.Invoke();
            }
        }

        public bool ShouldLockApp()
        {
            if (!_pinEnabled || !_lastActiveTime.HasValue)
                return false;

            return DateTime.Now - _lastActiveTime >= _lockTimeout;
        }

        public void CheckLockStatus()
        {
            if (ShouldLockApp())
            {
                LockApp();
            }
        }

        public void Dispose()
        {
            _timer?.Dispose();
        }
    }
}