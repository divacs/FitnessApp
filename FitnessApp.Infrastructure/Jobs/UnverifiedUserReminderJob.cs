using FitnessApp.Application.Features.Emails.Interfaces;
using FitnessApp.Domain.Entities;
using FitnessApp.Domain.Enums;
using FitnessApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FitnessApp.Infrastructure.Jobs;

public class UnverifiedUserReminderJob
{
    private const int ReminderDaysAfterRegistration = 3;

    private readonly AppDbContext _dbContext;
    private readonly IEmailService _emailService;
    private readonly ILogger<UnverifiedUserReminderJob> _logger;

    public UnverifiedUserReminderJob(
        AppDbContext dbContext,
        IEmailService emailService,
        ILogger<UnverifiedUserReminderJob> logger)
    {
        _dbContext = dbContext;
        _emailService = emailService;
        _logger = logger;
    }

    public async Task ExecuteAsync()
    {
        try
        {
            var registrationCutoff = DateTime.UtcNow.AddDays(-ReminderDaysAfterRegistration);
            var users = await _dbContext.Users
                .Where(user =>
                    !user.IsDeleted
                    && user.UserStatus == UserStatus.Unverified
                    && user.UnverifiedReminderSentAt == null
                    && user.CreatedAt <= registrationCutoff)
                .OrderBy(user => user.CreatedAt)
                .ToListAsync();

            foreach (var user in users)
            {
                try
                {
                    await SendReminderAsync(user);
                }
                catch (Exception exception)
                {
                    _logger.LogError(
                        exception,
                        "Unverified user reminder failed for user {UserId}. Continuing with next user.",
                        user.Id);
                }
            }

            _logger.LogInformation(
                "Unverified user reminder job completed successfully. Processed users: {UserCount}.",
                users.Count);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Unverified user reminder job failed.");
            throw;
        }
    }

    private async Task SendReminderAsync(ApplicationUser user)
    {
        if (string.IsNullOrWhiteSpace(user.Email))
        {
            _logger.LogWarning(
                "Unverified user reminder skipped because user {UserId} has no email.",
                user.Id);
            return;
        }

        await _emailService.SendUnverifiedUserReminderEmailAsync(user.Email, user.FirstName);

        user.UnverifiedReminderSentAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync();

        _logger.LogInformation("Unverified user reminder sent to user {UserId}.", user.Id);
    }
}
