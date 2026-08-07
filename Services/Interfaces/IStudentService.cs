using System.Threading.Tasks;
using CampusServicesPortal.DTOs.Requests.Auth;
using CampusServicesPortal.DTOs.Responses.Auth;
using CampusServicesPortal.Wrappers;

namespace CampusServicesPortal.Services.Interfaces
{
    public interface IStudentService
    {
        // Enforces preloaded master list gate matching and securely saves the profile
        Task<ServiceResult<StudentProfileResponseDto>> RegisterStudentAsync(RegisterStudentRequestDto request);
    }
}
