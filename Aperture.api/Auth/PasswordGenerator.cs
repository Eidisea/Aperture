using System.Security.Cryptography;

namespace Aperture.Api.Auth
{
    /// <summary>Generates readable temporary passwords ("Lens-4827-Kite") shared by UserEndpoints and OnboardingService.</summary>
    public static class PasswordGenerator
    {
        private static readonly string[] Words =
        {
            "Lens", "Kite", "Film", "Iris", "Zoom", "Flash", "Prism", "Frame", "Glow", "Tripod", "Shutter", "Focus"
        };

        public static string TemporaryPassword()
        {
            var a = Words[RandomNumberGenerator.GetInt32(Words.Length)];
            var b = Words[RandomNumberGenerator.GetInt32(Words.Length)];
            var digits = RandomNumberGenerator.GetInt32(1000, 10000);
            return $"{a}-{digits}-{b}";
        }
    }
}
