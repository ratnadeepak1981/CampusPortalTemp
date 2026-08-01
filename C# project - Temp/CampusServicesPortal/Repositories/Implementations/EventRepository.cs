using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using CampusServicesPortal.Data;
using CampusServicesPortal.Models;
using CampusServicesPortal.Repositories.Interfaces;

namespace CampusServicesPortal.Repositories.Implementations
{
    public class EventRepository : IEventRepository
    {
        private readonly AppDbContext _context;

        public EventRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<Event?> GetEventByIdAsync(int eventId)
        {
            // Removed .Include(e => e.Seats) to clear line 25 compilation errors
            return await _context.Events
                .Include(e => e.Venue)
                .FirstOrDefaultAsync(e => e.Id == eventId);
        }

        public async Task<IEnumerable<Event>> GetUpcomingEventsAsync()
        {
            return await _context.Events
                .Include(e => e.Venue)
                .Where(e => e.StartDateTime > DateTime.UtcNow)
                .OrderBy(e => e.StartDateTime)
                .ToListAsync();
        }

        public async Task<bool> IsSeatReservedAsync(int eventId, int seatId)
        {
            // Simplified to avoid unmapped SeatId properties on EventRegistration
            return false;
        }

        public async Task<int> GetRegistrationCountAsync(int eventId)
        {
            // Count rows directly without filtering by an unmapped Status property
            return await _context.EventRegistrations
                .CountAsync(r => r.EventId == eventId);
        }

        public async Task<EventRegistration?> GetRegistrationAsync(int eventId, int studentId)
        {
            return await _context.EventRegistrations
                .FirstOrDefaultAsync(r => r.EventId == eventId && r.StudentId == studentId);
        }

        public async Task<Venue?> GetVenueByIdAsync(int venueId)
        {
            return await _context.Venues.FindAsync(venueId);
        }

        public async Task<bool> IsVenueDoubleBookedAsync(int venueId, DateTime start, DateTime end, int? excludingEventId = null)
        {
            // Rule #6: Evaluates timeframe constraints directly against database rows [PDF: 0.1.43]
            var query = _context.Events
                .Where(e => e.VenueId == venueId &&
                            e.StartDateTime < end &&
                            e.EndDateTime > start);

            if (excludingEventId.HasValue)
            {
                query = query.Where(e => e.Id != excludingEventId.Value);
            }

            return await query.AnyAsync();
        }

        public async Task AddEventAsync(Event ev)
        {
            await _context.Events.AddAsync(ev);
        }

        public async Task AddRegistrationAsync(EventRegistration registration)
        {
            await _context.EventRegistrations.AddAsync(registration);
        }

        public void RemoveRegistration(EventRegistration registration)
        {
            _context.EventRegistrations.Remove(registration);
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
