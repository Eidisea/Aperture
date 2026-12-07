using System;
using System.Configuration;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using Aperture_CRM.Services.Offline;

namespace Aperture_CRM.Services
{
    /// <summary>
    /// The only way the client reaches data: one HttpClient pointed at Aperture.api,
    /// carrying the logged-in user's bearer token. Nothing in the client talks to SQL.
    /// </summary>
    public static class ApiClient
    {
        private static readonly HttpClient Http;

        private static readonly JsonSerializerSettings Json = new JsonSerializerSettings
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            NullValueHandling = NullValueHandling.Include,
            DateTimeZoneHandling = DateTimeZoneHandling.Unspecified
        };

        static ApiClient()
        {
            // TLS 1.2 for the HTTPS API (development and the later hosted deployment).
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            // PERF-08: the screens send several requests at once (Home, the dashboard), so .NET Framework's default of 2
            // connections per server would queue them; no 100-continue round trip before a body; no Nagle delay on small requests
            ServicePointManager.DefaultConnectionLimit = 16;
            ServicePointManager.Expect100Continue = false;
            ServicePointManager.UseNagleAlgorithm = false;

            var baseUrl = ConfigurationManager.AppSettings["ApiBaseUrl"] ?? "https://localhost:7117/";
            if (!baseUrl.EndsWith("/")) baseUrl += "/";
            // the API compresses its JSON (PERF-08); the handler asks for gzip or deflate and unpacks the answer
            var handler = new HttpClientHandler { AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate };
            Http = new HttpClient(handler) { BaseAddress = new Uri(baseUrl), Timeout = TimeSpan.FromSeconds(100) };
            Http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        }

        public static void SetToken(string token) =>
            Http.DefaultRequestHeaders.Authorization =
                string.IsNullOrEmpty(token) ? null : new AuthenticationHeaderValue("Bearer", token);

        public static Task<T> GetAsync<T>(string path, CancellationToken ct = default(CancellationToken)) =>
            SendAsync<T>(HttpMethod.Get, path, null, ct);

        public static Task<T> PostAsync<T>(string path, object body) => SendAsync<T>(HttpMethod.Post, path, body);

        public static Task<T> PutAsync<T>(string path, object body) => SendAsync<T>(HttpMethod.Put, path, body);

        public static Task PostAsync(string path, object body) => SendAsync<object>(HttpMethod.Post, path, body);

        public static Task PutAsync(string path, object body) => SendAsync<object>(HttpMethod.Put, path, body);

        public static Task<T> DeleteAsync<T>(string path) => SendAsync<T>(HttpMethod.Delete, path, null);

        /// <summary>Downloads a file (e.g. the locked PDF report).</summary>
        public static async Task<byte[]> GetBytesAsync(string path)
        {
            using (var response = await Http.GetAsync(Trim(path)).ConfigureAwait(false))
            {
                await EnsureSuccessAsync(response).ConfigureAwait(false);
                return await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
            }
        }

