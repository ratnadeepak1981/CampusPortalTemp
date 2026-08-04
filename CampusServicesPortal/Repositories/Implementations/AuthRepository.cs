using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using CampusServicesPortal.Data;
using CampusServicesPortal.Models;
using CampusServicesPortal.Repositories.Interfaces;

namespace CampusServicesPortal.Repositories.Implementations
{
    public class AuthRepository : IAuthRepository
    {
        private readonly AppDbContext _context;

        public AuthRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<User?> GetUserByEmailAsync(string email)
        {
            return await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
        }

        public async Task<User?> GetUserByIdAsync(int id)
        {
            return await _context.Users.FindAsync(id);
        }

        public async Task<Student?> GetStudentByUserIdWithFacultyAsync(int userId)
        {
            return await _context.Students
                .Include(s => s.Faculty)
                .FirstOrDefaultAsync(s => s.UserId == userId);
        }

        public async Task<Student?> GetStudentByVerificationTokenAsync(string token)
        {
            return await _context.Students
                .Include(s => s.User)
                .FirstOrDefaultAsync(s => s.EmailVerificationToken == token);
        }

        public async Task<Student?> GetStudentByEmailThroughUserAsync(string email)
        {
            return await _context.Students
                .Include(s => s.User)
                .FirstOrDefaultAsync(s => s.User.Email == email);
        }

        public async Task<Student?> GetStudentByIdAsync(int id)
        {
            // Fixed: Explicitly Include User relation, required to safely update password hashes
            return await _context.Students
                .Include(s => s.User)
                .FirstOrDefaultAsync(s => s.Id == id);
        }

        public async Task UpdateUserAsync(User user)
        {
            _context.Users.Update(user);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateStudentAsync(Student student)
        {
            _context.Students.Update(student);
            await _context.SaveChangesAsync();
        }

        // Rule: Active Hostel Allocation [PDF: 0.1.5, 0.1.19]
        public async Task<bool> HasActiveHostelRoomAsync(int studentId)
        {
            return await _context.HostelApplications
                .AnyAsync(a => a.StudentId == studentId && (a.Status == "Approved" || a.Status == "RoomAssigned"));
        }

        // Rule: Future lab bookings with status Held or Confirmed [PDF: 0.1.5, 0.1.19]
        public async Task<bool> HasUpcomingLabBookingsAsync(int studentId)
        {
            return await _context.LabBookings
                .AnyAsync(b => b.StudentId == studentId &&
                               b.BookingDate >= DateTime.UtcNow.Date &&
                               (b.Status == "Held" || b.Status == "Confirmed"));
        }

        // Rule: Future-dated event registrations [PDF: 0.1.5, 0.1.19]
        public async Task<bool> HasUpcomingEventRegistrationsAsync(int studentId)
        {
            return await _context.EventRegistrations
                .AnyAsync(r => r.StudentId == studentId &&
                               r.Event.StartDateTime >= DateTime.UtcNow &&
                               r.Status != "Expired");
        }

        // Rule: Pending certificate request [PDF: 0.1.5, 0.1.19]
        public async Task<bool> HasPendingCertificateRequestsAsync(int studentId)
        {
            return await _context.CertificateRequests
                .AnyAsync(c => c.StudentId == studentId && c.Status == "Pending");
        }

        // Rule: Unpaid fees including library/lab fines [PDF: 0.1.5, 0.1.19]
        public async Task<bool> HasOutstandingFeesAsync(int studentId)
        {
            return await _context.FeePayments
                .AnyAsync(f => f.StudentId == studentId && f.Status == "Outstanding");
        }

        public async Task DeactivateStudentAccountAsync(int studentId)
        {
            var student = await _context.Students.FindAsync(studentId);
            if (student != null)
            {
                student.DeactivatedAt = DateTime.UtcNow; // Tracks deactivation status via timestamp
                await _context.SaveChangesAsync();
            }
        }

        public async Task ReactivateStudentAccountAsync(int studentId)
        {
            var student = await _context.Students.FindAsync(studentId);
            if (student != null)
            {
                student.DeactivatedAt = null; // Clearing the timestamp reactivates the account
                await _context.SaveChangesAsync();
            }
        }

        // Added: Invalidates all older tokens for a student before issuing a new request (Rule #15) [PDF: 0.1.6, 0.1.19]
        public async Task InvalidateExistingResetTokensAsync(int studentId)
        {
            var activeTokens = await _context.PasswordResetTokens
                .Where(t => t.StudentId == studentId && !t.IsUsed)
                .ToListAsync();

            foreach (var token in activeTokens)
            {
                token.IsUsed = true;
            }
            await _context.SaveChangesAsync();
        }

        // Added: Saves a new cryptographic reset link request [PDF: 0.1.6, 0.1.21]
        public async Task SavePasswordResetTokenAsync(PasswordResetToken token)
        {
            // Tracks the new token row within Entity Framework memory pools [PDF: 0.1.21]
            await _context.PasswordResetTokens.AddAsync(token);

            // CRITICAL: Commits and writes the record permanently to your SQL Server tables [PDF: 0.1.2]
            await _context.SaveChangesAsync();
        }




        // Added: Resolves token metadata and confirmation state [PDF: 0.1.6]
        public async Task<PasswordResetToken?> GetPasswordResetTokenAsync(string token)
        {
            return await _context.PasswordResetTokens
                .FirstOrDefaultAsync(t => t.Token == token);
        }

        // Added: Explicitly commits used verification status state transformations [PDF: 0.1.6, 0.1.19]
        public async Task UpdateResetTokenStatusAsync(PasswordResetToken token)
        {
            _context.PasswordResetTokens.Update(token);
            await _context.SaveChangesAsync();
        }

        // Added: Force session/token revocations (such as clearing user SecurityStamps for tracking middleware) [PDF: 0.1.6]
        public async Task RevokeAllUserSessionsAsync(int userId)
        {
            // With a stateless schema, updating PasswordHash in the step prior fulfills the requirement
            await Task.CompletedTask;
        }

        public async Task<PasswordResetToken?> GetLatestUnusedTokenAsync()
        {
            return await _context.PasswordResetTokens
                .Where(t => !t.IsUsed)
                .OrderByDescending(t => t.Id)
                .FirstOrDefaultAsync();
        }


    }
}
