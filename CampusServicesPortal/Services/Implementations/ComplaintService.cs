using CampusServicesPortal.DTOs.Requests.Complaints;
using CampusServicesPortal.DTOs.Responses.Complaints;
using CampusServicesPortal.Models;
using CampusServicesPortal.Repositories.Interfaces;
using CampusServicesPortal.Services.Interfaces;
using CampusServicesPortal.Wrappers;

namespace CampusServicesPortal.Services.Implementations
{
    public class ComplaintService : IComplaintService
    {
        private readonly IComplaintRepository
            _complaintRepository;

        public ComplaintService(
            IComplaintRepository complaintRepository)
        {
            _complaintRepository = complaintRepository;
        }

        public async Task<ServiceResult<ComplaintResponseDto>>
            SubmitComplaintAsync(
                int studentId,
                SubmitComplaintDto request)
        {
            bool studentExists =
                await _complaintRepository
                    .StudentExistsAsync(studentId);

            if (!studentExists)
            {
                return ServiceResult<ComplaintResponseDto>
                    .Failure("Student not found.", 404);
            }

            var category =
                await _complaintRepository
                    .GetCategoryByIdAsync(request.CategoryId);

            if (category == null)
            {
                return ServiceResult<ComplaintResponseDto>
                    .Failure(
                        "Complaint category not found.",
                        404);
            }

            if (!category.IsActive)
            {
                return ServiceResult<ComplaintResponseDto>
                    .Failure(
                        "The selected complaint category is inactive.",
                        400);
            }

            var complaint = new Complaint
            {
                StudentId = studentId,
                CategoryId = request.CategoryId,
                Description = request.Description.Trim(),
                Status = "Pending",
                CreatedAt = DateTime.UtcNow
            };

            await _complaintRepository
                .AddComplaintAsync(complaint);

            await _complaintRepository.SaveChangesAsync();

            var savedComplaint =
                await _complaintRepository
                    .GetComplaintByIdAsync(complaint.Id);

            var response =
                MapComplaint(savedComplaint ?? complaint);

            return ServiceResult<ComplaintResponseDto>
                .Success(response, 201);
        }

        public async Task<ServiceResult<
            IEnumerable<ComplaintResponseDto>>>
            GetStudentComplaintsAsync(int studentId)
        {
            bool studentExists =
                await _complaintRepository
                    .StudentExistsAsync(studentId);

            if (!studentExists)
            {
                return ServiceResult<
                    IEnumerable<ComplaintResponseDto>>
                    .Failure("Student not found.", 404);
            }

            var complaints =
                await _complaintRepository
                    .GetComplaintsByStudentIdAsync(studentId);

            var response = complaints
                .Select(MapComplaint)
                .ToList();

            return ServiceResult<
                IEnumerable<ComplaintResponseDto>>
                .Success(response, 200);
        }

        public async Task<ServiceResult<
            IEnumerable<ComplaintResponseDto>>>
            GetComplaintsAsync(string? status)
        {
            string? normalizedStatus = null;

            if (!string.IsNullOrWhiteSpace(status))
            {
                normalizedStatus = NormalizeStatus(status);

                if (normalizedStatus == null)
                {
                    return ServiceResult<
                        IEnumerable<ComplaintResponseDto>>
                        .Failure(
                            "Status must be Pending, In Progress, or Resolved.",
                            400);
                }
            }

            var complaints =
                await _complaintRepository
                    .GetComplaintsAsync(normalizedStatus);

            var response = complaints
                .Select(MapComplaint)
                .ToList();

            return ServiceResult<
                IEnumerable<ComplaintResponseDto>>
                .Success(response, 200);
        }

        public async Task<ServiceResult<ComplaintResponseDto>>
            UpdateComplaintStatusAsync(
                int complaintId,
                UpdateComplaintStatusDto request)
        {
            var complaint =
                await _complaintRepository
                    .GetComplaintByIdAsync(complaintId);

            if (complaint == null)
            {
                return ServiceResult<ComplaintResponseDto>
                    .Failure("Complaint not found.", 404);
            }

            var nextStatus =
                NormalizeStatus(request.Status);

            if (nextStatus == null)
            {
                return ServiceResult<ComplaintResponseDto>
                    .Failure(
                        "Status must be Pending, In Progress, or Resolved.",
                        400);
            }

            bool validTransition =
                IsValidStatusTransition(
                    complaint.Status,
                    nextStatus);

            if (!validTransition)
            {
                return ServiceResult<ComplaintResponseDto>
                    .Failure(
                        $"Invalid status change from " +
                        $"'{complaint.Status}' to '{nextStatus}'. " +
                        "Use Pending -> In Progress -> Resolved.",
                        400);
            }

            complaint.Status = nextStatus;

            complaint.ResolutionNote =
                string.IsNullOrWhiteSpace(
                    request.ResolutionNote)
                    ? null
                    : request.ResolutionNote.Trim();

            await _complaintRepository.SaveChangesAsync();

            return ServiceResult<ComplaintResponseDto>
                .Success(
                    MapComplaint(complaint),
                    200);
        }

