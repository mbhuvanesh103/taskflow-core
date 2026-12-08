using EnterpriseTaskManagement.Application.Common.Exceptions;
using EnterpriseTaskManagement.Application.Features.Auth.Commands.Login;
using EnterpriseTaskManagement.Application.Interfaces.Authentication;
using EnterpriseTaskManagement.Application.Interfaces.Persistence;
using EnterpriseTaskManagement.Domain.Entities.Users;
using EnterpriseTaskManagement.Domain.ValueObjects;
using EnterpriseTaskManagement.Infrastructure.Authentication;

using Microsoft.Extensions.Options;

namespace EnterpriseTaskManagement.Tests.Authentication;

public sealed class LoginCommandHandlerTests
{
    private const string Password = "Correct-Horse-1";

    private static JwtSettings Settings() => new()
    {
        Issuer = "taskflow-tests",
        Audience = "taskflow-tests",
        SecretKey = new string('k', 64),
        ExpirationMinutes = 15,
    };

    private static LoginCommandHandler CreateHandler(
        IPasswordHasher hasher,
        params User[] users) =>
        new(
            new FakeUserRepository(users),
            hasher,
            new JwtTokenService(Options.Create(Settings())));

    private static User CreateUser(
        PasswordHasher hasher,
        bool isActive = true,
        UserRole role = UserRole.Employee,
        string? passwordHash = null) =>
        User.Rehydrate(
            Guid.NewGuid(),
            Guid.NewGuid(),
            FullName.Create("Grace", "Hopper"),
            Email.Create("grace@example.com"),
            EmployeeCode.Create("EMP000123"),
            Guid.NewGuid(),
            isActive,
            role,
            passwordHash ?? hasher.Hash(Password));

