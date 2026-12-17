using System.Threading.Tasks;
using Aperture_CRM.Services;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;

namespace Aperture_CRM.Views.Shared
{
    /// <summary>Sign in, sign out and choosing a password (LoginForm, ChangePasswordDialog).</summary>
    public sealed class SessionClient
    {
        public SessionClient() { }

        public bool MustAcceptTerms { get; private set; }
        public string CurrentTermsVersion { get; private set; }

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
            MustAcceptTerms = login.MustAcceptTerms;
            CurrentTermsVersion = login.CurrentTermsVersion;
            return login.MustChangePassword;
        }

        public Task<TermsVersionView> GetCurrentTermsAsync() =>
            ApiClient.GetAsync<TermsVersionView>("auth/terms/current");

        public async Task AcceptTermsAsync(string versionCode)
        {
            var appVer = typeof(SessionClient).Assembly.GetName().Version?.ToString() ?? "1.0.0";
            await ApiClient.PostAsync<object>("auth/terms/accept", new { versionCode = versionCode, appVersion = appVer });
            MustAcceptTerms = false;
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
