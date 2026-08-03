using System.Threading.Tasks;
using CampusServicesPortal.Models;

namespace CampusServicesPortal.Repositories.Interfaces
{
    public interface IAuthRepository
    {
        Task<User?> GetUserByEmailAsync(string email);
        Task<User?> GetUserByIdAsync(int id);
        Task<Student?> GetStudentByUserIdWithFacultyAsync(int userId);
        Task<Student?> GetStudentByVerificationTokenAsync(string token);
        Task<Student?> GetStudentByEmailThroughUserAsync(string email);
        Task<Student?> GetStudentByIdAsync(int id);
        Task UpdateUserAsync(User user);
        Task UpdateStudentAsync(Student student);

        // Strict BRD Validation Rules for Deactivation [PDF: 0.1.5, 0.1.19]
        Task<bool> HasActiveHostelRoomAsync(int studentId);
        Task<bool> HasUpcomingLabBookingsAsync(int studentId);
        Task<bool> HasUpcomingEventRegistrationsAsync(int studentId);
        Task<bool> HasPendingCertificateRequestsAsync(int studentId);
        Task<bool> HasOutstandingFeesAsync(int studentId);

        // State mutation workflow engines
        Task DeactivateStudentAccountAsync(int studentId);
        Task ReactivateStudentAccountAsync(int studentId);

        // Token Handling Operations mandated by Page 6 of the BRD [PDF: 0.1.6, 0.1.19]
        Task InvalidateExistingResetTokensAsync(int studentId);
        Task SavePasswordResetTokenAsync(PasswordResetToken token);
        Task<PasswordResetToken?> GetPasswordResetTokenAsync(string token);
        Task UpdateResetTokenStatusAsync(PasswordResetToken token);
        Task RevokeAllUserSessionsAsync(int userId);

        // 🛠️ Added: Missing contract declaration to bind your repository fallback implementation
        Task<PasswordResetToken?> GetLatestUnusedTokenAsync();
    }
}
