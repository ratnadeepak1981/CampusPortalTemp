using CampusServicesPortal.Models;

namespace CampusServicesPortal.Repositories.Interfaces
{
    public interface IHostelRepository
    {
        Task<HostelApplication?> GetApplicationByIdAsync(int id);
        Task<HostelApplication?> GetActiveApplicationByStudentIdAsync(int studentId);
        Task<IEnumerable<HostelApplication>> GetAllApplicationsAsync();
        Task<Room?> GetRoomByIdAsync(int roomId);
        Task<int> GetRoomCurrentOccupancyAsync(int roomId);
        Task AddApplicationAsync(HostelApplication application);
        Task SaveChangesAsync();
    }
}
