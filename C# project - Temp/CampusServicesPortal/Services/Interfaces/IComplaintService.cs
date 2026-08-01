using System.Collections.Generic;
using System.Threading.Tasks;
using CampusServicesPortal.DTOs.Requests.Complaints;
using CampusServicesPortal.DTOs.Responses.Complaints;
using CampusServicesPortal.Wrappers;

namespace CampusServicesPortal.Services.Interfaces
{
    public interface IComplaintService
    {
        // Files maintenance issues to tracking queues
        Task<ServiceResult<ComplaintResponseDto>> SubmitComplaintAsync(int studentId, SubmitComplaintDto request);

        // Admin resolution tracker log entry adjustments
        Task<ServiceResult<ComplaintResponseDto>> UpdateComplaintStatusAsync(int complaintId, ResolveComplaintDto request);

        // Standard student logs lookups
        Task<ServiceResult<IEnumerable<ComplaintResponseDto>>> GetStudentComplaintsAsync(int studentId);
        Task<ServiceResult<IEnumerable<ComplaintResponseDto>>> GetAllActiveComplaintsAsync();
    }
}
