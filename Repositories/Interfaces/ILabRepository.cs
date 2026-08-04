using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CampusServicesPortal.Models;

namespace CampusServicesPortal.Repositories.Interfaces
{
    public interface ILabRepository
    {
        // === Core Retrieval Queries ===
        Task<Lab?> GetLabByIdAsync(int labId);
        Task<LabBooking?> GetBookingByIdAsync(int bookingId);
        Task<IEnumerable<LabBooking>> GetActiveStudentBookingsAsync(int studentId);

        // === Validation Rule Checks ===
        Task<bool> IsSeatBookedAsync(int labId, int seatId, DateTime date, string timeSlot);
        Task<int> GetActiveBookingCountForSlotAsync(int labId, DateTime date, string timeSlot);
        Task<bool> HasStudentExceededDailyLimitAsync(int studentId, DateTime date);

        // === Mutation Operations ===
        Task AddBookingAsync(LabBooking booking);


        Task<IEnumerable<LabBooking>> GetExpiredHoldsAsync(DateTime thresholdTime);

        Task<int> GetReservationHoldMinutesAsync();
        // === Commit Changes ===
        Task SaveChangesAsync();
    }
}
