using Hangfire;
using Portal.Application.Common.Interfaces;

namespace Portal.Infrastructure.Jobs;

public class HangfireEmailJobScheduler(IBackgroundJobClient client) : IEmailJobScheduler
{
    public void EnqueueInvitation(Guid userId, Guid invitationId)
    {
        client.Enqueue<EmailJobs>(j => j.SendInvitationAsync(userId, invitationId));
    }

    public void EnqueuePasswordReset(Guid userId)
    {
        client.Enqueue<EmailJobs>(j => j.SendPasswordResetAsync(userId));
    }

    public void EnqueueNotification(Guid notificationId)
    {
        client.Enqueue<EmailJobs>(j => j.SendNotificationAsync(notificationId));
    }

    public void EnqueueEmailChange(Guid changeId)
    {
        client.Enqueue<EmailJobs>(j => j.SendEmailChangeAsync(changeId));
    }

    public void EnqueueEmailChangeNotice(Guid changeId)
    {
        client.Enqueue<EmailJobs>(j => j.SendEmailChangeNoticeAsync(changeId));
    }

    public void EnqueueAccountLocked(Guid userId)
    {
        client.Enqueue<EmailJobs>(j => j.SendAccountLockedAsync(userId));
    }

    public void EnqueueTwoFactorReset(Guid userId, Guid? actorId)
    {
        client.Enqueue<EmailJobs>(j => j.SendTwoFactorResetAsync(userId, actorId));
    }
}
