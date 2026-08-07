using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CampusServicesPortal.DTOs.Requests.Labs;
using CampusServicesPortal.DTOs.Responses.Labs;
using CampusServicesPortal.Models;
using CampusServicesPortal.Repositories.Interfaces;
using CampusServicesPortal.Services.Interfaces;
using CampusServicesPortal.Wrappers;

namespace CampusServicesPortal.Services
{
    public class LabService : ILabService
    {
        private readonly ILabRepository _labRepository;

        // Strict, standardized 2-hour university laboratory time blocks
        private static readonly string[] AllowedTimeSlots = new[]
        {
            "08:00 AM - 10:00 AM",
            "10:00 AM - 12:00 PM",
            "12:00 PM - 02:00 PM",
            "02:00 PM - 04:00 PM",
            "04:00 PM - 06:00 PM"
        };

        public LabService(ILabRepository labRepository)
        {
            _labRepository = labRepository;
        }

        public async Task<ServiceResult<LabBookingResponseDto>> CreateBookingHoldAsync(int studentId, CreateLabBookingDto request)
        {
            // 1. Enforce strict matching against our pre-defined 2-hour schedule windows
            if (!AllowedTimeSlots.Contains(request.TimeSlot))
            {
                return ServiceResult<LabBookingResponseDto>.Failure(
                    "Invalid time block selection. Please select an authorized, predefined 2-hour laboratory window.",
                    400
                );
            }

            // 2. Verify target lab exists in the master catalog
            var lab = await _labRepository.GetLabByIdAsync(request.LabId);
            if (lab == null)
            {
                return ServiceResult<LabBookingResponseDto>.Failure("The requested laboratory does not exist.", 404);
            }

            // 3. Enforce Daily Reservation Guard Limit Safeguard Check to prevent resource hoarding
            if (await _labRepository.HasStudentExceededDailyLimitAsync(studentId, request.BookingDate))
            {
                return ServiceResult<LabBookingResponseDto>.Failure("Resource allocation limit reached. You cannot book more than 2 slots on the same date.", 400);
            }

            LabSeat? chosenSeat = null;

            // 4. Branch validation logic based on LabType (BRD Rule #8)
            if (lab.LabType == "Computer")
            {
                if (!request.SeatId.HasValue)
                {
                    return ServiceResult<LabBookingResponseDto>.Failure("A specific workstation seat selection is required for Computer Labs.", 400);
                }

                // Retrieve target seat metadata from structural collections
                chosenSeat = lab.Seats.FirstOrDefault(s => s.Id == request.SeatId.Value);
                if (chosenSeat == null)
                {
                    return ServiceResult<LabBookingResponseDto>.Failure("The selected seat coordinate does not exist in this laboratory layout.", 404);
                }

                if (chosenSeat.IsBroken)
                {
                    return ServiceResult<LabBookingResponseDto>.Failure("This PC station is currently flagged as malfunctioning and cannot be booked.", 400);
                }

                // Check for double booking structural conflicts (BRD Rule #2)
                bool isSeatTaken = await _labRepository.IsSeatBookedAsync(request.LabId, chosenSeat.Id, request.BookingDate, request.TimeSlot);
                if (isSeatTaken)
                {
                    return ServiceResult<LabBookingResponseDto>.Failure("This specific PC station is already held or reserved by another student for this slot.", 409);
                }
            }
            else if (lab.LabType == "Science")
            {
                // Science Labs consume generic capacity slots (BRD Rule #8 unstructured track)
                int activeReservationsCount = await _labRepository.GetActiveBookingCountForSlotAsync(request.LabId, request.BookingDate, request.TimeSlot);
                if (activeReservationsCount >= lab.Capacity)
                {
                    return ServiceResult<LabBookingResponseDto>.Failure("This Science Lab session block has reached its maximum concurrent student capacity limit.", 409);
                }
            }
            else
            {
                return ServiceResult<LabBookingResponseDto>.Failure("Invalid laboratory classification type registered in master catalog.", 400);
            }

            // 5. Calculate time-bound temporary hold expiration window (BRD Rule #12 - 15 minute lease window)
            // int holdMinutes = 15;
            
            // Replace the old hardcoded line 66 with this asynchronous call:
            int holdMinutes = await _labRepository.GetReservationHoldMinutesAsync();
            DateTime expiresAt = DateTime.UtcNow.AddMinutes(holdMinutes);


            // 6. Initialize layout reservation tracking state
            var booking = new LabBooking
            {
                LabId = request.LabId,
                StudentId = studentId,
                SeatId = lab.LabType == "Computer" ? chosenSeat?.Id : null,
                BookingDate = request.BookingDate,
                TimeSlot = request.TimeSlot,
                Status = "Held",
                ExpiresAt = expiresAt
            };

            await _labRepository.AddBookingAsync(booking);
            await _labRepository.SaveChangesAsync();

            // 7. Project data map structure directly into outcoming DTO object package
            var responseDto = MapToResponseDto(booking, lab, chosenSeat?.SeatNumber);
            return ServiceResult<LabBookingResponseDto>.Success(responseDto, 201);
        }

