using System.Collections.Generic;
using System.Threading.Tasks;
using CampusServicesPortal.Models;

namespace CampusServicesPortal.Repositories.Interfaces
{
    public interface IComplaintRepository
    {
        Task<Complaint?> GetComplaintByIdAsync(int id);
        Task<IEnumerable<Complaint>> GetComplaintsByStudentIdAsync(int studentId);
        Task<IEnumerable<Complaint>> GetAllComplaintsAsync();
        Task AddComplaintAsync(Complaint complaint);
        Task SaveChangesAsync();
    }
}
