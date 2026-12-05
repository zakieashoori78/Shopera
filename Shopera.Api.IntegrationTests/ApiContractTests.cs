using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace Shopera.Api.IntegrationTests;

public sealed class ApiContractTests(ApiTestFixture fixture) : IClassFixture<ApiTestFixture>
{

    [Fact]
    public async Task LivenessEndpoint_DoesNotDependOnDatabaseHealth()
    {
        using var response = await fixture.Client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ReadinessEndpoint_ReportsDatabaseConnectivity()
    {
        using var response = await fixture.Client.GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }


    [Fact]
    public async Task HealthEndpoint_ReturnsCorrelationIdHeader()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        request.Headers.Add("X-Correlation-ID", "phase9-correlation-001");

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal("phase9-correlation-001",
            response.Headers.GetValues("X-Correlation-ID").Single());
    }

    [Fact]
    public async Task ProductList_RejectsInvalidPaginationWithValidationProblem()
    {
        using var response = await fixture.Client.GetAsync("/api/product?page=0&pageSize=20");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"errors\"", body.ToLowerInvariant());
        Assert.Contains("\"traceid\"", body.ToLowerInvariant());
    }

    [Fact]
    public async Task ProductWrite_RequiresAdminAuthentication()
    {
        using var response = await fixture.Client.PostAsJsonAsync("/api/product", new
        {
            title = "Test product",
            description = "Test description",
            price = 10m,
            stock = 5,
            categoryId = 1
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task MissingProduct_ReturnsStandardProblemDetails()
    {
        using var response = await fixture.Client.GetAsync("/api/product/2147483000");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"traceid\"", body.ToLowerInvariant());
    }

    [Fact]
    public async Task LoginEndpoint_EnforcesAuthenticationRateLimit()
    {
        HttpResponseMessage? lastResponse = null;
        for (var request = 0; request < 11; request++)
        {
            lastResponse?.Dispose();
            lastResponse = await fixture.Client.PostAsJsonAsync("/api/auth/login", new
            {
                userName = "missing-user",
                password = "Incorrect-Password-123!"
            });
        }

        using (lastResponse)
        {
            Assert.Equal((HttpStatusCode)429, lastResponse!.StatusCode);
            Assert.Equal("application/problem+json", lastResponse.Content.Headers.ContentType?.MediaType);
        }
    }
}