        public async Task<ServiceResult<LabBookingResponseDto>> ConfirmBookingAsync(int bookingId, int studentId)
        {
            var booking = await _labRepository.GetBookingByIdAsync(bookingId);
            if (booking == null)
            {
                return ServiceResult<LabBookingResponseDto>.Failure("Target reservation record was not found.", 404);
            }

            // Enforce secure resource ownership protection (BRD Rule #8 - user context locks)
            if (booking.StudentId != studentId)
            {
                return ServiceResult<LabBookingResponseDto>.Failure("Access Denied. You do not possess authorization ownership over this transaction slot.", 403);
            }

            if (booking.Status != "Held")
            {
                return ServiceResult<LabBookingResponseDto>.Failure($"Invalid operation. This transaction cannot be finalized because its current state is '{booking.Status}'.", 400);
            }

            // Ensure verification expiration checkpoints haven't rolled over past runtime execution limits
            if (booking.ExpiresAt < DateTime.UtcNow)
            {
                booking.Status = "Expired";
                await _labRepository.SaveChangesAsync();
                return ServiceResult<LabBookingResponseDto>.Failure("The temporary reservation lease limit window has expired. Please select your slot again.", 400);
            }

            // Transition state flags to finalized validation
            booking.Status = "Confirmed";
            await _labRepository.SaveChangesAsync();

            var responseDto = MapToResponseDto(booking, booking.Lab!, booking.Seat?.SeatNumber);
            return ServiceResult<LabBookingResponseDto>.Success(responseDto, 200);
        }

        public async Task<ServiceResult<object>> CancelBookingAsync(int bookingId, int studentId)
        {
            var booking = await _labRepository.GetBookingByIdAsync(bookingId);
            if (booking == null)
            {
                return ServiceResult<object>.Failure("Target reservation record was not found.", 404);
            }

            // Enforce safe user context role isolation checks (BRD Rule #8)
            if (booking.StudentId != studentId)
            {
                return ServiceResult<object>.Failure("Access Denied. A student may only cancel their own reservation, not another student's.", 403);
            }

            if (booking.Status == "Cancelled" || booking.Status == "Expired")
            {
                return ServiceResult<object>.Failure("This session allocation is already cancelled or expired.", 400);
            }

            // Soft-drop status flags cleanly instead of hard row deletions to maintain historical integrity logs
            booking.Status = "Cancelled";
            await _labRepository.SaveChangesAsync();

            return ServiceResult<object>.Success(new { Message = "Reservation cancelled successfully." }, 200);
        }

        public async Task ProcessExpiredHoldsAsync()
        {
            // Background thread engine query execution sweep handler context (BRD Rule #12)
            var expiredRecords = await _labRepository.GetExpiredHoldsAsync(DateTime.UtcNow);

            if (expiredRecords.Any())
            {
                foreach (var hold in expiredRecords)
                {
                    hold.Status = "Expired";
                }
                await _labRepository.SaveChangesAsync();
            }
        }

        private static LabBookingResponseDto MapToResponseDto(LabBooking booking, Lab lab, string? seatNumber)
        {
            return new LabBookingResponseDto
            {
                Id = booking.Id,
                StudentId = booking.StudentId,
                LabName = lab.Name,
                LabType = lab.LabType,
                SeatNumber = seatNumber,
                BookingDate = booking.BookingDate,
                TimeSlot = booking.TimeSlot,
                Status = booking.Status,
                ExpiresAt = booking.ExpiresAt
            };
        }
    }
}
