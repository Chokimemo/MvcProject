using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

public interface ISmilediningService
{
    Task<JsonDocument?> SetupAsync(SetupRequest request, CancellationToken cancellationToken = default);
}
