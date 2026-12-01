namespace JamQuest.Application.DTOs;

public record RegisterRequest(string Email, string Password);
public record LoginRequest(string Email, string Password);
public record AuthResponse(string Token, string RefreshToken, string Email, int UserId, DateTime ExpiresAt);
public record RefreshTokenRequest(string RefreshToken);
public record ChangePasswordRequest(string CurrentPassword, string NewPassword);
public record UserProfileDto(int Id, string Email, string Role, bool IsActive, DateTime CreatedAt);
