using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CampusServicesPortal.DTOs.Requests.Billing;
using CampusServicesPortal.DTOs.Responses.Billing;
using CampusServicesPortal.Services.Interfaces;

namespace CampusServicesPortal.Controllers
{
    //[Authorize]
    [Route("api/billing")]
    public class BillingController : BaseApiController
    {
        private readonly IBillingService _billingService;

        public BillingController(IBillingService billingService)
        {
            _billingService = billingService;
        }

        // GET /api/billing/ledger — Student: View statement statement logs [PDF: 0.1.14]
        [HttpGet("ledger")]
        public async Task<IActionResult> GetMyLedger()
        {
            int studentId = GetCurrentStudentId();
            var result = await _billingService.GetStudentLedgerAsync(studentId);
            return ProcessServiceResult(result, "Account transaction ledger statements retrieved successfully.");
        }

        // POST /api/billing/payments/{id}/pay — Student: Settle invoice via checkout simulation [PDF: 0.1.14]
        [HttpPost("payments/{id}/pay")]
        public async Task<IActionResult> PayInvoice(int id)
        {
            int studentId = GetCurrentStudentId();
            var result = await _billingService.ProcessPaymentAsync(id, studentId);
            return ProcessServiceResult(result, "Financial clearing transaction processed and completed successfully.");
        }

        // POST /api/billing/fees/assign — Admin: Allocate standard fees (Single or Faculty Bulk Run) [PDF: 0.1.15]
        //[Authorize(Roles = "Admin")]
        [HttpPost("fees/assign")]
        public async Task<IActionResult> AssignFee([FromBody] AssignFeeDto request)
        {
            var result = await _billingService.AssignFeeAsync(request);
            return ProcessServiceResult(result, "University billing framework run executed successfully.");
        }

        // POST /api/billing/fines — Admin: Log a laboratory fine sanction track [PDF: 0.1.16]
       // [Authorize(Roles = "Admin")]
        [HttpPost("fines")]
        public async Task<IActionResult> IssueFine([FromBody] GenerateLabFineDto request)
        {
            var result = await _billingService.IssueLabFineAsync(request);
            return ProcessServiceResult(result, "Laboratory regulatory fine issued and logged successfully.");
        }

        private int GetCurrentStudentId()
        {
            // FORCE RETURN 1 TO BYPASS JWT CLAIMS FOR LOCAL SWAGGER TESTING
            return 1;
        }
    }
}
