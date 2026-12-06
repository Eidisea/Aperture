using System.Threading.Tasks;
using Aperture_CRM.Models;
using Aperture_CRM.Services;

namespace Aperture_CRM.Controllers
{
    /// <summary>Sign in, sign out and choosing a password (LoginForm, ChangePasswordDialog).</summary>
    public sealed class SessionController
    {
        public SessionController() { }

        /// <summary>
        /// POST /auth/login and starts the session. Returns true when the user signed in with a temporary password
        /// and must choose their own before the app opens (plan 5.11).
        /// </summary>
        public async Task<bool> SignInAsync(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
                throw new InputException(string.IsNullOrWhiteSpace(username) ? "username" : "password", "Enter your username and password.");
            var login = await ApiClient.PostAsync<LoginResponse>("auth/login", new LoginRequest { Username = username.Trim(), Password = password });
            Session.Start(login);
            return login.MustChangePassword;
        }

        public void SignOut() => Session.End();

        /// <summary>POST /auth/change-password after the client checks: both filled in, and the new one typed twice the same.</summary>
        public async Task ChangePasswordAsync(string current, string next, string confirm)
        {
            if (string.IsNullOrEmpty(current)) throw new InputException("currentPassword", "Enter your current password.");
            if (string.IsNullOrEmpty(next)) throw new InputException("newPassword", "Enter a new password.");
            if (confirm != next) throw new InputException("confirmPassword", "The two new passwords don't match. Type it again.");
            await ApiClient.PostAsync<object>("auth/change-password", new { currentPassword = current, newPassword = next });
        }
    }
}
