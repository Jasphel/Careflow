using System.Net.Http;
using System.Text.Json;
using CareFlow.Models;
using Microsoft.Extensions.Configuration;

namespace CareFlow.Services;

public sealed class ShipmentApiService
{
    private static readonly HashSet<string> ValidStatuses =
        ["Pending", "InTransit", "Delivered", "Exception"];

    private readonly HttpClient _httpClient;
    private readonly string _baseUrl;
    private readonly string _endpointPath;
    private readonly string _testQuery;
    private readonly string _branchCode;

    public string BranchCode => _branchCode;

    public ShipmentApiService(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _baseUrl = configuration["HubLink:BaseUrl"] ?? "http://127.0.0.1:5080";
        _endpointPath = configuration["HubLink:EndpointPath"] ?? "/api/shipments";
        _testQuery = configuration["HubLink:TestQuery"] ?? string.Empty;
        _branchCode = configuration["HubLink:BranchCode"] ?? "BR-001";
        var timeout = int.TryParse(configuration["HubLink:TimeoutSeconds"], out var seconds)
            ? Math.Clamp(seconds, 1, 120)
            : 8;
        _httpClient.Timeout = TimeSpan.FromSeconds(timeout);
    }

    public async Task<IReadOnlyList<Shipment>> GetShipmentsAsync(CancellationToken cancellationToken = default)
    {
        if (!Uri.TryCreate(_baseUrl, UriKind.Absolute, out var baseUri) ||
            (baseUri.Scheme != Uri.UriSchemeHttp && baseUri.Scheme != Uri.UriSchemeHttps))
            throw new InvalidOperationException("The HubLink service address must be a valid HTTP or HTTPS URL.");

        if (!System.Text.RegularExpressions.Regex.IsMatch(_branchCode, "^BR-[0-9]{3}$"))
            throw new InvalidOperationException("Branch code must use the format BR-001.");

        var separator = _endpointPath.Contains('?') ? "&" : "?";
        var query = $"branchCode={Uri.EscapeDataString(_branchCode)}";
        if (!string.IsNullOrWhiteSpace(_testQuery)) query += "&" + _testQuery.TrimStart('?', '&');
        var relativePath = $"{_endpointPath.TrimStart('/')}";
        var requestUri = new Uri(baseUri.ToString().TrimEnd('/') + "/" + relativePath + separator + query);
        using var response = await _httpClient.GetAsync(requestUri, cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"The shipment service returned HTTP {(int)response.StatusCode} ({response.ReasonPhrase}).");

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object ||
            !root.TryGetProperty("branchCode", out var returnedBranch) || returnedBranch.GetString() != _branchCode ||
            !root.TryGetProperty("shipments", out var items) || items.ValueKind != JsonValueKind.Array)
            throw new JsonException("The service response does not contain the expected branchCode and shipments fields.");

        var shipments = new List<Shipment>();
        foreach (var item in items.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object ||
                !TryString(item, "trackingNumber", out var tracking) ||
                !TryString(item, "origin", out var origin) ||
                !TryString(item, "destination", out var destination) ||
                !TryString(item, "status", out var status) || !ValidStatuses.Contains(status) ||
                !item.TryGetProperty("lastUpdatedUtc", out var updatedElement) ||
                !DateTimeOffset.TryParse(updatedElement.GetString(), out var updated) ||
                !item.TryGetProperty("branchCode", out var itemBranch) || itemBranch.GetString() != _branchCode)
                throw new JsonException("A shipment is missing required fields or contains an invalid value.");

            shipments.Add(new Shipment
            {
                TrackingNumber = tracking,
                Origin = origin,
                Destination = destination,
                Status = status,
                LastUpdatedUtc = updated.ToUniversalTime()
            });
        }

        return shipments;
    }

    private static bool TryString(JsonElement item, string name, out string value)
    {
        value = string.Empty;
        if (!item.TryGetProperty(name, out var element) || element.ValueKind != JsonValueKind.String)
            return false;
        value = element.GetString() ?? string.Empty;
        return !string.IsNullOrWhiteSpace(value);
    }
}
