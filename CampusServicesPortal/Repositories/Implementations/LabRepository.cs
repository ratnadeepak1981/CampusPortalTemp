using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using CampusServicesPortal.Data;
using CampusServicesPortal.Models;
using CampusServicesPortal.Repositories.Interfaces;

namespace CampusServicesPortal.Repositories
{
    public class LabRepository : ILabRepository
    {
        private readonly AppDbContext _context;

        public LabRepository(AppDbContext context)
        {
            _context = context;
        }

        // === Core Retrieval Queries ===
        public async Task<Lab?> GetLabByIdAsync(int labId)
        {
            return await _context.Labs
                .Include(l => l.Seats)
                .FirstOrDefaultAsync(l => l.Id == labId && l.IsActive);
        }

        public async Task<LabBooking?> GetBookingByIdAsync(int bookingId)
        {
            return await _context.LabBookings
                .Include(b => b.Lab)
                .Include(b => b.Seat)
                .FirstOrDefaultAsync(b => b.Id == bookingId);
        }

        public async Task<int> GetReservationHoldMinutesAsync()
        {
            var setting = await _context.SystemSettings
                .FirstOrDefaultAsync(s => s.SettingKey == "reservation-hold-minutes");

            // Return the database property value if configured, otherwise securely fall back to the 15-minute baseline [PDF: 0.1.38]
            return setting != null && int.TryParse(setting.SettingValue, out int minutes) ? minutes : 15;
        }


        public async Task<IEnumerable<LabBooking>> GetActiveStudentBookingsAsync(int studentId)
        {
            // For GET /api/lab-bookings/student/{studentId} - filters out dropped requests
            return await _context.LabBookings
                .Include(b => b.Lab)
                .Include(b => b.Seat)
                .Where(b => b.StudentId == studentId && b.Status != "Expired" && b.Status != "Cancelled")
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();
        }

        // === Validation Rule Checks ===
        public async Task<bool> IsSeatBookedAsync(int labId, int seatId, DateTime date, string timeSlot)
        {
            // Rule #8: Checks if a specific numbered seat is already held or confirmed by someone else
            return await _context.LabBookings
                .AnyAsync(b => b.LabId == labId &&
                               b.SeatId == seatId &&
                               b.BookingDate.Date == date.Date &&
                               b.TimeSlot == timeSlot &&
                               b.Status != "Expired" &&
                               b.Status != "Cancelled");
        }

        public async Task<int> GetActiveBookingCountForSlotAsync(int labId, DateTime date, string timeSlot)
        {
            // Rule #8: Tracks active concurrent load against overall capacity ceilings (for Science Labs)
            return await _context.LabBookings
                .CountAsync(b => b.LabId == labId &&
                                 b.BookingDate.Date == date.Date &&
                                 b.TimeSlot == timeSlot &&
                                 b.Status != "Expired" &&
                                 b.Status != "Cancelled");
        }

        public async Task<bool> HasStudentExceededDailyLimitAsync(int studentId, DateTime date)
        {
            // Checks if a student is attempting to block multiple slots on the exact same academic date
            int dailyCount = await _context.LabBookings
                .CountAsync(b => b.StudentId == studentId &&
                                 b.BookingDate.Date == date.Date &&
                                 b.Status != "Expired" &&
                                 b.Status != "Cancelled");

            return dailyCount >= 2; // Assuming a strict safe baseline limit threshold of 2 sessions max per day
        }

        // === Mutation Operations ===
        public async Task AddBookingAsync(LabBooking booking)
        {
            await _context.LabBookings.AddAsync(booking);
        }

        public async Task<IEnumerable<LabBooking>> GetExpiredHoldsAsync(DateTime thresholdTime)
        {
            // Rule #12: Fetches items that timed out without matching confirmation records
            return await _context.LabBookings
                .Where(b => b.Status == "Held" && b.ExpiresAt < thresholdTime)
                .ToListAsync();
        }

        // === Commit Changes ===
        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
