using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CampusServicesPortal.DTOs.Requests.Hostel.Application;
using CampusServicesPortal.DTOs.Responses.Hostel.Application;
using CampusServicesPortal.Models;
using CampusServicesPortal.Repositories.Interfaces;
using CampusServicesPortal.Services.Interfaces;
using CampusServicesPortal.Wrappers;

namespace CampusServicesPortal.Services.Implementations
{
    public class HostelService : IHostelService
    {
        private readonly IHostelRepository _hostelRepository;

        public HostelService(IHostelRepository hostelRepository)
        {
            _hostelRepository = hostelRepository;
        }

        public async Task<ServiceResult<HostelApplicationResponseDto>> SubmitApplicationAsync(int studentId, SubmitHostelApplicationDto request)
        {
            var existingApplication = await _hostelRepository.GetActiveApplicationByStudentIdAsync(studentId);
            if (existingApplication != null)
            {
                return ServiceResult<HostelApplicationResponseDto>.Failure("Operation Blocked. You already have an active or processed hostel application track record.", 400);
            }

            var application = new HostelApplication
            {
                StudentId = studentId,
                PreferredHostelId = request.HostelId, // Maps request.HostelId to entity PreferredHostelId
                TermSemester = request.TermSemester,
                SpecialRequirements = request.SpecialRequirements,
                Status = "Pending"
            };

            await _hostelRepository.AddApplicationAsync(application);
            await _hostelRepository.SaveChangesAsync();

            var freshRecord = await _hostelRepository.GetApplicationByIdAsync(application.Id);
            return ServiceResult<HostelApplicationResponseDto>.Success(MapToResponseDto(freshRecord!), 201);
        }


        public async Task<ServiceResult<HostelApplicationResponseDto>> UpdateStatusAsync(int applicationId, UpdateHostelStatusDto request)
        {
            var application = await _hostelRepository.GetApplicationByIdAsync(applicationId);
            if (application == null)
            {
                return ServiceResult<HostelApplicationResponseDto>.Failure("Hostel application profile record not found.", 404);
            }

            // Clean validation parsing matching BRD requirements
            string incomingStatus = request.Status.Trim();
            if (incomingStatus != "Approved" && incomingStatus != "Rejected")
            {
                return ServiceResult<HostelApplicationResponseDto>.Failure("Invalid transaction state payload. Status parameter must be 'Approved' or 'Rejected'.", 400);
            }

            application.Status = incomingStatus;

            // If rejected, clear out any room mappings previously staged
            if (incomingStatus == "Rejected")
            {
                application.AssignedRoomId = null;
            }

            await _hostelRepository.SaveChangesAsync();
            return ServiceResult<HostelApplicationResponseDto>.Success(MapToResponseDto(application), 200);
        }

        public async Task<ServiceResult<HostelApplicationResponseDto>> AssignRoomAsync(int applicationId, AssignRoomDto request)
        {
            var application = await _hostelRepository.GetApplicationByIdAsync(applicationId);
            if (application == null)
            {
                return ServiceResult<HostelApplicationResponseDto>.Failure("Hostel application profile record not found.", 404);
            }

            // Rule #3: Reject assignment instantly if an admin has not moved the workflow to 'Approved' [PDF: 0.1.6, 0.1.18]
            if (application.Status != "Approved" && application.Status != "RoomAssigned")
            {
                return ServiceResult<HostelApplicationResponseDto>.Failure("Transaction Aborted. A room cannot be assigned to an application until it is 'Approved'.", 400);
            }

            var room = await _hostelRepository.GetRoomByIdAsync(request.RoomId);
            if (room == null || !room.IsActive)
            {
                return ServiceResult<HostelApplicationResponseDto>.Failure("Target allocation room coordinate record does not exist or is inactive.", 404);
            }

            // Verify the room actually resides within the student's targeted hostel choice block
            if (room.HostelId != application.PreferredHostelId)
            {
                return ServiceResult<HostelApplicationResponseDto>.Failure("Location Mismatch. The selected room does not reside within the preferred hostel facility.", 400);
            }

            // Room Capacity Guard: Compute current load against architectural ceilings [PDF: 0.1.7]
            int activeOccupants = await _hostelRepository.GetRoomCurrentOccupancyAsync(request.RoomId);
            if (activeOccupants >= room.MaxCapacity)
            {
                return ServiceResult<HostelApplicationResponseDto>.Failure($"Allocation Denied. Room {room.RoomNumber} has reached its maximum physical capacity limit of {room.MaxCapacity}.", 409);
            }

            // Finalize status to RoomAssigned state row properties
            application.AssignedRoomId = request.RoomId;
            application.Status = "RoomAssigned";

            await _hostelRepository.SaveChangesAsync();

            // Fetch updated state graph to load fresh room details
            var completeRecord = await _hostelRepository.GetApplicationByIdAsync(applicationId);
            return ServiceResult<HostelApplicationResponseDto>.Success(MapToResponseDto(completeRecord!), 200);
        }

        public async Task<ServiceResult<IEnumerable<HostelApplicationResponseDto>>> GetStudentApplicationsAsync(int studentId)
        {
            // Reuses repository patterns to fetch structural parameters
            var applications = await _hostelRepository.GetAllApplicationsAsync();
            var filtered = applications.Where(a => a.StudentId == studentId).Select(MapToResponseDto);
            return ServiceResult<IEnumerable<HostelApplicationResponseDto>>.Success(filtered, 200);
        }

        public async Task<ServiceResult<IEnumerable<HostelApplicationResponseDto>>> GetAllPendingApplicationsAsync()
        {
            var applications = await _hostelRepository.GetAllApplicationsAsync();
            var pending = applications.Where(a => a.Status == "Pending").Select(MapToResponseDto);
            return ServiceResult<IEnumerable<HostelApplicationResponseDto>>.Success(pending, 200);
        }

        private static HostelApplicationResponseDto MapToResponseDto(HostelApplication app)
        {
            return new HostelApplicationResponseDto
            {
                Id = app.Id,
                StudentId = app.StudentId,
                // Pulls from app.Student.FullName to match your exact entity definition
                StudentName = app.Student?.FullName ?? "Unknown Student",
                HostelName = app.PreferredHostel?.Name ?? "Unknown Building",
                RoomNumber = app.AssignedRoom?.RoomNumber,
                TermSemester = app.TermSemester,
                SpecialRequirements = app.SpecialRequirements,
                Status = app.Status,
                CreatedAt = DateTime.UtcNow
            };
        }


    }
}
