using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Logopedia.Core.Common;
using Logopedia.Core.Data;
using Logopedia.Infrastructure.Services;
using Logopedia.Tests.Helpers;

namespace Logopedia.Tests.Services;

public sealed class UserProfileServiceTests
{
    private static (UserProfileService Service, ApplicationDbContext Db) CreateService()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new ApplicationDbContext(options);
        var factory = new TestDbContextFactory(options);
        return (new UserProfileService(factory), db);
    }

    private static async Task SeedUsersAsync(ApplicationDbContext db, params (string Id, string Email, string? Nick)[] users)
    {
        foreach (var (id, email, nick) in users)
        {
            db.Users.Add(new ApplicationUser
            {
                Id = id,
                Email = email,
                UserName = email,
                NormalizedEmail = email.ToUpperInvariant(),
                NormalizedUserName = email.ToUpperInvariant(),
                DisplayName = nick,
                NormalizedDisplayName = nick is null ? null : UserProfileService.Normalize(nick)
            });
        }
        await db.SaveChangesAsync();
    }

    private static async Task AssignAdminRoleAsync(ApplicationDbContext db, string userId)
    {
        const string roleId = "role-admin";
        if (!await db.Roles.AnyAsync(r => r.Id == roleId))
        {
            db.Roles.Add(new IdentityRole
            {
                Id = roleId,
                Name = "Admin",
                NormalizedName = "ADMIN"
            });
        }
        db.UserRoles.Add(new IdentityUserRole<string>
        {
            UserId = userId,
            RoleId = roleId
        });
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task SetDisplayNameAsync_ValidNick_PersistsTrimmedValue()
    {
        var (svc, db) = CreateService();
        await using var _ = db;
        await SeedUsersAsync(db, ("user-A", "a@test.com", null));

        var result = await svc.SetDisplayNameAsync("user-A", "  Marcin_92  ");

        Assert.True(result.IsSuccess);
        var saved = await db.Users.AsNoTracking().FirstAsync(u => u.Id == "user-A");
        Assert.Equal("Marcin_92", saved.DisplayName);
        Assert.Equal("MARCIN_92", saved.NormalizedDisplayName);
    }

    [Fact]
    public async Task SetDisplayNameAsync_EmptyValue_ClearsNick()
    {
        var (svc, db) = CreateService();
        await using var _ = db;
        await SeedUsersAsync(db, ("user-A", "a@test.com", "OldNick"));

        var result = await svc.SetDisplayNameAsync("user-A", "   ");

        Assert.True(result.IsSuccess);
        var saved = await db.Users.AsNoTracking().FirstAsync(u => u.Id == "user-A");
        Assert.Null(saved.DisplayName);
        Assert.Null(saved.NormalizedDisplayName);
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")] // 33 chars
    public async Task SetDisplayNameAsync_LengthOutOfRange_ReturnsValidation(string nick)
    {
        var (svc, db) = CreateService();
        await using var _ = db;
        await SeedUsersAsync(db, ("user-A", "a@test.com", null));

        var result = await svc.SetDisplayNameAsync("user-A", nick);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
    }

    [Theory]
    [InlineData("ma rcin")]
    [InlineData("nick!")]
    [InlineData("nick@home")]
    public async Task SetDisplayNameAsync_DisallowedChars_ReturnsValidation(string nick)
    {
        var (svc, db) = CreateService();
        await using var _ = db;
        await SeedUsersAsync(db, ("user-A", "a@test.com", null));

        var result = await svc.SetDisplayNameAsync("user-A", nick);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
    }

    [Theory]
    [InlineData("Marcin")]
    [InlineData("piłka_nożna")]
    [InlineData("user-1.0")]
    public async Task SetDisplayNameAsync_AllowedFormats_Succeed(string nick)
    {
        var (svc, db) = CreateService();
        await using var _ = db;
        await SeedUsersAsync(db, ("user-A", "a@test.com", null));

        var result = await svc.SetDisplayNameAsync("user-A", nick);

        Assert.True(result.IsSuccess);
    }

    [Theory]
    [InlineData("Admin")]
    [InlineData("admin")]
    [InlineData("SuperAdmin")]
    [InlineData("admin_92")]
    [InlineData("Moderator")]
    [InlineData("moderator")]
    [InlineData("ChiefModerator")]
    public async Task SetDisplayNameAsync_ContainsReservedWord_ReturnsValidation(string nick)
    {
        var (svc, db) = CreateService();
        await using var _ = db;
        await SeedUsersAsync(db, ("user-A", "a@test.com", null));

        var result = await svc.SetDisplayNameAsync("user-A", nick);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
    }

    [Theory]
    [InlineData("Admin")]
    [InlineData("SuperAdmin")]
    [InlineData("ChiefModerator")]
    public async Task SetDisplayNameAsync_ReservedWord_AllowedForAdminRole(string nick)
    {
        var (svc, db) = CreateService();
        await using var _ = db;
        await SeedUsersAsync(db, ("user-A", "a@test.com", null));
        await AssignAdminRoleAsync(db, "user-A");

        var result = await svc.SetDisplayNameAsync("user-A", nick);

        Assert.True(result.IsSuccess);
        var saved = await db.Users.AsNoTracking().FirstAsync(u => u.Id == "user-A");
        Assert.Equal(nick, saved.DisplayName);
    }

    [Fact]
    public async Task SetDisplayNameAsync_EqualsEmail_ReturnsValidation()
    {
        var (svc, db) = CreateService();
        await using var _ = db;
        await SeedUsersAsync(db, ("user-A", "marcin@test.com", null));

        var result = await svc.SetDisplayNameAsync("user-A", "marcin@test.com");

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
    }

    [Fact]
    public async Task SetDisplayNameAsync_AlreadyTakenCaseInsensitive_ReturnsValidation()
    {
        var (svc, db) = CreateService();
        await using var _ = db;
        await SeedUsersAsync(db,
            ("user-A", "a@test.com", "Marcin"),
            ("user-B", "b@test.com", null));

        var result = await svc.SetDisplayNameAsync("user-B", "MARCIN");

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
    }

    [Fact]
    public async Task SetDisplayNameAsync_SameOwnerKeepsCurrentNick_Succeed()
    {
        var (svc, db) = CreateService();
        await using var _ = db;
        await SeedUsersAsync(db, ("user-A", "a@test.com", "Marcin"));

        var result = await svc.SetDisplayNameAsync("user-A", "Marcin");

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task SetDisplayNameAsync_UnknownUser_ReturnsNotFound()
    {
        var (svc, db) = CreateService();
        await using var _ = db;

        var result = await svc.SetDisplayNameAsync("missing", "Marcin");

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.ErrorType);
    }

    [Fact]
    public async Task SetDisplayNameAsync_EmptyUserId_ReturnsUnauthorized()
    {
        var (svc, db) = CreateService();
        await using var _ = db;

        var result = await svc.SetDisplayNameAsync("", "Marcin");

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Unauthorized, result.ErrorType);
    }
}
