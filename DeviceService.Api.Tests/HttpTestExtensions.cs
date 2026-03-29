using System.Net.Http.Json;
using System.Text.Json;

namespace DeviceService.Api.Tests
{
    internal static class HttpTestExtensions
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public static Task<T?> ReadJsonAsync<T>(this HttpResponseMessage response) =>
            response.Content.ReadFromJsonAsync<T>(JsonOptions);

        public static Guid GetCreatedId(this HttpResponseMessage response)
        {
            var location = response.Headers.Location?.OriginalString
                ?? throw new InvalidOperationException("Location header is missing.");

            var id = location.TrimEnd('/').Split('/').Last();
            return Guid.Parse(id);
        }
    }
}
