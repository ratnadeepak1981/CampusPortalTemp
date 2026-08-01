using CampusServicesPortal.Models;
using System.Threading.Tasks;

namespace CampusServicesPortal.Repositories.Interfaces
{
    public interface IStudentRepository
    {
        Task<StudentMasterList?> GetMasterRecordAsync(string indexNumber);
        Task<bool> IsIndexRegisteredAsync(string indexNumber);
        Task<bool> IsEmailRegisteredAsync(string email);
        Task AddStudentAsync(Student student);
        Task SaveChangesAsync();
    }
}
