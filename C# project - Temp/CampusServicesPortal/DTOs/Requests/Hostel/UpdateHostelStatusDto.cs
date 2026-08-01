namespace CampusServicesPortal.DTOs.Requests.Hostel
{
    public class UpdateHostelStatusDto
    {
        public string Status { get; set; } = null!; // Must be "Approved" or "Rejected"
    }
}
