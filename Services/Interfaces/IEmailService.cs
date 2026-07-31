using System.Threading.Tasks;

namespace CampusServicesPortal.Services.Interfaces
{
    public interface IEmailService
    {
        // Rule: Fires asynchronous out-of-band message text containing confirmation or verification URLs
        Task SendEmailAsync(string recipientEmail, string messageSubject, string HTMLContent);
    }
}
