using CampusServicesPortal.DTOs.Requests.Auth;
using CampusServicesPortal.DTOs.Responses.Auth;
using CampusServicesPortal.Repositories.Interfaces;
using CampusServicesPortal.Services.Interfaces;
using CampusServicesPortal.Wrappers;
using System;
using System.Threading.Tasks;

namespace CampusServicesPortal.Services.Implementations
{
    public class AuthService : IAuthService
    {
        private readonly IAuthRepository _authRepository;
        private readonly ITokenService _tokenService;

        public AuthService(IAuthRepository authRepository, ITokenService tokenService)
        {
            _authRepository = authRepository;
            _tokenService = tokenService;
        }

        public async Task<ServiceResult<AuthResponseDto>> LoginAsync(LoginRequestDto request)
        {
            var student = await _authRepository.GetStudentByEmailAsync(request.Email);

            // FIX: Instead of .IsActive, we confirm account validity by ensuring DeactivatedAt IS NULL
            if (student == null || student.User == null || student.DeactivatedAt.HasValue)
            {
                return ServiceResult<AuthResponseDto>.Failure("Invalid email credentials or account is suspended.", 401);
            }

            bool isPasswordCorrect = BCrypt.Net.BCrypt.Verify(request.Password, student.User.PasswordHash);
            if (!isPasswordCorrect)
            {
                return ServiceResult<AuthResponseDto>.Failure("Invalid email credentials or account is suspended.", 401);
            }

            string tokenString = _tokenService.GenerateJwtToken(student, "Student");

            // MANUAL MAPPING ENGINE (No AutoMapper)
            var profileResponse = new StudentProfileResponseDto
            {
                Id = student.Id,
                IndexNumber = student.IndexNumber,
                Name = student.FullName, // Aligned to use your FullName column
                Email = student.User.Email,
                ContactDetails = student.ContactDetails,
                EmailVerified = student.EmailVerified, // Aligned to use your Student-level column
                IsActive = !student.DeactivatedAt.HasValue, // Inverts the date check for frontend boolean tracking
                FacultyName = student.Faculty != null ? student.Faculty.Name : "Unassigned"
            };

            var responsePayload = new AuthResponseDto
            {
                Token = tokenString,
                Role = "Student",
                Profile = profileResponse
            };

            return ServiceResult<AuthResponseDto>.Success(responsePayload, 200);
        }

        

        // Unused stubs to fulfill your interface contracts
        public async Task<ServiceResult<bool>> VerifyEmailAsync(VerifyEmailRequestDto request) => throw new NotImplementedException();
        public async Task<ServiceResult<object>> ForgotPasswordAsync(ForgotPasswordRequestDto request) => throw new NotImplementedException();
        public async Task<ServiceResult<object>> ResetPasswordAsync(ResetPasswordRequestDto request) => throw new NotImplementedException();
        public async Task<ServiceResult<DeactivationCheckResponseDto>> CheckDeactivationEligibilityAsync(int studentId) => throw new NotImplementedException();
        public async Task<ServiceResult<object>> DeactivateAccountAsync(int studentId) => throw new NotImplementedException();
        
    }
}
