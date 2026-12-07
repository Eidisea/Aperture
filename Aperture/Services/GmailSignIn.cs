using System;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Aperture_CRM.Services
{
    /// <summary>
    /// Phase 8 (D7): Google's sign-in for a Desktop app client, the loopback way. Listens on 127.0.0.1 on a port the system
    /// picks (a TcpListener, so no admin rights or URL reservation), opens the system browser (Google refuses embedded
    /// browsers), and catches the one redirect with the code. PKCE: the verifier stays here until it goes to the API with the
    /// code; the API holds the client secret and does the exchange, so no token or secret is ever on this computer.
    /// </summary>
    public sealed class GmailSignIn
    {
        public string RedirectUri { get; private set; }
        public string CodeVerifier { get; } = Base64Url(Random(32));
        public string CodeChallenge => Base64Url(SHA256Hash(Encoding.ASCII.GetBytes(CodeVerifier)));
        public string State { get; } = Base64Url(Random(16));

        private TcpListener _listener;

        /// <summary>Starts listening; RedirectUri is set after this.</summary>
        public void Listen()
        {
            _listener = new TcpListener(IPAddress.Loopback, 0);
            _listener.Start();
            RedirectUri = $"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}/";
        }

        public static void OpenBrowser(string url) => Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });

        /// <summary>Waits for Google's redirect (3 minutes at most) and returns the code; throws with a readable message otherwise.</summary>
        public async Task<string> WaitForCodeAsync(CancellationToken ct)
        {
            try
            {
                var accept = _listener.AcceptTcpClientAsync();
                var done = await Task.WhenAny(accept, Task.Delay(TimeSpan.FromMinutes(3), ct));
                if (done != accept) throw new InvalidOperationException("The Google sign-in wasn't finished in 3 minutes. Click Connect Gmail to try again.");
                using (var client = accept.Result)
                using (var stream = client.GetStream())
                {
                    var buffer = new byte[8192];
                    var read = await stream.ReadAsync(buffer, 0, buffer.Length, ct);
                    var requestLine = Encoding.ASCII.GetString(buffer, 0, read).Split('\n')[0];   // GET /?state=..&code=.. HTTP/1.1
                    var parts = requestLine.Split(' ');
                    var query = parts.Length > 1 && parts[1].Contains("?") ? parts[1].Substring(parts[1].IndexOf('?') + 1) : "";
                    string code = null, state = null, error = null;
                    foreach (var pair in query.Split('&'))
                    {
                        var kv = pair.Split(new[] { '=' }, 2);
                        if (kv.Length != 2) continue;
                        var value = Uri.UnescapeDataString(kv[1].Replace('+', ' '));
                        if (kv[0] == "code") code = value; else if (kv[0] == "state") state = value; else if (kv[0] == "error") error = value;
                    }
                    var ok = error == null && code != null && state == State;
                    var page = "<!DOCTYPE html><html><head><meta charset=\"utf-8\"><title>Aperture CRM</title></head>" +
                        "<body style=\"font-family:Segoe UI,Arial,sans-serif;background:#F7F5F2;color:#1A1410;padding:48px\"><h1 style=\"font-size:22px\">" +
                        (ok ? "Gmail is connecting" : "Gmail wasn't connected") + "</h1><p>" +
                        (ok ? "You can close this tab and go back to Aperture CRM." : "Go back to Aperture CRM and click Connect Gmail again.") + "</p></body></html>";
                    var body = Encoding.UTF8.GetBytes(page);
                    var head = Encoding.ASCII.GetBytes($"HTTP/1.1 200 OK\r\nContent-Type: text/html; charset=utf-8\r\nContent-Length: {body.Length}\r\nConnection: close\r\n\r\n");
                    await stream.WriteAsync(head, 0, head.Length, ct);
                    await stream.WriteAsync(body, 0, body.Length, ct);
                    if (error == "access_denied") throw new InvalidOperationException("Gmail wasn't connected: the access was declined on Google's page.");
                    if (!ok) throw new InvalidOperationException("Gmail wasn't connected: Google's answer didn't match. Click Connect Gmail to try again.");
                    return code;
                }
            }
            finally { _listener.Stop(); }
        }

        private static byte[] Random(int n) { var b = new byte[n]; using (var r = RandomNumberGenerator.Create()) r.GetBytes(b); return b; }
        private static byte[] SHA256Hash(byte[] data) { using (var s = SHA256.Create()) return s.ComputeHash(data); }
        private static string Base64Url(byte[] b) => Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }
}
