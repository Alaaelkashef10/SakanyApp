namespace Sakany.Services
{
    public interface IEmailService
    {
        Task SendEmailWithAttachmentAsync(
            string toEmail,
            string toName,
            string subject,
            string htmlBody,
            byte[] attachmentBytes,
            string attachmentFileName);
    }
}
