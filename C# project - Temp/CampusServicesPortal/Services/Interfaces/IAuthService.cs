using System.Threading.Tasks;
using CampusServicesPortal.DTOs.Requests.Auth;
using CampusServicesPortal.DTOs.Responses.Auth;
using CampusServicesPortal.Wrappers; // Crucial import for ServiceResult

namespace CampusServicesPortal.Services.Interfaces
{
    public interface IAuthService
    {
        // Rule: Validates student email and password hash, blocks unverified or deactivated profiles
        Task<ServiceResult<AuthResponseDto>> LoginAsync(LoginRequestDto request);

        // Rule: Single-use confirmation gate that sets EmailVerified to true
        Task<ServiceResult<bool>> VerifyEmailAsync(VerifyEmailRequestDto request);

        Task<ServiceResult<bool>> ResendVerificationEmailAsync(ResendVerificationRequestDto request);

        // Rule: Generates a short-lived cryptographically secure link string if the user profile matches
        Task<ServiceResult<object>> ForgotPasswordAsync(ForgotPasswordRequestDto request);

        // Rule: Validates token expiration window, clears it, and overwrites with a fresh salted password hash
        Task<ServiceResult<object>> ResetPasswordAsync(ResetPasswordRequestDto request);

        // Rule 6: Checks for active room keys, outstanding financial balances, or un-resolved maintenance complaints before deactivating a student account
        Task<ServiceResult<DeactivationCheckResponseDto>> CheckDeactivationEligibilityAsync(int studentId);

        // Rule: Applies the soft deletion timestamp flag and prevents future portal sign-ins
        Task<ServiceResult<object>> DeactivateAccountAsync(int studentId);

        Task<ServiceResult<object>> ReactivateAccountAsync(int studentId);
    }
}
