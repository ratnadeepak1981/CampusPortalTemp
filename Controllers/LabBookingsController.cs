using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CampusServicesPortal.DTOs.Requests.Labs;
using CampusServicesPortal.DTOs.Responses.Labs;
using CampusServicesPortal.Services.Interfaces;

namespace CampusServicesPortal.Controllers
{
    //[Authorize]
    [Route("api/labbookings")] // Enforces mandatory attribute routing for the ApiController engine
    public class LabBookingsController : BaseApiController
    {
        private readonly ILabService _labService;

        public LabBookingsController(ILabService labService)
        {
            _labService = labService;
        }

        // POST /api/labbookings — Create a 15-minute temporary reservation hold (Rule #2 & #12)
        [HttpPost]
        public async Task<IActionResult> CreateBookingHold([FromBody] CreateLabBookingDto request)
        {
            int studentId = GetCurrentStudentId();
            var result = await _labService.CreateBookingHoldAsync(studentId, request);
            return ProcessServiceResult(result, "Laboratory workstation lease hold initialized successfully.");
        }

        // PUT /api/labbookings/{id}/confirm — Finalize a held booking to 'Confirmed'
        [HttpPut("{id}/confirm")]
        public async Task<IActionResult> ConfirmBooking(int id)
        {
            int studentId = GetCurrentStudentId();
            var result = await _labService.ConfirmBookingAsync(id, studentId);
            return ProcessServiceResult(result, "Laboratory workstation reservation finalized and confirmed successfully.");
        }

        // DELETE /api/labbookings/{id} — Cancel an existing active booking slot (Rule #8)
        [HttpDelete("{id}")]
        public async Task<IActionResult> CancelBooking(int id)
        {
            int studentId = GetCurrentStudentId();
            var result = await _labService.CancelBookingAsync(id, studentId);
            return ProcessServiceResult(result, "Laboratory session allocation slot cancelled successfully.");
        }

        /// <summary>
        /// Safely extracts the authenticated student's unique identity database anchor from JWT claims.
        /// </summary>
        private int GetCurrentStudentId()
        {
            
            /*uncomment when jwt enabled.
             * 
             * 
            var nameIdentifierClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(nameIdentifierClaim) || !int.TryParse(nameIdentifierClaim, out int studentId))
            {
                var subClaim = User.FindFirst("sub")?.Value;
                if (!string.IsNullOrEmpty(subClaim) && int.TryParse(subClaim, out studentId))
                {
                    return studentId;
                }

                throw new UnauthorizedAccessException("Identity verification failed. Invalid student token context.");
            }

            return studentId;
            */

            return 1;
        }
    }
}
