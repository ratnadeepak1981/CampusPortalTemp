using CampusServicesPortal.Data;
using CampusServicesPortal.Models;
using CampusServicesPortal.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;

namespace CampusServicesPortal.Repositories.Implementations
{
    public class StudentRepository : IStudentRepository
    {
        private readonly AppDbContext _context;

        public StudentRepository(AppDbContext context)
        {
            _context = context;
        }

        // Rule: Queries the Registrar master list for authoritative data entry validation
        public async Task<StudentMasterList?> GetMasterRecordAsync(string indexNumber)
        {
            return await _context.StudentMasterLists
                .FirstOrDefaultAsync(m => m.IndexNumber == indexNumber);
        }

        // Rule: Confirms if an index number has already claimed an active student profile account
        public async Task<bool> IsIndexRegisteredAsync(string indexNumber)
        {
            return await _context.Students
                .AnyAsync(s => s.IndexNumber == indexNumber);
        }

        // Rule: Enforces structural unique email constraints across the 1-to-1 split relationship configuration
        public async Task<bool> IsEmailRegisteredAsync(string email)
        {
            return await _context.Users
                .AnyAsync(u => u.Email.ToLower() == email.ToLower());
        }

        // Rule: Stages the newly instantiated student profile state tracking instance structure
        public async Task AddStudentAsync(Student student)
        {
            await _context.Students.AddAsync(student);
        }

        // Rule: Pushes staged entity modifications down to the active SQL Server data engine safely
        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
