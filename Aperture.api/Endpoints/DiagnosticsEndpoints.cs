using System.Runtime.InteropServices;
using Aperture.api.Reports;
using MigraDoc.DocumentObjectModel;
using MigraDoc.Rendering;

namespace Aperture.api.Endpoints
{
    /// <summary>
    /// Revisions R5, TEMPORARY: does ScottPlot (SkiaSharp) draw on this host, and does a PDF with that chart build? Anonymous so the
    /// check needs no sign-in on the host; it uses sample numbers only, no tenant data. Off by default: set Diagnostics:ChartCheck =
    /// true on the host to run the check (the R5 host check was skipped by the user's decision while the API isn't deployed).
    /// GET /diag/chart-check            -> a one-page test BI PDF with Graph 1 drawn by ScottPlot as a PNG
    /// GET /diag/chart-check?format=json -> what was checked, step by step
    /// </summary>
    public static class DiagnosticsEndpoints
    {
        public static void MapDiagnosticsEndpoints(this WebApplication app)
        {
            if (!app.Configuration.GetValue("Diagnostics:ChartCheck", false)) return;   // off unless switched on for a host check
            app.MapGet("/diag/chart-check", (string? format) =>
            {
                var steps = new List<object>();
                var step = "start";
                try
                {
                    step = "environment";
                    steps.Add(new
                    {
                        step, os = RuntimeInformation.OSDescription, arch = RuntimeInformation.ProcessArchitecture.ToString(),
                        dotnet = RuntimeInformation.FrameworkDescription, baseDir = AppContext.BaseDirectory
                    });

                    step = "fonts";
                    var inter = BiCharts.EnsureFonts();
                    var windowsFonts = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
                    var segoe = File.Exists(Path.Combine(windowsFonts, "segoeui.ttf"));
                    steps.Add(new { step, interFiles = inter, windowsFontFolder = windowsFonts, segoeUiReadable = segoe });

                    step = "skiasharp";
                    var skia = typeof(SkiaSharp.SKBitmap).Assembly.GetName().Version?.ToString();
                    using (var bmp = new SkiaSharp.SKBitmap(8, 8)) { }   // loads the native libSkiaSharp
                    steps.Add(new { step, managed = skia, native = "loaded" });

                    step = "scottplot";
                    var sample = new List<(string, int, int)>();
                    var rnd = new Random(7);
                    for (var i = 0; i < 13; i++)
                        sample.Add((DateTime.Today.AddMonths(i - 12).ToString("yyyy-MM"), rnd.Next(2, 12), rnd.Next(25, 70)));
                    var png = BiCharts.Png(BiCharts.ReturningVsNew(sample), 640, 300);
                    steps.Add(new { step, version = typeof(ScottPlot.Plot).Assembly.GetName().Version?.ToString(), pngBytes = png.Length });

                    step = "pdf";
                    WindowsFontResolver.EnsureInstalled();
                    var doc = new Document();
                    var section = doc.AddSection();
                    section.AddParagraph("Aperture CRM · chart check (sample numbers, no tenant data)").Format.Font.Size = 14;
                    section.AddParagraph($"Host: {RuntimeInformation.OSDescription} · {RuntimeInformation.ProcessArchitecture} · {RuntimeInformation.FrameworkDescription}");
                    section.AddParagraph("Graph 1. Are we keeping the customers we win? (stacked area, drawn by ScottPlot as a PNG)");
                    var image = section.AddImage("base64:" + Convert.ToBase64String(png));
                    image.Width = Unit.FromCentimeter(16);
                    var renderer = new PdfDocumentRenderer { Document = doc };
                    renderer.RenderDocument();
                    using var ms = new MemoryStream();
                    renderer.PdfDocument.Save(ms);
                    var pdf = ms.ToArray();
                    steps.Add(new { step, pdfBytes = pdf.Length });

                    return string.Equals(format, "json", StringComparison.OrdinalIgnoreCase)
                        ? Results.Ok(new { ok = true, steps })
                        : Results.File(pdf, "application/pdf", "aperture-chart-check.pdf");
                }
                catch (Exception ex)
                {
                    var inner = ex;
                    while (inner.InnerException != null) inner = inner.InnerException;
                    return Results.Json(new { ok = false, failedAt = step, error = inner.GetType().FullName, message = inner.Message, steps }, statusCode: 500);
                }
            }).AllowAnonymous();
        }
    }
}
