using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CampusServicesPortal.DTOs.Requests.Auth;
using CampusServicesPortal.Services.Interfaces;

namespace CampusServicesPortal.Controllers
{
    [AllowAnonymous]
    [Route("api/auth")]
    public class AuthController : BaseApiController
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        // POST /api/auth/login — Authenticate credentials & issue token profile [PDF: 0.1.2]
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequestDto request)
        {
            var result = await _authService.LoginAsync(request);
            return ProcessServiceResult(result, "Identity authenticated successfully. Tokens issued.");
        }

        // POST /api/auth/verify-email — Single-use confirmation gate [PDF: 0.1.4]
        [HttpPost("verify-email")]
        public async Task<IActionResult> VerifyEmail([FromBody] VerifyEmailRequestDto request)
        {
            var result = await _authService.VerifyEmailAsync(request);
            return ProcessServiceResult(result, "Email address confirmed and verified successfully.");
        }

        // 🆕 POST /api/auth/resend-verification — Re-sends a verification token to an unverified student account [PDF: 0.1.5]
        [HttpPost("resend-verification")]
        public async Task<IActionResult> ResendVerification([FromBody] ResendVerificationRequestDto request)
        {
            var result = await _authService.ResendVerificationEmailAsync(request);
            return ProcessServiceResult(result, "A fresh email verification link has been dispatched.");
        }


        // POST /api/auth/forgot-password — Dispatches cryptographic reset token [PDF: 0.1.4]
        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequestDto request)
        {
            var result = await _authService.ForgotPasswordAsync(request);
            return ProcessServiceResult(result, "Password reset token generated successfully.");
        }

        // POST /api/auth/reset-password — Validates token window and overwrites hash [PDF: 0.1.4]
        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequestDto request)
        {
            var result = await _authService.ResetPasswordAsync(request);
            return ProcessServiceResult(result, "Password reset and updated successfully.");
        }

        // GET /api/auth/deactivate-check/{studentId} — Evaluates blocks before deactivation (Rule #6 & #11) [PDF: 0.1.5, 0.1.19]
        [Authorize(Roles = "Admin")]
        [HttpGet("deactivate-check/{studentId}")]
        public async Task<IActionResult> CheckDeactivation(int studentId)
        {
            var result = await _authService.CheckDeactivationEligibilityAsync(studentId);
            return ProcessServiceResult(result, "Student account deactivation eligibility evaluation complete.");
        }

        // POST /api/auth/deactivate/{studentId} — Admin: Applies soft deletion timestamp flag [PDF: 0.1.5, 0.1.19]
        [Authorize(Roles = "Admin")]
        [HttpPost("deactivate/{studentId}")]
        public async Task<IActionResult> DeactivateAccount(int studentId)
        {
            var result = await _authService.DeactivateAccountAsync(studentId);
            return ProcessServiceResult(result, "Student account profile has been deactivated successfully.");
        }

        // POST /api/auth/reactivate/{studentId} — Admin: Restores soft-deleted account state [PDF: 0.1.5]
        [Authorize(Roles = "Admin")]
        [HttpPost("reactivate/{studentId}")]
        public async Task<IActionResult> ReactivateAccount(int studentId)
        {
            var result = await _authService.ReactivateAccountAsync(studentId);
            return ProcessServiceResult(result, "Student account profile has been reactivated successfully.");
        }
    }
}
