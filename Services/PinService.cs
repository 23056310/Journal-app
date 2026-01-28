using System;
using System.Security.Cryptography;
using System.Text;

namespace journal_app.Services
{
    public static class PinService
    {
        public static string HashPin(string pin)
        {
            using (var sha256 = SHA256.Create())
            {
                var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(pin));
                return Convert.ToBase64String(hashedBytes);
            }
        }

        public static bool VerifyPin(string pin, string hashedPin)
        {
            var hashOfInput = HashPin(pin);
            return hashOfInput == hashedPin;
        }

        public static bool IsValidPin(string pin)
        {
            // PIN should be 4 digits
            return !string.IsNullOrEmpty(pin) && 
                   pin.Length == 4 && 
                   int.TryParse(pin, out _);
        }
    }
}