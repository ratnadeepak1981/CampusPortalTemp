using CampusServicesPortal.DTOs.Requests.Certificates;
using CampusServicesPortal.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CampusServicesPortal.Controllers
{
    [ApiController]
    [Route("api/certificate-requests")]
    public class CertificateRequestsController
        : BaseApiController
    {
        private readonly ICertificateService
            _certificateService;

        public CertificateRequestsController(
            ICertificateService certificateService)
        {
            _certificateService = certificateService;
        }

        // Temporary:
        // POST /api/certificate-requests?studentId=2
        [HttpPost]
        public async Task<IActionResult>
            SubmitCertificateRequest(
                [FromQuery] int studentId,
                [FromBody]
                SubmitCertificateRequestDto request)
        {
            var result =
                await _certificateService
                    .RequestCertificateAsync(
                        studentId,
                        request);

            return ProcessServiceResult(
                result,
                "Certificate request submitted successfully.");
        }

        // GET /api/certificate-requests/student/2
        [HttpGet("student/{studentId:int}")]
        public async Task<IActionResult>
            GetStudentRequests(int studentId)
        {
            var result =
                await _certificateService
                    .GetStudentRequestsAsync(studentId);

            return ProcessServiceResult(
                result,
                "Student certificate requests retrieved successfully.");
        }

        // GET /api/certificate-requests
        // GET /api/certificate-requests?status=Pending
        [HttpGet]
        public async Task<IActionResult>
            GetRequests([FromQuery] string? status)
        {
            var result =
                await _certificateService
                    .GetRequestsAsync(status);

            return ProcessServiceResult(
                result,
                "Certificate requests retrieved successfully.");
        }

        // PUT /api/certificate-requests/3/status
        [HttpPut("{id:int}/status")]
        public async Task<IActionResult>
            UpdateRequestStatus(
                int id,
                [FromBody]
                UpdateCertificateStatusDto request)
        {
            var result =
                await _certificateService
                    .UpdateRequestStatusAsync(
                        id,
                        request);

            return ProcessServiceResult(
                result,
                "Certificate request status updated successfully.");
        }
    }
}