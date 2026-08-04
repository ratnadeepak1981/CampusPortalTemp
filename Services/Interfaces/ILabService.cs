using System.Threading.Tasks;
using CampusServicesPortal.DTOs.Requests.Labs;
using CampusServicesPortal.DTOs.Responses.Labs;
using CampusServicesPortal.Wrappers;

namespace CampusServicesPortal.Services.Interfaces
{
    public interface ILabService
    {
        // Generates the time-sensitive temporary 15-minute verification layout hold
        Task<ServiceResult<LabBookingResponseDto>> CreateBookingHoldAsync(int studentId, CreateLabBookingDto request);

        // Finalizes booking parameters
        Task<ServiceResult<LabBookingResponseDto>> ConfirmBookingAsync(int bookingId, int studentId);

        // Drops the record slot cleanly
        Task<ServiceResult<object>> CancelBookingAsync(int bookingId, int studentId);

        // Swept automatically on a thread schedule wrapper (No consumer response payload needed)
        Task ProcessExpiredHoldsAsync();
    }
}
