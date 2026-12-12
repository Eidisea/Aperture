using PdfSharp.Fonts;

namespace Aperture.Api.Reports
{
    /// <summary>
    /// PDFsharp 6 (Core build) needs to be told where font files are. The reports use
    /// Segoe UI from the Windows font folder; any other family name falls back to it.
    /// </summary>
    public sealed class WindowsFontResolver : IFontResolver
    {
        private static readonly string FontDir =
            Environment.GetFolderPath(Environment.SpecialFolder.Fonts);

        // face name -> file name
        private static readonly Dictionary<string, string> Files = new()
        {
            ["SegoeUI#"] = "segoeui.ttf",
            ["SegoeUI#b"] = "segoeuib.ttf",
            ["SegoeUI#i"] = "segoeuii.ttf",
            ["SegoeUI#bi"] = "segoeuiz.ttf",
        };

        public FontResolverInfo? ResolveTypeface(string familyName, bool isBold, bool isItalic)
        {
            var face = "SegoeUI#" + (isBold ? "b" : "") + (isItalic ? "i" : "");
            return new FontResolverInfo(face);
        }

        public byte[]? GetFont(string faceName)
        {
            var file = Files.TryGetValue(faceName, out var f) ? f : Files["SegoeUI#"];
            var path = Path.Combine(FontDir, file);
            if (!File.Exists(path)) path = Path.Combine(FontDir, "arial.ttf");
            return File.ReadAllBytes(path);
        }

        private static int _installed;

        /// <summary>Installs the resolver once per process.</summary>
        public static void EnsureInstalled()
        {
            if (Interlocked.Exchange(ref _installed, 1) == 0 && GlobalFontSettings.FontResolver == null)
                GlobalFontSettings.FontResolver = new WindowsFontResolver();
        }
    }
}
