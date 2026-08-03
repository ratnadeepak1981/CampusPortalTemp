using CampusServicesPortal.DTOs.Requests.Complaints;
using CampusServicesPortal.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CampusServicesPortal.Controllers
{
    [ApiController]
    [Route("api/complaints")]
    public class ComplaintsController : BaseApiController
    {
        private readonly IComplaintService  _complaintService;

        public ComplaintsController(IComplaintService complaintService)
        {
            _complaintService = complaintService;
        }

        // Temporary:
        // POST /api/complaints?studentId=1
        [HttpPost]
        public async Task<IActionResult> SubmitComplaint( [FromQuery] int studentId, [FromBody] SubmitComplaintDto request)
        {
            var result =  await _complaintService.SubmitComplaintAsync( studentId,request);

            return ProcessServiceResult(result, "Complaint submitted successfully.");
        }

        // GET /api/complaints/student/1
        [HttpGet("student/{studentId:int}")]
        public async Task<IActionResult>  GetStudentComplaints(int studentId)
        {
            var result =
                await _complaintService
                    .GetStudentComplaintsAsync(studentId);

            return ProcessServiceResult(
                result,
                "Student complaints retrieved successfully.");
        }

        // GET /api/complaints
        // GET /api/complaints?status=Pending
        [HttpGet]
        public async Task<IActionResult> GetComplaints([FromQuery] string? status)
        {
            var result = await _complaintService.GetComplaintsAsync(status);

            return ProcessServiceResult(result,"Complaints retrieved successfully.");
        }

        // PUT /api/complaints/1/status
        [HttpPut("{id:int}/status")]
        public async Task<IActionResult> UpdateComplaintStatus(int id, [FromBody]  UpdateComplaintStatusDto request)
        {
            var result = await _complaintService.UpdateComplaintStatusAsync(id,request);

            return ProcessServiceResult(result,"Complaint status updated successfully.");
        }
    }
}