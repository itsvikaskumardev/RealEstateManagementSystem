using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace RealEstate.IntegrationTests
{
    public class ApiSmokeTests : IClassFixture<RealEstateWebApplicationFactory>
    {
        private readonly HttpClient _client;

        public ApiSmokeTests(RealEstateWebApplicationFactory factory)
        {
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task GetAlive_ReturnsHealthyStatus()
        {
            var response = await _client.GetAsync("/alive");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadAsStringAsync();
            Assert.Contains("Healthy", body);
        }

        [Fact]
        public async Task GetHealth_IncludesPostgreSqlCheck()
        {
            var response = await _client.GetAsync("/health");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadAsStringAsync();
            Assert.Contains("postgresql", body);
        }

        [Fact]
        public async Task PostRegister_WithInvalidPayload_ReturnsApiResponse400WithCorsHeaders()
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/register")
            {
                Content = JsonContent.Create(new
                {
                    name = "",
                    email = "not-an-email",
                    password = "123",
                    role = "Buyer"
                })
            };
            request.Headers.Add("Origin", "http://localhost:5173");

            var response = await _client.SendAsync(request);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.True(response.Headers.TryGetValues("Access-Control-Allow-Origin", out var origins));
            Assert.Contains("http://localhost:5173", origins);

            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Assert.False(json.RootElement.GetProperty("success").GetBoolean());
            Assert.Equal(400, json.RootElement.GetProperty("statusCode").GetInt32());
            Assert.True(json.RootElement.GetProperty("errors").GetArrayLength() > 0);
        }

        [Fact]
        public async Task GetPropertyCounts_ReturnsApiResponseEnvelopeAndApiVersionHeader()
        {
            var response = await _client.GetAsync("/api/property/counts");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.True(response.Headers.TryGetValues("api-supported-versions", out var versions));
            Assert.Contains("1.0", versions);

            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Assert.True(json.RootElement.GetProperty("success").GetBoolean());
            Assert.Equal(200, json.RootElement.GetProperty("statusCode").GetInt32());
            Assert.Equal(JsonValueKind.Object, json.RootElement.GetProperty("data").ValueKind);
        }
    }
}
