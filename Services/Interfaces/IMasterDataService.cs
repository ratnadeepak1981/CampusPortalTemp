using System.Collections.Generic;
using System.Threading.Tasks;
using CampusServicesPortal.DTOs.Requests.MasterData;
using CampusServicesPortal.DTOs.Responses.MasterData;
using CampusServicesPortal.Wrappers;

namespace CampusServicesPortal.Services.Interfaces
{
    public interface IMasterDataService
    {
        // Server-to-server messaging engine
        Task<ServiceResult<object>> SendInternalNotificationAsync(CreateNotificationDto request);

        // Unpacks unread notifications strings
        Task<ServiceResult<IEnumerable<NotificationResponseDto>>> GetStudentNotificationsAsync(int studentId);

        // Changes item viewing configurations
        Task<ServiceResult<object>> MarkNotificationAsReadAsync(int notificationId, int studentId);

        // Universally overwrites global key-value runtime thresholds (e.g. Hold Timeline Limits)
        Task<ServiceResult<object>> UpdateGlobalSettingAsync(string key, string value);
    }
}