    [Fact]
    public async Task Handle_ReturnsTokenAndIdentityForValidCredentials()
    {
        var hasher = new PasswordHasher();
        User user = CreateUser(hasher, role: UserRole.Admin);

        LoginResponse response = await CreateHandler(hasher, user)
            .Handle(new LoginCommand("Grace@Example.com", Password), CancellationToken.None);

        Assert.False(string.IsNullOrWhiteSpace(response.AccessToken));
        Assert.Equal(user.PublicId, response.UserPublicId);
        Assert.Equal("Grace Hopper", response.FullName);
        Assert.Equal("grace@example.com", response.Email);
        Assert.Equal("Admin", response.Role);
        Assert.True(response.ExpiresAt > DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task Handle_NormalizesEmailBeforeLookup()
    {
        var hasher = new PasswordHasher();
        User user = CreateUser(hasher);

        LoginResponse response = await CreateHandler(hasher, user)
            .Handle(new LoginCommand("  GRACE@EXAMPLE.COM  ", Password), CancellationToken.None);

        Assert.Equal("grace@example.com", response.Email);
    }

    [Fact]
    public async Task Handle_RejectsUnknownEmail()
    {
        var hasher = new PasswordHasher();

        await Assert.ThrowsAsync<AuthenticationFailedException>(
            () => CreateHandler(hasher)
                .Handle(new LoginCommand("nobody@example.com", Password), CancellationToken.None));
    }

    private sealed class CountingHasher : IPasswordHasher
    {
        private readonly PasswordHasher _inner = new();

        public int VerifyCalls { get; private set; }

        public int LastVerifyIterations { get; private set; }

        public string Hash(string password)
        {
            try
            {
                return _inner.Hash(password);
            }
            finally
            {
                VerifyCalls++;
            }
        }

        public bool Verify(string password, string passwordHash)
        {
            try
            {
                LastVerifyIterations = int.TryParse(
                    passwordHash.Split('.')[1],
                    out int iterations)
                    ? iterations
                    : 0;
                return _inner.Verify(password, passwordHash);
            }
            finally
            {
                VerifyCalls++;
            }
        }
    }

    /// <summary>
    /// In addition to the generic failure (see the neighbour test), the
    /// unknown-account path must burn the same PBKDF2 work as a real check —
    /// otherwise response timing reveals whether an email address exists.
    /// </summary>
    [Fact]
    public async Task Handle_UnknownAccount_StillBurnsTheFullPasswordVerification()
    {
        var hasher = new CountingHasher();

        await Assert.ThrowsAsync<AuthenticationFailedException>(
            () => CreateHandler(hasher)
                .Handle(new LoginCommand("nobody@example.com", Password), CancellationToken.None));

        Assert.Equal(1, hasher.VerifyCalls);
        Assert.Equal(210_000, hasher.LastVerifyIterations);
    }

    [Fact]
    public async Task Handle_AccountWithoutPassword_BurnsTheFullPasswordVerification()
    {
        var hasher = new CountingHasher();
        User user = User.Rehydrate(
            Guid.NewGuid(),
            Guid.NewGuid(),
            FullName.Create("Grace", "Hopper"),
            Email.Create("grace@example.com"),
            EmployeeCode.Create("EMP000123"),
            Guid.NewGuid(),
            isActive: true,
            passwordHash: null);

        await Assert.ThrowsAsync<AuthenticationFailedException>(
            () => CreateHandler(hasher, user)
                .Handle(new LoginCommand("grace@example.com", Password), CancellationToken.None));

        Assert.Equal(1, hasher.VerifyCalls);
        Assert.Equal(210_000, hasher.LastVerifyIterations);
    }

    [Fact]
    public async Task Handle_RejectsWrongPassword()
    {
        var hasher = new PasswordHasher();
        User user = CreateUser(hasher);

        await Assert.ThrowsAsync<AuthenticationFailedException>(
            () => CreateHandler(hasher, user)
                .Handle(new LoginCommand("grace@example.com", "wrong-password"), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_RejectsAccountWithoutPassword()
    {
        var hasher = new PasswordHasher();
        User user = User.Rehydrate(
            Guid.NewGuid(),
            Guid.NewGuid(),
            FullName.Create("Grace", "Hopper"),
            Email.Create("grace@example.com"),
            EmployeeCode.Create("EMP000123"),
            Guid.NewGuid(),
            isActive: true,
            passwordHash: null);

        await Assert.ThrowsAsync<AuthenticationFailedException>(
            () => CreateHandler(hasher, user)
                .Handle(new LoginCommand("grace@example.com", Password), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_RejectsInactiveAccount()
    {
        var hasher = new PasswordHasher();
        User user = CreateUser(hasher, isActive: false);

        await Assert.ThrowsAsync<AuthenticationFailedException>(
            () => CreateHandler(hasher, user)
                .Handle(new LoginCommand("grace@example.com", Password), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_RejectsDeletedAccount()
    {
        var hasher = new PasswordHasher();
        User user = CreateUser(hasher);
        user.Delete("tester");

        await Assert.ThrowsAsync<AuthenticationFailedException>(
            () => CreateHandler(hasher, user)
                .Handle(new LoginCommand("grace@example.com", Password), CancellationToken.None));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-an-email")]
    public async Task Handle_RejectsMalformedEmailWithoutLeakingReason(string email)
    {
        var hasher = new PasswordHasher();

        AuthenticationFailedException error =
            await Assert.ThrowsAsync<AuthenticationFailedException>(
                () => CreateHandler(hasher)
                    .Handle(new LoginCommand(email, Password), CancellationToken.None));

        Assert.Equal(AuthenticationFailedException.GenericMessage, error.Message);
        Assert.DoesNotContain("not-an-email", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class FakeUserRepository : IUserRepository
    {
        private readonly List<User> _users;

        public FakeUserRepository(IEnumerable<User> users) => _users = users.ToList();

        public Task AddAsync(User user, CancellationToken cancellationToken)
        {
            _users.Add(user);
            return Task.CompletedTask;
        }

        public Task<List<User>> GetAllAsync(Guid? departmentId, CancellationToken cancellationToken) =>
            Task.FromResult(
                _users
                    .Where(user => !user.IsDeleted)
                    .Where(user => departmentId is null || user.DepartmentId == departmentId)
                    .ToList());

        public Task<List<User>> GetAllIncludingDeletedAsync(CancellationToken cancellationToken) =>
            Task.FromResult(_users.OrderBy(user => user.PublicId).ToList());

        public Task<List<User>> SearchAsync(
            Guid? departmentId,
            string? search,
            UserRole? role,
            bool? isActive,
            CancellationToken cancellationToken) =>
            Task.FromResult(
                _users
                    .Where(user => !user.IsDeleted)
                    .Where(user => departmentId is null || user.DepartmentId == departmentId)
                    .Where(user => role is null || user.Role == role)
                    .Where(user => isActive is null || user.IsActive == isActive)
                    .ToList());

        public Task<int> CountAsync(Guid? departmentId, CancellationToken cancellationToken) =>
            Task.FromResult(
                _users.Count(user =>
                    !user.IsDeleted
                    && (departmentId is null || user.DepartmentId == departmentId)));

        public Task<User?> GetByPublicIdAsync(string publicId, CancellationToken cancellationToken) =>
            Task.FromResult(
                Guid.TryParse(publicId, out Guid parsed)
                    ? _users.FirstOrDefault(user => user.PublicId == parsed)
                    : null);

        public Task<User?> GetByPublicIdIncludingDeletedAsync(
            string publicId,
            CancellationToken cancellationToken) =>
            Task.FromResult(
                Guid.TryParse(publicId, out Guid parsed)
                    ? _users.FirstOrDefault(user => user.PublicId == parsed)
                    : null);

        public Task<int> CountActiveAdminsAsync(CancellationToken cancellationToken) =>
            Task.FromResult(
                _users.Count(user =>
                    !user.IsDeleted
                    && user.IsActive
                    && user.Role == UserRole.Admin));

        public Task<int> CountActiveByDepartmentAsync(
            Guid departmentPublicId,
            CancellationToken cancellationToken) =>
            Task.FromResult(
                _users.Count(user =>
                    !user.IsDeleted
                    && user.IsActive
                    && user.DepartmentId == departmentPublicId));

        public Task<User?> GetByEmailAsync(Email email, CancellationToken cancellationToken) =>
            Task.FromResult(
                _users.FirstOrDefault(
                    user => string.Equals(user.Email.Value, email.Value, StringComparison.Ordinal)));

        public Task<bool> EmailExistsAsync(
            string email,
            Guid? excludingUserPublicId,
            CancellationToken cancellationToken) =>
            Task.FromResult(
                _users.Any(user =>
                    string.Equals(user.Email.Value, email.Trim().ToLowerInvariant(), StringComparison.Ordinal)
                    && (excludingUserPublicId is null || user.PublicId != excludingUserPublicId)));

        public Task<bool> EmployeeCodeExistsAsync(
            string employeeCode,
            Guid? excludingUserPublicId,
            CancellationToken cancellationToken) =>
            Task.FromResult(
                _users.Any(user =>
                    string.Equals(user.EmployeeCode.Value, employeeCode.Trim().ToUpperInvariant(), StringComparison.Ordinal)
                    && (excludingUserPublicId is null || user.PublicId != excludingUserPublicId)));

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
