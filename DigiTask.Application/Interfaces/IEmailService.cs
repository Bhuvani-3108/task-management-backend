namespace DigiTask.Application.Interfaces
{
    public interface IEmailService
    {
        Task SendEmailAsync(
            string toEmail,
            string subject,
            string body);

        Task SendTaskAssignedEmailAsync(
            string toEmail,
            string assignerName,
            string taskName,
            string priority,
            DateTime dueDate,
            string taskUrl,
            string assignMessage);

        Task SendStatusUpdatedEmailAsync(
            string toEmail,
            string updatedBy,
            string title,
            string oldStatus,
            string newStatus,
            string taskUrl,
            string updateMessage);

        Task SendPasswordResetLinkEmailAsync(
            string toEmail,
            string userName,
            string resetLink,
            int expiryMinutes);
    }

}