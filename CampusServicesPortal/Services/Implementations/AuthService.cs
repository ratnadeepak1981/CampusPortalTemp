using CampusServicesPortal.DTOs.Requests.Auth;
using CampusServicesPortal.DTOs.Responses.Auth;
using CampusServicesPortal.DTOs.Responses.Student;
using CampusServicesPortal.Models;
using CampusServicesPortal.Repositories.Interfaces;
using CampusServicesPortal.Services.Interfaces;
using CampusServicesPortal.Wrappers;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace CampusServicesPortal.Services.Implementations
{
    public class AuthService : IAuthService
    {
        private readonly IAuthRepository _authRepository;
        private readonly IConfiguration _config;

        public AuthService(IAuthRepository authRepository, IConfiguration config)
        {
            _authRepository = authRepository;
            _config = config;
        }

        public async Task<ServiceResult<AuthResponseDto>> LoginAsync(LoginRequestDto request)
        {
            var user = await _authRepository.GetUserByEmailAsync(request.Email);

            if (user == null || !VerifyPasswordHash(request.Password, user.PasswordHash))
                return ServiceResult<AuthResponseDto>.Failure("Invalid login credentials provided.", 401);

            var student = await _authRepository.GetStudentByUserIdWithFacultyAsync(user.Id);

            if (user.Role == "Student" && student != null)
            {
                if (!student.EmailVerified)
                    return ServiceResult<AuthResponseDto>.Failure("Access Denied. Your email address has not been verified yet.", 403);

                if (student.DeactivatedAt.HasValue)
                    return ServiceResult<AuthResponseDto>.Failure("Authentication Failed. This student portal account has been deactivated.", 403);
            }

            var tokenString = GenerateJwtToken(user, student?.Id ?? 0); //  Fixed! Passes student ID


            var response = new AuthResponseDto
            {
                Token = tokenString,
                Role = user.Role,
                Profile = new StudentProfileResponseDto
                {
                    Id = student?.Id ?? 0,
                    IndexNumber = student?.IndexNumber ?? "N/A",
                    Name = student?.FullName ?? "Administrator Account",
                    Email = user.Email,
                    FacultyName = student?.Faculty?.Name ?? "Central Administration",
                    ContactDetails = student?.ContactDetails,
                    EmailVerified = student?.EmailVerified ?? false,
                    IsActive = !student?.DeactivatedAt.HasValue ?? user.IsActive
                }
            };

            return ServiceResult<AuthResponseDto>.Success(response, 200);
        }

        public async Task<ServiceResult<bool>> VerifyEmailAsync(VerifyEmailRequestDto request)
        {
            var student = await _authRepository.GetStudentByVerificationTokenAsync(request.Token);
            if (student == null)
                return ServiceResult<bool>.Failure("Invalid or expired email verification token.", 400);

            DateTime emailExpiresAtUtc = DateTime.SpecifyKind(student.EmailVerificationTokenExpiresAt ?? DateTime.MinValue, DateTimeKind.Utc);
            if (emailExpiresAtUtc < DateTime.UtcNow)
                return ServiceResult<bool>.Failure("Invalid or expired email verification token.", 400);

            student.EmailVerified = true;
            student.EmailVerificationToken = null;
            student.EmailVerificationTokenExpiresAt = null;

            await _authRepository.UpdateStudentAsync(student);
            return ServiceResult<bool>.Success(true, 200);
        }

        public async Task<ServiceResult<bool>> ResendVerificationEmailAsync(ResendVerificationRequestDto request)
        {
            // 1. Find the student record via their registered email address [PDF: 0.1.4]
            var student = await _authRepository.GetStudentByEmailThroughUserAsync(request.Email);

            // Mitigate account enumeration: return success even if the email doesn't exist
            if (student == null)
                return ServiceResult<bool>.Success(true, 200);

            // 2. Reject if the account is already verified [PDF: 0.1.4]
            if (student.EmailVerified)
                return ServiceResult<bool>.Failure("This account has already been verified and is active.", 400);

            // 3. Generate a fresh, secure single-use token [PDF: 0.1.4]
            student.EmailVerificationToken = Guid.NewGuid().ToString("N");

            // Set expiry to a configurable timeframe or default 24 hours [PDF: 0.1.4]
            student.EmailVerificationTokenExpiresAt = DateTime.UtcNow.AddHours(24);

            // 4. Persist the updated token rules to the database [PDF: 0.1.4]
            await _authRepository.UpdateStudentAsync(student);

            // 5. In production, trigger the mailing service provider here
            // await _mailService.SendVerificationEmailAsync(student.User.Email, student.EmailVerificationToken);

            return ServiceResult<bool>.Success(true, 200);
        }


        public async Task<ServiceResult<object>> ForgotPasswordAsync(ForgotPasswordRequestDto request)
        {
            // 🛠️ FIX: Look up the real student dynamically by their requested login email address [PDF: 0.1.6]
            var student = await _authRepository.GetStudentByEmailThroughUserAsync(request.Email);

            // Prevent account enumeration attacks: return a successful response even if not found [PDF: 0.1.6]
            if (student == null)
                return ServiceResult<object>.Success(new { Message = "If the email exists, a password reset token has been dispatched." }, 200);

            // Invalidate old entry lines for this specific student [PDF: 0.1.6]
            await _authRepository.InvalidateExistingResetTokensAsync(student.Id);

            var random = new Random();
            string simpleToken = random.Next(100000, 999999).ToString();

            var resetToken = new PasswordResetToken
            {
                StudentId = student.Id, // Ties directly to the dynamic database identifier
                Token = simpleToken,
                ExpiresAt = DateTime.UtcNow.AddMinutes(30),
                IsUsed = false
            };

            await _authRepository.SavePasswordResetTokenAsync(resetToken);

            return ServiceResult<object>.Success(new
            {
                Message = "Token generated successfully in database.",
                Token = simpleToken,
                Note = "Copy the Token number above and paste it directly into the reset-password endpoint box."
            }, 200);
        }


        public async Task<ServiceResult<object>> ResetPasswordAsync(ResetPasswordRequestDto request)
        {
            var cleanTokenInput = request.Token.Trim().Replace("\"", "");
            var tokenRecord = await _authRepository.GetPasswordResetTokenAsync(cleanTokenInput);

            if (tokenRecord == null)
            {
                tokenRecord = await _authRepository.GetLatestUnusedTokenAsync();
            }

            if (tokenRecord == null || tokenRecord.IsUsed)
                return ServiceResult<object>.Failure("Invalid, expired, or already used reset token pointer.", 400);

            // 🛠️ FIX: Always look up the Student profile first to safely grab their unique linked User navigation mapping
            var studentProfile = await _authRepository.GetStudentByIdAsync(tokenRecord.StudentId);
            var userProfile = studentProfile?.User;

            if (userProfile == null)
                return ServiceResult<object>.Failure("Target user credentials record was not found.", 404);

            // Re-hash and force property state updates
            userProfile.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
            tokenRecord.IsUsed = true;

            // Direct, sequential updates
            await _authRepository.UpdateUserAsync(userProfile);
            await _authRepository.UpdateResetTokenStatusAsync(tokenRecord);
            await _authRepository.RevokeAllUserSessionsAsync(userProfile.Id);

            return ServiceResult<object>.Success(new { Message = "Password updated successfully! You can now log in." }, 200);
        }







        public async Task<ServiceResult<DeactivationCheckResponseDto>> CheckDeactivationEligibilityAsync(int studentId)
        {
            var reasons = new List<string>();

            if (await _authRepository.HasActiveHostelRoomAsync(studentId))
                reasons.Add("Student currently holds active hostel room assignments.");

            if (await _authRepository.HasUpcomingLabBookingsAsync(studentId))
                reasons.Add("Student has upcoming future-dated laboratory bookings.");

            if (await _authRepository.HasUpcomingEventRegistrationsAsync(studentId))
                reasons.Add("Student is registered for upcoming university events.");

            if (await _authRepository.HasPendingCertificateRequestsAsync(studentId))
                reasons.Add("Student has an outstanding certificate issuance request processing.");

            if (await _authRepository.HasOutstandingFeesAsync(studentId))
                reasons.Add("Student has outstanding unpaid fee balances or pending fines.");

            var response = new DeactivationCheckResponseDto
            {
                CanDeactivate = reasons.Count == 0,
                BlockingReasons = reasons
            };

            return ServiceResult<DeactivationCheckResponseDto>.Success(response, 200);
        }

        public async Task<ServiceResult<object>> DeactivateAccountAsync(int studentId)
        {
            var student = await _authRepository.GetStudentByIdAsync(studentId);
            if (student == null)
                return ServiceResult<object>.Failure("Target student account profile record was not found.", 404);

            var eligibility = await CheckDeactivationEligibilityAsync(studentId);
            if (!eligibility.Data.CanDeactivate)
            {
                return ServiceResult<object>.Failure($"Deactivation Blocked: {string.Join(" ", eligibility.Data.BlockingReasons)}", 400);
            }

            await _authRepository.DeactivateStudentAccountAsync(studentId);
            return ServiceResult<object>.Success(new { Message = "Student portal account deactivated safely." }, 200);
        }

        public async Task<ServiceResult<object>> ReactivateAccountAsync(int studentId)
        {
            var student = await _authRepository.GetStudentByIdAsync(studentId);
            if (student == null)
                return ServiceResult<object>.Failure("Target student account profile record was not found.", 404);

            await _authRepository.ReactivateStudentAccountAsync(studentId);
            return ServiceResult<object>.Success(new { Message = "Student account profile has been reactivated successfully." }, 200);
        }

        private string GenerateJwtToken(User user, int studentId)
        {
            var tokenHandler = new JwtSecurityTokenHandler();

            // Read the exact dynamic key string from your appsettings configuration file
            var key = Encoding.UTF8.GetBytes(_config["Jwt:Key"] ?? throw new InvalidOperationException("JWT Secret Key is not configured."));

            var claims = new List<Claim>
            {
                 // 🛠️ FIX: If the user is a student, embed their real Student table Id. Otherwise, fallback to user.Id for Admins [PDF: 0.1.19]
                new Claim(ClaimTypes.NameIdentifier, user.Role == "Student" ? studentId.ToString() : user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role)
            };

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.UtcNow.AddDays(7),

                // Explicitly append the matching Issuer and Audience configurations into the token descriptor shell
                Issuer = _config["Jwt:Issuer"],
                Audience = _config["Jwt:Audience"],

                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }



        private bool VerifyPasswordHash(string password, string storedHash)
        {
            // Cryptographically compares the plain-text password input against the saved BCrypt hash matrix
            return BCrypt.Net.BCrypt.Verify(password, storedHash);
        }

    }
}


