using System;
using Cinema.Models;
using Cinema.Helpers;

namespace Cinema.Services
{
    public class AuthService
    {
        private static AuthService? _instance;
        private User? _currentUser;

        public static AuthService Instance => _instance ??= new AuthService();

        public User? CurrentUser => _currentUser;
        public bool IsAuthenticated => _currentUser != null;

        public event Action? OnAuthStateChanged;

        private AuthService() { }

        public bool Login(string usernameOrEmail, string password)
        {
            var db = DatabaseService.Instance;

            var user = db.GetUserByUsername(usernameOrEmail);
            if (user == null)
                user = db.GetUserByEmail(usernameOrEmail);

            if (user == null)
                return false;

            _currentUser = user;
            OnAuthStateChanged?.Invoke();
            return true;
        }

        public bool Register(string username, string email, string password, string fullName)
        {
            var db = DatabaseService.Instance;

            if (db.GetUserByUsername(username) != null || db.GetUserByEmail(email) != null)
                return false;

            var passwordHash = PasswordHelper.HashPassword(password);
            return db.CreateUser(username, email, passwordHash, fullName);
        }

        public void Logout()
        {
            _currentUser = null;
            OnAuthStateChanged?.Invoke();
        }
    }
}