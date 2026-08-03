using System.Collections.Generic;
using System.Threading.Tasks;
using CampusServicesPortal.DTOs.Requests.Events;
using CampusServicesPortal.DTOs.Responses.Events;
using CampusServicesPortal.Wrappers;

namespace CampusServicesPortal.Services.Interfaces
{
    public interface IEventService
    {
        // Staging venue profiles and operational layout rules
        Task<ServiceResult<EventResponseDto>> CreateEventAsync(CreateEventDto request);

        // Core gate-keeper system managing unnumbered capacities vs reserved tickets
        Task<ServiceResult<EventResponseDto>> RegisterForEventAsync(int studentId, RegisterEventDto request);

        // Releases a seat booking row safely
        Task<ServiceResult<object>> CancelRegistrationAsync(int eventId, int studentId);

        // Fetches active schedules
        Task<ServiceResult<IEnumerable<EventResponseDto>>> GetAvailableEventsAsync();

        Task ProcessExpiredHoldsAsync();


    }
}
