using System.Net.Http.Json;
using System.Text.Json;
using Siemens.Internship2026.GradeBook.Interfaces;
using Siemens.Internship2026.GradeBook.Models;

namespace Siemens.Internship2026.GradeBook.Repositories;

public sealed class GradeRepository : IGradeRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _client;
    private readonly string _url;

    public GradeRepository(HttpClient client, IConfiguration configuration)
    {
        _client = client;
        _url = configuration["GradesSource:Url"]
            ?? throw new InvalidOperationException("Configuration 'GradesSource:Url' is missing.");
    }

    public async Task<IEnumerable<Grade>> GetAllAsync()
    {
        var payload = await _client.GetFromJsonAsync<GradesPayload>(_url, JsonOptions);
        return payload?.Items ?? [];
    }

    public async Task<Grade?> GetByIdAsync(int id)
    {
        var grades = await GetAllAsync();
        return grades.FirstOrDefault(g => g.Id == id);
    }

    private sealed class GradesPayload
    {
        public List<Grade> Items { get; init; } = new();
    }
}
