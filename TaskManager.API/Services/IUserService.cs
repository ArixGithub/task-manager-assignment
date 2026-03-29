using TaskManager.API.Models.DTOs;

namespace TaskManager.API.Services;

public interface IUserService
{
    Task<List<UserResponse>> GetUsersAsync();
    Task<UserResponse?> GetUserByIdAsync(int id);
    Task<UserResponse> CreateUserAsync(UserRequest request);
    Task<UserResponse?> UpdateUserAsync(int id, UserRequest request);
    Task<bool> DeleteUserAsync(int id);
}
