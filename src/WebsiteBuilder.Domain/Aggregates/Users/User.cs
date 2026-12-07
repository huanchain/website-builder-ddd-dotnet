using WebsiteBuilder.Domain.Common;

namespace WebsiteBuilder.Domain.Aggregates.Users;

public enum UserRole
{
    Creator = 0,
    Admin = 1
}

public sealed record UserRegisteredEvent(Guid UserId, string Email, string FullName) : DomainEvent;

public sealed class User : AggregateRoot
{
    public Email Email { get; private set; } = null!;
    public string FullName { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public UserRole Role { get; private set; }
    public bool IsActive { get; private set; }

    private User() { }

    private User(Guid id, Email email, string fullName, string passwordHash, UserRole role)
        : base(id)
    {
        Email = email;
        FullName = fullName;
        PasswordHash = passwordHash;
        Role = role;
        IsActive = true;
    }

    public static User Register(string email, string fullName, string passwordHash, UserRole role = UserRole.Creator)
    {
        var validatedEmail = Email.Create(email);

        if (string.IsNullOrWhiteSpace(fullName) || fullName.Trim().Length < 2)
        {
            throw new DomainException("Full name must be at least 2 characters long.", "INVALID_FULL_NAME");
        }

        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new DomainException("Password hash is required.", "INVALID_PASSWORD");
        }

        var user = new User(Guid.NewGuid(), validatedEmail, fullName.Trim(), passwordHash, role);
        user.RaiseDomainEvent(new UserRegisteredEvent(user.Id, user.Email.Value, user.FullName));
        return user;
    }

    public void UpdateProfile(string fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName) || fullName.Trim().Length < 2)
        {
            throw new DomainException("Full name must be at least 2 characters long.", "INVALID_FULL_NAME");
        }

        FullName = fullName.Trim();
        Touch();
    }

    public void Deactivate()
    {
        IsActive = false;
        Touch();
    }
}
