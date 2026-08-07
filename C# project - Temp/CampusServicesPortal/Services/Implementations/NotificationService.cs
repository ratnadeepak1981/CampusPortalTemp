using CampusServicesPortal.DTOs.Requests.Nortifcation;
using CampusServicesPortal.DTOs.Responses.MasterData;
using CampusServicesPortal.Models;
using CampusServicesPortal.Repositories;
using CampusServicesPortal.Services.Interfaces;
using CampusServicesPortal.Wrappers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CampusServicesPortal.Services.Implementations
{
    public class NotificationService : INotificationService
    {
        private readonly INotificationRepository _repository;

        public NotificationService(INotificationRepository repository)
        {
            _repository = repository;
        }

        public async Task<ServiceResult<IEnumerable<NotificationResponseDto>>> GetStudentNotificationsAsync(int studentId)
        {
            var notifications = await _repository.GetByStudentIdAsync(studentId);

            var response = notifications.Select(n => new NotificationResponseDto
            {
                Id = n.Id,
                StudentId = n.StudentId,
                Type = n.Type,
                Message = n.Message,
                IsRead = n.IsRead,
                CreatedAt = n.CreatedAt
            });

            return ServiceResult<IEnumerable<NotificationResponseDto>>.Success(response, 200);
        }

        public async Task<ServiceResult<object>> MarkNotificationAsReadAsync(int notificationId, int studentId)
        {
            var notification = await _repository.GetByIdAndStudentIdAsync(notificationId, studentId);
            if (notification == null)
                return ServiceResult<object>.Failure("Notification record not found or access denied.", 404);

            notification.IsRead = true;

            await _repository.UpdateAsync(notification);
            await _repository.SaveChangesAsync();

            return ServiceResult<object>.Success(new { Message = "Notification marked as read successfully." }, 200);
        }

        public async Task<ServiceResult<object>> SendInternalNotificationAsync(CreateNotificationDto dto)
        {
            var notification = new Notification
            {
                StudentId = dto.StudentId,
                Type = dto.Type,
                Message = dto.Message,
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };

            await _repository.AddAsync(notification);
            await _repository.SaveChangesAsync();

            return ServiceResult<object>.Success(new { Message = "Internal system event notification dispatched." }, 201);
        }
    }
}
