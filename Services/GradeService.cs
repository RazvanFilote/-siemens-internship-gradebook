using Siemens.Internship2026.GradeBook.Interfaces;
using Siemens.Internship2026.GradeBook.Models;

namespace Siemens.Internship2026.GradeBook.Services;

public sealed class GradeService : IGradeService
{
    private const decimal PassingThreshold = 5m;

    private readonly IGradeRepository _repository;

    public GradeService(IGradeRepository repository)
    {
        _repository = repository;
    }

    public Task<IEnumerable<Grade>> GetAllAsync() => _repository.GetAllAsync();

    public Task<Grade?> GetByIdAsync(int id) => _repository.GetByIdAsync(id);

    public async Task<IEnumerable<Grade>> GetTopPassingActiveAsync(int n)
    {
        var grades = await _repository.GetAllAsync();
        return grades
            .Where(g => g.IsActive && g.Value >= PassingThreshold)
            .Take(n);
    }
}
