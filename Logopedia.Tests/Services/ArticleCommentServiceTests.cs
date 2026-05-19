using Logopedia.Core.Common;
using Logopedia.Core.Data;
using Logopedia.Core.Data.Entities;
using Logopedia.Infrastructure.Services;
using Logopedia.Tests.Helpers;
using Microsoft.EntityFrameworkCore;

namespace Logopedia.Tests.Services;

public sealed class ArticleCommentServiceTests
{
    private static (ArticleCommentService Service, ApplicationDbContext Db) CreateService(string testName)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(testName)
            .Options;
        var db = new ApplicationDbContext(options);
        var factory = new TestDbContextFactory(options);
        return (new ArticleCommentService(factory, new FakeRateLimiterGate()), db);
    }

    private static async Task SeedArticleAndUsers(ApplicationDbContext db)
    {
        db.Articles.Add(new Article { Id = 1, Title = "Test", Slug = "test", IsPublished = true, Content = "" });
        db.Users.AddRange(
            new ApplicationUser { Id = "user-A", UserName = "user-a", Email = "user-a@test.com" },
            new ApplicationUser { Id = "user-B", UserName = "user-b", Email = "user-b@test.com" }
        );
        await db.SaveChangesAsync();
    }

    // --- CreateAsync ---

    [Fact]
    public async Task CreateAsync_ValidInput_ReturnsSuccess()
    {
        var (svc, db) = CreateService(Guid.NewGuid().ToString());
        await using var _ = db;
        await SeedArticleAndUsers(db);

        var result = await svc.CreateAsync(new CreateArticleCommentInput { ArticleId = 1, Content = "  Hello  " }, "user-A");

        Assert.True(result.IsSuccess);
        Assert.False(result.Value!.IsEdited);
        Assert.Equal(0, result.Value.LikeCount);
        Assert.Equal("Hello", result.Value.Content);
    }

    [Fact]
    public async Task CreateAsync_ContentEmpty_ReturnsValidationFailure()
    {
        var (svc, db) = CreateService(Guid.NewGuid().ToString());
        await using var _ = db;
        await SeedArticleAndUsers(db);

        var result = await svc.CreateAsync(new CreateArticleCommentInput { ArticleId = 1, Content = "   " }, "user-A");

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
        Assert.Contains(result.ValidationErrors!, e => e.Field == "Content");
    }

    [Fact]
    public async Task CreateAsync_ContentTooLong_ReturnsValidationFailure()
    {
        var (svc, db) = CreateService(Guid.NewGuid().ToString());
        await using var _ = db;
        await SeedArticleAndUsers(db);

        var result = await svc.CreateAsync(new CreateArticleCommentInput { ArticleId = 1, Content = new string('x', 1001) }, "user-A");

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
    }

    [Fact]
    public async Task CreateAsync_ParentCommentIsReply_ReturnsValidationFailure()
    {
        var (svc, db) = CreateService(Guid.NewGuid().ToString());
        await using var _ = db;
        await SeedArticleAndUsers(db);

        var root = await svc.CreateAsync(new CreateArticleCommentInput { ArticleId = 1, Content = "Root" }, "user-A");
        Assert.True(root.IsSuccess);
        var reply = await svc.CreateAsync(new CreateArticleCommentInput { ArticleId = 1, ParentCommentId = root.Value!.Id, Content = "Reply" }, "user-B");
        Assert.True(reply.IsSuccess);

        var nested = await svc.CreateAsync(new CreateArticleCommentInput { ArticleId = 1, ParentCommentId = reply.Value!.Id, Content = "Nested" }, "user-A");

        Assert.False(nested.IsSuccess);
        Assert.Equal(ErrorType.Validation, nested.ErrorType);
    }

    // --- UpdateAsync ---

    [Fact]
    public async Task UpdateAsync_AsAuthor_UpdatesContentAndMarksEdited()
    {
        var (svc, db) = CreateService(Guid.NewGuid().ToString());
        await using var _ = db;
        await SeedArticleAndUsers(db);

        var created = await svc.CreateAsync(new CreateArticleCommentInput { ArticleId = 1, Content = "Original" }, "user-A");
        Assert.True(created.IsSuccess);

        var result = await svc.UpdateAsync(new UpdateArticleCommentInput { Id = created.Value!.Id, Content = "Updated" }, "user-A");

        Assert.True(result.IsSuccess);
        Assert.Equal("Updated", result.Value!.Content);
        Assert.True(result.Value.IsEdited);
        Assert.NotNull(result.Value.EditedAt);
    }

    [Fact]
    public async Task UpdateAsync_AsDifferentUser_ReturnsForbidden()
    {
        var (svc, db) = CreateService(Guid.NewGuid().ToString());
        await using var _ = db;
        await SeedArticleAndUsers(db);

        var created = await svc.CreateAsync(new CreateArticleCommentInput { ArticleId = 1, Content = "Original" }, "user-A");
        Assert.True(created.IsSuccess);

        var result = await svc.UpdateAsync(new UpdateArticleCommentInput { Id = created.Value!.Id, Content = "Hacked" }, "user-B");

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Forbidden, result.ErrorType);
    }

    [Fact]
    public async Task UpdateAsync_DeletedComment_ReturnsConflict()
    {
        var (svc, db) = CreateService(Guid.NewGuid().ToString());
        await using var _ = db;
        await SeedArticleAndUsers(db);

        var comment = new ArticleComment { ArticleId = 1, UserId = "user-A", Content = "", CreatedAt = DateTime.UtcNow, IsDeleted = true };
        db.ArticleComments.Add(comment);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var result = await svc.UpdateAsync(new UpdateArticleCommentInput { Id = comment.Id, Content = "Try to edit" }, "user-A");

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Conflict, result.ErrorType);
    }

    // --- DeleteAsync ---

    [Fact]
    public async Task DeleteAsync_AsAuthor_HardDeletesWhenNoReplies()
    {
        var (svc, db) = CreateService(Guid.NewGuid().ToString());
        await using var _ = db;
        await SeedArticleAndUsers(db);

        var created = await svc.CreateAsync(new CreateArticleCommentInput { ArticleId = 1, Content = "Comment" }, "user-A");
        Assert.True(created.IsSuccess);

        var result = await svc.DeleteAsync(created.Value!.Id, "user-A", isAdmin: false);

        Assert.True(result.IsSuccess);
        Assert.Equal(0, await db.ArticleComments.CountAsync());
    }

    [Fact]
    public async Task DeleteAsync_AsAuthor_SoftDeletesWhenHasReplies()
    {
        var (svc, db) = CreateService(Guid.NewGuid().ToString());
        await using var _ = db;
        await SeedArticleAndUsers(db);

        var root = await svc.CreateAsync(new CreateArticleCommentInput { ArticleId = 1, Content = "Root" }, "user-A");
        Assert.True(root.IsSuccess);
        var reply = await svc.CreateAsync(new CreateArticleCommentInput { ArticleId = 1, ParentCommentId = root.Value!.Id, Content = "Reply" }, "user-B");
        Assert.True(reply.IsSuccess);

        var result = await svc.DeleteAsync(root.Value!.Id, "user-A", isAdmin: false);

        Assert.True(result.IsSuccess);
        db.ChangeTracker.Clear();
        var rootInDb = await db.ArticleComments.FindAsync(root.Value!.Id);
        Assert.True(rootInDb!.IsDeleted);
        Assert.Equal(string.Empty, rootInDb.Content);
        var replyInDb = await db.ArticleComments.FindAsync(reply.Value!.Id);
        Assert.NotNull(replyInDb);
        Assert.False(replyInDb!.IsDeleted);
    }

    [Fact]
    public async Task DeleteAsync_AsDifferentNonAdmin_ReturnsForbidden()
    {
        var (svc, db) = CreateService(Guid.NewGuid().ToString());
        await using var _ = db;
        await SeedArticleAndUsers(db);

        var created = await svc.CreateAsync(new CreateArticleCommentInput { ArticleId = 1, Content = "Comment" }, "user-A");
        Assert.True(created.IsSuccess);

        var result = await svc.DeleteAsync(created.Value!.Id, "user-B", isAdmin: false);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Forbidden, result.ErrorType);
    }

    [Fact]
    public async Task DeleteAsync_AsAdmin_DeletesAnyComment()
    {
        var (svc, db) = CreateService(Guid.NewGuid().ToString());
        await using var _ = db;
        await SeedArticleAndUsers(db);

        var created = await svc.CreateAsync(new CreateArticleCommentInput { ArticleId = 1, Content = "Comment" }, "user-A");
        Assert.True(created.IsSuccess);

        var result = await svc.DeleteAsync(created.Value!.Id, "user-B", isAdmin: true);

        Assert.True(result.IsSuccess);
        Assert.Equal(0, await db.ArticleComments.CountAsync());
    }

    // --- ToggleLikeAsync ---

    [Fact]
    public async Task ToggleLikeAsync_FirstCall_AddsLikeAndReturnsCount1()
    {
        var (svc, db) = CreateService(Guid.NewGuid().ToString());
        await using var _ = db;
        await SeedArticleAndUsers(db);

        var created = await svc.CreateAsync(new CreateArticleCommentInput { ArticleId = 1, Content = "Comment" }, "user-A");
        Assert.True(created.IsSuccess);

        var result = await svc.ToggleLikeAsync(created.Value!.Id, "user-B");

        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.Value);
        Assert.Equal(1, await db.ArticleCommentLikes.CountAsync());
    }

    [Fact]
    public async Task ToggleLikeAsync_SecondCallSameUser_RemovesLikeAndReturnsCount0()
    {
        var (svc, db) = CreateService(Guid.NewGuid().ToString());
        await using var _ = db;
        await SeedArticleAndUsers(db);

        var created = await svc.CreateAsync(new CreateArticleCommentInput { ArticleId = 1, Content = "Comment" }, "user-A");
        Assert.True(created.IsSuccess);

        await svc.ToggleLikeAsync(created.Value!.Id, "user-B");
        var result = await svc.ToggleLikeAsync(created.Value!.Id, "user-B");

        Assert.True(result.IsSuccess);
        Assert.Equal(0, result.Value);
        Assert.Equal(0, await db.ArticleCommentLikes.CountAsync());
    }

    [Fact]
    public async Task ToggleLikeAsync_TwoDifferentUsers_AccumulatesLikes()
    {
        var (svc, db) = CreateService(Guid.NewGuid().ToString());
        await using var _ = db;
        await SeedArticleAndUsers(db);

        var created = await svc.CreateAsync(new CreateArticleCommentInput { ArticleId = 1, Content = "Comment" }, "user-A");
        Assert.True(created.IsSuccess);

        await svc.ToggleLikeAsync(created.Value!.Id, "user-A");
        var result = await svc.ToggleLikeAsync(created.Value!.Id, "user-B");

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value);
    }

    // --- GetPagedAsync ---

    [Fact]
    public async Task GetPagedAsync_FirstPage_ReturnsNewestFirst()
    {
        var (svc, db) = CreateService(Guid.NewGuid().ToString());
        await using var _ = db;
        await SeedArticleAndUsers(db);

        var baseTime = DateTime.UtcNow.AddHours(-25);
        for (var i = 0; i < 25; i++)
        {
            db.ArticleComments.Add(new ArticleComment
            {
                ArticleId = 1,
                UserId = "user-A",
                Content = $"Comment {i}",
                CreatedAt = baseTime.AddMinutes(i)
            });
        }
        await db.SaveChangesAsync();

        var result = await svc.GetPagedAsync(1, null, 20, "user-A");

        Assert.True(result.IsSuccess);
        Assert.Equal(20, result.Value!.Items.Count);
        Assert.True(result.Value.HasMore);
        Assert.NotNull(result.Value.NextCursor);
        for (var i = 0; i < result.Value.Items.Count - 1; i++)
            Assert.True(result.Value.Items[i].CreatedAt > result.Value.Items[i + 1].CreatedAt);
        Assert.Equal(result.Value.Items[19].CreatedAt, result.Value.NextCursor);
    }

    [Fact]
    public async Task GetPagedAsync_SecondPage_UsesCursor()
    {
        var (svc, db) = CreateService(Guid.NewGuid().ToString());
        await using var _ = db;
        await SeedArticleAndUsers(db);

        var baseTime = DateTime.UtcNow.AddHours(-25);
        for (var i = 0; i < 25; i++)
        {
            db.ArticleComments.Add(new ArticleComment
            {
                ArticleId = 1,
                UserId = "user-A",
                Content = $"Comment {i}",
                CreatedAt = baseTime.AddMinutes(i)
            });
        }
        await db.SaveChangesAsync();

        var page1 = await svc.GetPagedAsync(1, null, 20, "user-A");
        Assert.True(page1.IsSuccess);

        var page2 = await svc.GetPagedAsync(1, page1.Value!.NextCursor, 20, "user-A");

        Assert.True(page2.IsSuccess);
        Assert.Equal(5, page2.Value!.Items.Count);
        Assert.False(page2.Value.HasMore);
    }

    [Fact]
    public async Task GetPagedAsync_IncludesRepliesGroupedUnderRoots()
    {
        var (svc, db) = CreateService(Guid.NewGuid().ToString());
        await using var _ = db;
        await SeedArticleAndUsers(db);

        var root = await svc.CreateAsync(new CreateArticleCommentInput { ArticleId = 1, Content = "Root" }, "user-A");
        Assert.True(root.IsSuccess);
        var r1 = await svc.CreateAsync(new CreateArticleCommentInput { ArticleId = 1, ParentCommentId = root.Value!.Id, Content = "Reply 1" }, "user-B");
        Assert.True(r1.IsSuccess);
        var r2 = await svc.CreateAsync(new CreateArticleCommentInput { ArticleId = 1, ParentCommentId = root.Value!.Id, Content = "Reply 2" }, "user-A");
        Assert.True(r2.IsSuccess);

        var result = await svc.GetPagedAsync(1, null, 20, "user-A");

        Assert.True(result.IsSuccess);
        Assert.Single(result.Value!.Items);
        Assert.Equal(2, result.Value.Items[0].Replies.Count);
        for (var i = 0; i < result.Value.Items[0].Replies.Count - 1; i++)
            Assert.True(result.Value.Items[0].Replies[i].CreatedAt <= result.Value.Items[0].Replies[i + 1].CreatedAt);
    }

    [Fact]
    public async Task GetPagedAsync_SetsIsLikedByCurrentUser()
    {
        var (svc, db) = CreateService(Guid.NewGuid().ToString());
        await using var _ = db;
        await SeedArticleAndUsers(db);

        var created = await svc.CreateAsync(new CreateArticleCommentInput { ArticleId = 1, Content = "Comment" }, "user-A");
        Assert.True(created.IsSuccess);
        await svc.ToggleLikeAsync(created.Value!.Id, "user-A");

        var resultA = await svc.GetPagedAsync(1, null, 20, "user-A");
        var resultB = await svc.GetPagedAsync(1, null, 20, "user-B");

        Assert.True(resultA.Value!.Items[0].IsLikedByCurrentUser);
        Assert.False(resultB.Value!.Items[0].IsLikedByCurrentUser);
    }
}
