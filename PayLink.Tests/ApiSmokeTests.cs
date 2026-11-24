using Microsoft.AspNetCore.Mvc.Testing;

namespace PayLink.Tests;

public class ApiSmokeTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public ApiSmokeTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task WeatherForecastEndpointReturnsSuccess()
    {
        using var response = await _client.GetAsync("/weatherforecast");

        Assert.True(response.IsSuccessStatusCode);
    }
}
