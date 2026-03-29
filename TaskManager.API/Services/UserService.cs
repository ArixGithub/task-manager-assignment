using Microsoft.EntityFrameworkCore;
using TaskManager.API.Data;
using TaskManager.API.Models.DTOs;
using TaskManager.API.Models.Entities;

namespace TaskManager.API.Services;

public class UserService : IUserService
{
    private readonly AppDbContext _db;

    public UserService(AppDbContext db) => _db = db;

    public async Task<List<UserResponse>> GetUsersAsync() =>
        await _db.Users.Select(u => MapToResponse(u)).ToListAsync();

    public async Task<UserResponse?> GetUserByIdAsync(int id)
    {
        var user = await _db.Users.FindAsync(id);
        return user == null ? null : MapToResponse(user);
    }

    public async Task<UserResponse> CreateUserAsync(UserRequest request)
    {
        var user = new User
        {
            FullName = request.FullName,
            Telephone = request.Telephone,
            Email = request.Email,
            CreatedAt = DateTime.UtcNow
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        return MapToResponse(user);
    }

    public async Task<UserResponse?> UpdateUserAsync(int id, UserRequest request)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null) return null;

        user.FullName = request.FullName;
        user.Telephone = request.Telephone;
        user.Email = request.Email;
        await _db.SaveChangesAsync();
        return MapToResponse(user);
    }

    public async Task<bool> DeleteUserAsync(int id)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null) return false;
        _db.Users.Remove(user);
        await _db.SaveChangesAsync();
        return true;
    }

    private static UserResponse MapToResponse(User user) => new()
    {
        Id = user.Id,
        FullName = user.FullName,
        Telephone = user.Telephone,
        Email = user.Email,
        CreatedAt = user.CreatedAt
    };
}
