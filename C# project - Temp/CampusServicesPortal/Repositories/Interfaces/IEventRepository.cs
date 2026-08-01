using System.Collections.Generic;
using System.Threading.Tasks;
using CampusServicesPortal.Models;

namespace CampusServicesPortal.Repositories.Interfaces
{
    public interface IEventRepository
    {
        // === Event Core Queries ===
        Task<Event?> GetEventByIdAsync(int eventId);
        Task<IEnumerable<Event>> GetUpcomingEventsAsync();

        // === Seat & Allocation Validation ===
        Task<bool> IsSeatReservedAsync(int eventId, int seatId);
        Task<int> GetRegistrationCountAsync(int eventId);
        Task<EventRegistration?> GetRegistrationAsync(int eventId, int studentId);

        // === Mutation State Trackers ===
        Task AddEventAsync(Event ev);
        Task AddRegistrationAsync(EventRegistration registration);
        void RemoveRegistration(EventRegistration registration);

        // === Venue Overlap & Capacity Guards (BRD Rule #6 & #13) ===
        Task<Venue?> GetVenueByIdAsync(int venueId);
        Task<bool> IsVenueDoubleBookedAsync(int venueId, DateTime start, DateTime end, int? excludingEventId = null);


        // === Context State Push ===
        Task SaveChangesAsync();
    }
}
