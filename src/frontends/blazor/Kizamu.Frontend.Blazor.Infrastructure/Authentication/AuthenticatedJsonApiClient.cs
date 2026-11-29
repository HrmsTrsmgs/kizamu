using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization.Metadata;
using Kizamu.Frontend.Blazor.Presentation.Authentication;

namespace Kizamu.Frontend.Blazor.Infrastructure.Authentication;

static class AuthenticatedJsonApiClient
{
    internal static async Task<T?> SendAsync<T>(
        HttpClient client, string token, HttpRequestMessage request, JsonTypeInfo<T> jsonTypeInfo)
    {
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await client.SendAsync(request);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
            throw new AuthenticationRequiredException();
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync(jsonTypeInfo);
    }
}
