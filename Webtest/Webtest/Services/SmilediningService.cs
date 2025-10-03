using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

public class SmilediningService : ISmilediningService
{
    private readonly HttpClient _client;
    private readonly ILogger<SmilediningService> _logger;
    private readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public SmilediningService(HttpClient client, ILogger<SmilediningService> logger)
    {
        _client = client;
        _logger = logger;
    }

    public async Task<JsonDocument?> SetupAsync(SetupRequest request, CancellationToken cancellationToken = default)
    {
        // Serialize ด้วย camelCase เพื่อให้ได้ "dateTime", "isGetValue", "isApi"
        var json = JsonSerializer.Serialize(request, _jsonOptions);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");

        // ส่ง POST กับ path ที่อยู่หลัง base address
        using var response = await _client.PostAsync("setup-dining/api/v3/cpxtransaction/setup", content, cancellationToken);

        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("Smiledining API returned {StatusCode}. Body: {Body}", response.StatusCode, body);
            return null; // หรือ throw new Exception(...) ขึ้นอยู่กับนโยบายโปรเจค
        }

        return JsonDocument.Parse(body);
    }
}