        private static async Task<T> SendAsync<T>(HttpMethod method, string path, object body,
            CancellationToken ct = default(CancellationToken))
        {
            using (var request = new HttpRequestMessage(method, Trim(path)))
            {
                if (body != null)
                    request.Content = new StringContent(
                        JsonConvert.SerializeObject(body, Json), Encoding.UTF8, "application/json");

                HttpResponseMessage response;
                var path0 = Trim(path);
                try
                {
                    response = await Http.SendAsync(request, ct).ConfigureAwait(false);
                }
                catch (HttpRequestException ex)
                {
                    // Revisions R1: offline. The store lists the offline forms need come from their last answer;
                    // everything else says it needs the connection.
                    Services.Offline.Offline.MarkOffline();
                    if (method == HttpMethod.Get && Services.Offline.Offline.IsStarted && Services.Offline.Offline.IsCachedPath(path0)
                        && Services.Offline.OfflineStore.LoadResponse(path0) is string cached)
                        return JsonConvert.DeserializeObject<T>(cached, Json);
                    throw new ApiException(0, Services.Offline.Offline.IsStarted ? Services.Offline.Offline.OfflineMessage
                        : "Can't reach the server. Your changes weren't saved. Check the connection and try again.", ex);   // plan section 7
                }
                catch (TaskCanceledException) when (ct.IsCancellationRequested)
                {
                    throw new OperationCanceledException(ct);   // a newer request replaced this one
                }
                catch (TaskCanceledException)
                {
                    throw new ApiException(0, "The server took too long to answer. Your changes weren't saved. Try again.");
                }
                Services.Offline.Offline.MarkOnline();   // any answer means the API is reachable again

                using (response)
                {
                    await EnsureSuccessAsync(response).ConfigureAwait(false);
                    var text = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    if (method == HttpMethod.Get && Services.Offline.Offline.IsStarted && Services.Offline.Offline.IsCachedPath(path0))
                        Services.Offline.OfflineStore.SaveResponse(path0, text);
                    if (typeof(T) == typeof(object) || string.IsNullOrWhiteSpace(text)) return default(T);
                    return JsonConvert.DeserializeObject<T>(text, Json);
                }
            }
        }

        private static string Trim(string path) => path.TrimStart('/');

        /// <summary>A body as the API will receive it (camelCase), for the offline queue.</summary>
        public static JObject ToJObject(object body) => JObject.FromObject(body, JsonSerializer.Create(Json));

        /// <summary>Turns an error response (ProblemDetails) into a readable ApiException.</summary>
        private static async Task EnsureSuccessAsync(HttpResponseMessage response)
        {
            if (response.IsSuccessStatusCode) return;

            var status = (int)response.StatusCode;
            string message = null, field = null;
            JObject problem = null;
            try
            {
                var text = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                if (!string.IsNullOrWhiteSpace(text) && text.TrimStart().StartsWith("{"))
                {
                    var json = JObject.Parse(text);
                    problem = json;
                    message = (string)json["detail"] ?? (string)json["title"];
                    field = (string)json["field"];   // the field an error belongs to, when the API names one
                    if (json["errors"] is JObject errors)
                    {
                        var sb = new StringBuilder();
                        foreach (var e in errors.Properties())
                            foreach (var m in e.Value) sb.AppendLine("• " + m);
                        if (sb.Length > 0) message = sb.ToString().Trim();
                    }
                }
            }
            catch (JsonException) { /* not JSON: fall back to the status text */ }

            if (string.IsNullOrWhiteSpace(message))
            {
                switch (status)
                {
                    case 401: message = "Your session has ended. Please log in again."; break;
                    case 403: message = "You do not have permission to do this."; break;
                    case 404: message = "That record was not found."; break;
                    default: message = $"The server returned {status} {response.ReasonPhrase}."; break;
                }
            }
            throw new ApiException(status, message) { Field = field, Problem = problem };
        }
    }

    /// <summary>An API error with its HTTP status (401, 403, 409...) and a message for the user.</summary>
    public sealed class ApiException : Exception
    {
        public int StatusCode { get; }

        public ApiException(int statusCode, string message, Exception inner = null) : base(message, inner) => StatusCode = statusCode;

        /// <summary>The request field the error is about ("receiptNo"), when the API names one; null otherwise.</summary>
        public string Field { get; set; }

        /// <summary>The whole problem response, for extra values such as a sale line's "line" and "onHand".</summary>
        public JObject Problem { get; set; }

        /// <summary>An extra value of the problem response, or null.</summary>
        public int? Extra(string name) => Problem?[name]?.Type == JTokenType.Integer ? (int?)Problem[name] : null;
        public string ExtraText(string name) => Problem?[name]?.Type == JTokenType.String ? (string)Problem[name] : null;

        /// <summary>True when the server could not be reached at all (no HTTP status).</summary>
        public bool IsUnreachable => StatusCode == 0;

        public bool IsConflict => StatusCode == 409;
        public bool IsForbidden => StatusCode == 403;
        public bool IsUnauthorized => StatusCode == 401;
    }
}
