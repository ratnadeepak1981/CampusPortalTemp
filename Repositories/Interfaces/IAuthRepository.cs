using System;
using System.Threading.Tasks;
using CampusServicesPortal.Models;

namespace CampusServicesPortal.Repositories.Interfaces
{
    public interface IAuthRepository
    {
        // === Authentication Lookups ===
        Task<Student?> GetStudentByEmailAsync(string email);
        Task<Student?> GetStudentByIdAsync(int studentId);

        // === Email Verification & Token Lifecycles ===
        Task<Student?> GetStudentByVerificationTokenAsync(string token);
        Task AddPasswordResetTokenAsync(PasswordResetToken tokenRecord);
        Task<PasswordResetToken?> GetValidPasswordResetTokenAsync(string token, DateTime currentUtcDateTime);

        // === Module Isolation Validation (Rule 6 Deactivation Gate Checks) ===
        Task<bool> HasActiveHostelAllocationAsync(int studentId);
        Task<bool> HasOutstandingBalancesAsync(int studentId);
        Task<bool> HasUnresolvedComplaintsAsync(int studentId);

        // === State Commitment ===
        Task SaveChangesAsync();
    }
}
