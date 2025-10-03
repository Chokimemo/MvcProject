using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Memory;
using YourNamespace.Models;

namespace YourNamespace.Services
{
    public class DbService
    {
        private readonly string _filePath;
        private readonly IMemoryCache _cache;
        private readonly JsonSerializerOptions _opts = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        public DbService(IWebHostEnvironment env, IMemoryCache cache)
        {
            // สมมติวาง db.txt ที่ wwwroot/data/db.txt
            _filePath = Path.Combine(env.WebRootPath ?? env.ContentRootPath, "data", "db.txt");
            _cache = cache;
        }

        // คืนค่า DbRoot (cached 60 วินาที เพื่อไม่ต้องอ่านไฟล์บ่อย)
        public async Task<DbRoot?> GetDbAsync()
        {
            return await _cache.GetOrCreateAsync("dbroot-cache", async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60);
                if (!File.Exists(_filePath)) return null;
                var json = await File.ReadAllTextAsync(_filePath);
                return JsonSerializer.Deserialize<DbRoot>(json, _opts);
            });
        }
    }
}
