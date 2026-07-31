using System.Collections.Generic;
using System.Threading.Tasks;
using CampusServicesPortal.Models;

namespace CampusServicesPortal.Repositories.Interfaces
{
    public interface ICertificateRepository
    {
        Task<CertificateRequest?> GetRequestByIdAsync(int id);
        Task<IEnumerable<CertificateRequest>> GetRequestsByStudentIdAsync(int studentId);
        Task<IEnumerable<CertificateRequest>> GetAllPendingRequestsAsync();
        Task AddRequestAsync(CertificateRequest request);
        Task SaveChangesAsync();
    }
}
