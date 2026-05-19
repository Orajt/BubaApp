using Logopedia.Core.Common;
using Logopedia.Core.Data;
using Logopedia.Core.Data.Entities;
using Logopedia.Infrastructure.Services.Email;
using Logopedia.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace Logopedia.Tests.Services.Email;

public sealed class EmailServiceTests
{
    private static (EmailService Service, ApplicationDbContext Db, DbContextOptions<ApplicationDbContext> Options, FakeEmailSender Sender, FakeBackgroundJobClient JobClient) CreateService()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new ApplicationDbContext(options);
        var factory = new TestDbContextFactory(options);
        var sender = new FakeEmailSender();
        var jobClient = new FakeBackgroundJobClient();
        var config = new ConfigurationBuilder().Build();
        var assetProvider = new FakeEmailAssetProvider();
        var svc = new EmailService(factory, sender, config, NullLogger<EmailService>.Instance, jobClient, assetProvider);
        return (svc, db, options, sender, jobClient);
    }

    private static async Task SeedBaseData(ApplicationDbContext db)
    {
        db.Users.Add(new ApplicationUser { Id = "user-1", UserName = "buyer", Email = "buyer@test.pl" });
        var category = new ProductCategory { Name = "Test" };
        db.ProductCategories.Add(category);
        await db.SaveChangesAsync();

        db.Products.Add(new Product { Id = 1, Name = "KonspektA", CategoryId = category.Id, IsActive = true });
        db.Orders.Add(new Order { Id = 1, UserId = "user-1", Status = OrderStatus.Completed, CreatedAt = DateTime.UtcNow });
        await db.SaveChangesAsync();

        db.OrderItems.Add(new OrderItem { Id = 1, OrderId = 1, ProductId = 1, UnitPrice = 10m });
        await db.SaveChangesAsync();

        db.FileAccessTokens.Add(new FileAccessToken { OrderItemId = 1, Token = Guid.NewGuid(), ExpiresAt = DateTime.UtcNow.AddDays(1) });
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task QueueOrderCompletion_CreatesQueuedAuditRecord()
    {
        var (svc, db, options, _, jobClient) = CreateService();
        await using var _ = db;
        await SeedBaseData(db);

        var result = await svc.QueueOrderCompletionAsync(1);

        Assert.True(result.IsSuccess);

        await using var verifyDb = new ApplicationDbContext(options);
        var sentEmail = await verifyDb.SentEmails.SingleAsync();
        Assert.Equal(SentEmailStatus.Queued, sentEmail.Status);
        Assert.Equal(EmailType.OrderCompletion, sentEmail.Type);
        Assert.Equal(1, sentEmail.RelatedOrderId);
        Assert.Equal(0, sentEmail.Attempts);

        Assert.Single(jobClient.EnqueuedJobs);
        var (job, _) = jobClient.EnqueuedJobs[0];
        Assert.Equal(typeof(IEmailService), job.Type);
        Assert.Equal(nameof(IEmailService.SendOrderCompletionAsync), job.Method.Name);
    }

    [Fact]
    public async Task SendOrderCompletion_OnSuccess_UpdatesAuditToSent()
    {
        var (svc, db, options, sender, _) = CreateService();
        await using var _ = db;
        await SeedBaseData(db);
        db.SentEmails.Add(new SentEmail
        {
            ToAddress = "buyer@test.pl",
            Subject = "test",
            Type = EmailType.OrderCompletion,
            Status = SentEmailStatus.Queued,
            RelatedOrderId = 1,
            Attempts = 0,
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var result = await svc.SendOrderCompletionAsync(1);

        Assert.True(result.IsSuccess);

        await using var verifyDb = new ApplicationDbContext(options);
        var sentEmail = await verifyDb.SentEmails.SingleAsync();
        Assert.Equal(SentEmailStatus.Sent, sentEmail.Status);
        Assert.NotNull(sentEmail.SentAt);
        Assert.Equal(1, sentEmail.Attempts);
        Assert.Null(sentEmail.ErrorMessage);

        Assert.Single(sender.Sent);
        Assert.Equal("buyer@test.pl", sender.Sent[0].To);
    }

    [Fact]
    public async Task SendOrderCompletion_OnSenderFailure_UpdatesAuditToFailed()
    {
        var (svc, db, options, sender, _) = CreateService();
        await using var _ = db;
        await SeedBaseData(db);
        sender.ShouldFail = true;
        db.SentEmails.Add(new SentEmail
        {
            ToAddress = "buyer@test.pl",
            Subject = "test",
            Type = EmailType.OrderCompletion,
            Status = SentEmailStatus.Queued,
            RelatedOrderId = 1,
            Attempts = 0,
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var result = await svc.SendOrderCompletionAsync(1);

        Assert.False(result.IsSuccess);

        await using var verifyDb = new ApplicationDbContext(options);
        var sentEmail = await verifyDb.SentEmails.SingleAsync();
        Assert.Equal(SentEmailStatus.Failed, sentEmail.Status);
        Assert.Equal("fake failure", sentEmail.ErrorMessage);
        Assert.Equal(1, sentEmail.Attempts);
        Assert.Null(sentEmail.SentAt);
    }

    [Fact]
    public async Task SendOrderCompletion_OnRetry_IncrementsAttempts()
    {
        var (svc, db, options, _, _2) = CreateService();
        await using var _ = db;
        await SeedBaseData(db);
        db.SentEmails.Add(new SentEmail
        {
            ToAddress = "buyer@test.pl",
            Subject = "test",
            Type = EmailType.OrderCompletion,
            Status = SentEmailStatus.Failed,
            RelatedOrderId = 1,
            Attempts = 2,
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var result = await svc.SendOrderCompletionAsync(1);

        Assert.True(result.IsSuccess);

        await using var verifyDb = new ApplicationDbContext(options);
        var sentEmail = await verifyDb.SentEmails.SingleAsync();
        Assert.Equal(3, sentEmail.Attempts);
        Assert.Equal(SentEmailStatus.Sent, sentEmail.Status);
    }

    [Fact]
    public async Task QueueEmailConfirmationAsync_AddsSentEmailWithQueuedStatus()
    {
        var (svc, db, options, _, _2) = CreateService();
        await using var _ = db;

        var result = await svc.QueueEmailConfirmationAsync("test@test.pl", "https://example.com/confirm");

        Assert.True(result.IsSuccess);

        await using var verifyDb = new ApplicationDbContext(options);
        var sentEmail = await verifyDb.SentEmails.SingleAsync();
        Assert.Equal(SentEmailStatus.Queued, sentEmail.Status);
        Assert.Equal(EmailType.EmailConfirmation, sentEmail.Type);
        Assert.Equal(0, sentEmail.Attempts);
        Assert.Null(sentEmail.RelatedOrderId);
    }

    [Fact]
    public async Task QueueEmailConfirmationAsync_EnqueuesHangfireJob()
    {
        var (svc, db, options, _, jobClient) = CreateService();
        await using var _ = db;

        await svc.QueueEmailConfirmationAsync("test@test.pl", "https://example.com/confirm");

        Assert.Single(jobClient.EnqueuedJobs);
        var (job, state) = jobClient.EnqueuedJobs[0];
        Assert.Equal(typeof(IEmailService), job.Type);
        Assert.Equal(nameof(IEmailService.SendEmailConfirmationAsync), job.Method.Name);

        await using var verifyDb = new ApplicationDbContext(options);
        var sentEmail = await verifyDb.SentEmails.SingleAsync();
        Assert.Equal(sentEmail.Id, (int)job.Args[0]);
    }

    [Fact]
    public async Task SendEmailConfirmationAsync_ReturnsNotFound_WhenSentEmailMissing()
    {
        var (svc, db, _, sender, _2) = CreateService();
        await using var _ = db;

        var result = await svc.SendEmailConfirmationAsync(999, "https://example.com/confirm");

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.NotFound, result.ErrorType);
        Assert.Empty(sender.Sent);
    }

    [Fact]
    public async Task SendEmailConfirmationAsync_MarksAsSent_OnSuccess()
    {
        var (svc, db, options, sender, _) = CreateService();
        await using var _ = db;
        db.SentEmails.Add(new SentEmail
        {
            ToAddress = "test@test.pl",
            Subject = "Potwierdź swój adres e-mail",
            Type = EmailType.EmailConfirmation,
            Status = SentEmailStatus.Queued,
            RelatedOrderId = null,
            Attempts = 0,
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        var sentEmailId = db.SentEmails.Local.Single().Id;

        var result = await svc.SendEmailConfirmationAsync(sentEmailId, "https://example.com/confirm");

        Assert.True(result.IsSuccess);

        await using var verifyDb = new ApplicationDbContext(options);
        var sentEmail = await verifyDb.SentEmails.SingleAsync();
        Assert.Equal(SentEmailStatus.Sent, sentEmail.Status);
        Assert.NotNull(sentEmail.SentAt);
        Assert.Null(sentEmail.ErrorMessage);
        Assert.Equal(1, sentEmail.Attempts);
        Assert.Single(sender.Sent);
        Assert.Equal("test@test.pl", sender.Sent[0].To);
    }

    [Fact]
    public async Task SendEmailConfirmationAsync_MarksAsFailed_AndIncrementsAttempts_OnSenderFailure()
    {
        var (svc, db, options, sender, _) = CreateService();
        await using var _ = db;
        sender.ShouldFail = true;
        db.SentEmails.Add(new SentEmail
        {
            ToAddress = "test@test.pl",
            Subject = "Potwierdź swój adres e-mail",
            Type = EmailType.EmailConfirmation,
            Status = SentEmailStatus.Queued,
            RelatedOrderId = null,
            Attempts = 0,
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        var sentEmailId = db.SentEmails.Local.Single().Id;

        var result = await svc.SendEmailConfirmationAsync(sentEmailId, "https://example.com/confirm");

        Assert.False(result.IsSuccess);

        await using var verifyDb = new ApplicationDbContext(options);
        var sentEmail = await verifyDb.SentEmails.SingleAsync();
        Assert.Equal(SentEmailStatus.Failed, sentEmail.Status);
        Assert.NotNull(sentEmail.ErrorMessage);
        Assert.True(sentEmail.ErrorMessage!.Length <= 2000);
        Assert.Equal(1, sentEmail.Attempts);
        Assert.Null(sentEmail.SentAt);
    }
}