        public async Task<ServiceResult<
            IEnumerable<ComplaintCategoryResponseDto>>>
            GetActiveCategoriesAsync()
        {
            var categories =
                await _complaintRepository
                    .GetActiveCategoriesAsync();

            var response = categories
                .Select(MapCategory)
                .ToList();

            return ServiceResult<
                IEnumerable<ComplaintCategoryResponseDto>>
                .Success(response, 200);
        }

        public async Task<
            ServiceResult<ComplaintCategoryResponseDto>>
            CreateCategoryAsync(
                CreateComplaintCategoryDto request)
        {
            string name = request.Name.Trim();

            bool nameExists =
                await _complaintRepository
                    .CategoryNameExistsAsync(name);

            if (nameExists)
            {
                return ServiceResult<
                    ComplaintCategoryResponseDto>
                    .Failure(
                        "A complaint category with this name already exists.",
                        409);
            }

            var category = new ComplaintCategory
            {
                Name = name,
                IsActive = true
            };

            await _complaintRepository
                .AddCategoryAsync(category);

            await _complaintRepository.SaveChangesAsync();

            return ServiceResult<
                ComplaintCategoryResponseDto>
                .Success(
                    MapCategory(category),
                    201);
        }

        public async Task<
            ServiceResult<ComplaintCategoryResponseDto>>
            UpdateCategoryAsync(
                int categoryId,
                UpdateComplaintCategoryDto request)
        {
            var category =
                await _complaintRepository
                    .GetCategoryByIdAsync(categoryId);

            if (category == null)
            {
                return ServiceResult<
                    ComplaintCategoryResponseDto>
                    .Failure(
                        "Complaint category not found.",
                        404);
            }

            string name = request.Name.Trim();

            bool nameExists =
                await _complaintRepository
                    .CategoryNameExistsAsync(
                        name,
                        categoryId);

            if (nameExists)
            {
                return ServiceResult<
                    ComplaintCategoryResponseDto>
                    .Failure(
                        "A complaint category with this name already exists.",
                        409);
            }

            category.Name = name;
            category.IsActive = request.IsActive;

            _complaintRepository.UpdateCategory(category);

            await _complaintRepository.SaveChangesAsync();

            return ServiceResult<
                ComplaintCategoryResponseDto>
                .Success(
                    MapCategory(category),
                    200);
        }

        public async Task<ServiceResult<bool>>
            DeleteCategoryAsync(int categoryId)
        {
            var category =
                await _complaintRepository
                    .GetCategoryByIdAsync(categoryId);

            if (category == null)
            {
                return ServiceResult<bool>
                    .Failure(
                        "Complaint category not found.",
                        404);
            }

            bool categoryHasComplaints =
                await _complaintRepository
                    .CategoryHasComplaintsAsync(categoryId);

            if (categoryHasComplaints)
            {
                // Referenced category: soft delete
                category.IsActive = false;

                _complaintRepository
                    .UpdateCategory(category);
            }
            else
            {
                // Unused category: hard delete
                _complaintRepository
                    .DeleteCategory(category);
            }

            await _complaintRepository.SaveChangesAsync();

            return ServiceResult<bool>
                .Success(true, 200);
        }

        private static ComplaintResponseDto
            MapComplaint(Complaint complaint)
        {
            return new ComplaintResponseDto
            {
                Id = complaint.Id,
                StudentId = complaint.StudentId,
                StudentName =
                    complaint.Student?.FullName
                    ?? string.Empty,
                CategoryId = complaint.CategoryId,
                CategoryName =
                    complaint.Category?.Name
                    ?? string.Empty,
                Description = complaint.Description,
                Status = complaint.Status,
                ResolutionNote =
                    complaint.ResolutionNote,
                CreatedAt = complaint.CreatedAt
            };
        }

        private static ComplaintCategoryResponseDto
            MapCategory(ComplaintCategory category)
        {
            return new ComplaintCategoryResponseDto
            {
                Id = category.Id,
                Name = category.Name,
                IsActive = category.IsActive
            };
        }

        private static string?
            NormalizeStatus(string status)
        {
            return status
                .Trim()
                .ToLowerInvariant() switch
            {
                "pending" => "Pending",

                "in progress" => "In Progress",

                "resolved" => "Resolved",

                _ => null
            };
        }

        private static bool IsValidStatusTransition(
            string currentStatus,
            string nextStatus)
        {
            return
                (currentStatus == "Pending" &&
                 nextStatus == "In Progress")
                ||
                (currentStatus == "In Progress" &&
                 nextStatus == "Resolved");
        }
    }
}