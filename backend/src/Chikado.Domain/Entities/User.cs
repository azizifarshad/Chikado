using Chikado.Domain.Enums;

namespace Chikado.Domain.Entities;

public sealed class User
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public required string Username { get; set; }
    public required string PhoneNumber { get; set; }
    public required string Name { get; set; }
    public string? Bio { get; set; }
    public string? AvatarUrl { get; set; }
    public string? CoverUrl { get; set; }
    public required string PasswordHash { get; set; }
    public required DateOnly BirthDate { get; set; }
    public UserGender Gender { get; set; } = UserGender.PreferNotToSay;
    public UserRole Role { get; set; } = UserRole.User;
    public bool IsPhoneVerified { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<Wishlist> Wishlists { get; set; } = [];
    public ICollection<RefreshToken> RefreshTokens { get; set; } = [];
    public ICollection<UserFollow> Followers { get; set; } = [];
    public ICollection<UserFollow> Following { get; set; } = [];
    public ICollection<Contact> Contacts { get; set; } = [];
    public ICollection<CalendarEvent> CalendarEvents { get; set; } = [];
    public ICollection<Notification> Notifications { get; set; } = [];
}
