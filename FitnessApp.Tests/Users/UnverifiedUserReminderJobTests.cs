using FitnessApp.Application.Features.Emails.Interfaces;
using FitnessApp.Domain.Entities;
using FitnessApp.Domain.Enums;
using FitnessApp.Infrastructure.Jobs;
using FitnessApp.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FitnessApp.Tests.Users;

public class UnverifiedUserReminderJobTests
{
    [Fact]
    public async Task ExecuteAsync_WhenUserHasBeenUnverifiedForThreeDays_ShouldSendReminderOnce()
    {
        var services = CreateServiceProvider();
        var dbContext = services.GetRequiredService<AppDbContext>();
        var emailService = services.GetRequiredService<FakeEmailService>();
        var job = services.GetRequiredService<UnverifiedUserReminderJob>();
        var user = CreateUser(UserStatus.Unverified, DateTime.UtcNow.AddDays(-3).AddMinutes(-1));
        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();

        await job.ExecuteAsync();
        await job.ExecuteAsync();

        emailService.ReminderEmails.Should().ContainSingle(user.Email);
        (await dbContext.Users.SingleAsync(x => x.Id == user.Id)).UnverifiedReminderSentAt.Should().NotBeNull();
    }

    [Theory]
    [InlineData(UserStatus.Verified)]
    [InlineData(UserStatus.Blocked)]
    public async Task ExecuteAsync_WhenUserIsNotUnverified_ShouldNotSendReminder(UserStatus userStatus)
    {
        var services = CreateServiceProvider();
        var dbContext = services.GetRequiredService<AppDbContext>();
        var emailService = services.GetRequiredService<FakeEmailService>();
        var job = services.GetRequiredService<UnverifiedUserReminderJob>();
        var user = CreateUser(userStatus, DateTime.UtcNow.AddDays(-4));
        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();

        await job.ExecuteAsync();

        emailService.ReminderEmails.Should().BeEmpty();
    }

    [Fact]
    public async Task ExecuteAsync_WhenRegistrationIsLessThanThreeDaysOld_ShouldNotSendReminder()
    {
        var services = CreateServiceProvider();
        var dbContext = services.GetRequiredService<AppDbContext>();
        var emailService = services.GetRequiredService<FakeEmailService>();
        var job = services.GetRequiredService<UnverifiedUserReminderJob>();
        var user = CreateUser(UserStatus.Unverified, DateTime.UtcNow.AddDays(-2));
        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();

        await job.ExecuteAsync();

        emailService.ReminderEmails.Should().BeEmpty();
    }

    private static ServiceProvider CreateServiceProvider()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services.AddScoped<FakeEmailService>();
        services.AddScoped<IEmailService>(provider => provider.GetRequiredService<FakeEmailService>());
        services.AddScoped<UnverifiedUserReminderJob>();

        return services.BuildServiceProvider();
    }

    private static ApplicationUser CreateUser(UserStatus userStatus, DateTime createdAt)
    {
        var email = $"user-{Guid.NewGuid():N}@example.com";

        return new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            FirstName = "Test",
            LastName = "User",
            UserStatus = userStatus,
            CreatedAt = createdAt
        };
    }

    private sealed class FakeEmailService : IEmailService
    {
        public List<string> ReminderEmails { get; } = new();

        public Task SendAsync(string toEmail, string subject, string htmlBody, string plainTextBody, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task SendRegistrationPendingApprovalEmailAsync(string toEmail, string firstName, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task SendUnverifiedUserReminderEmailAsync(string toEmail, string firstName, CancellationToken cancellationToken = default)
        {
            ReminderEmails.Add(toEmail);
            return Task.CompletedTask;
        }

        public Task SendUserVerifiedEmailAsync(string toEmail, string firstName, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task SendPasswordResetEmailAsync(string toEmail, string firstName, string resetUrl, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task SendMembershipExpiringEmailAsync(string toEmail, string firstName, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
