using Microsoft.EntityFrameworkCore;
using TaskManager.API.Data;
using TaskManager.API.Models.DTOs;

namespace TaskManager.API.Services;

public class TagService : ITagService
{
    private readonly AppDbContext _db;

    public TagService(AppDbContext db) => _db = db;

    public async Task<List<TagResponse>> GetTagsAsync()
    {
        return await _db.Tags
            .OrderBy(t => t.Name)
            .Select(t => new TagResponse { Id = t.Id, Name = t.Name })
            .ToListAsync();
    }
}
