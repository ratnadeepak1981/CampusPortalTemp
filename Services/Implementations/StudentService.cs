using CampusServicesPortal.DTOs.Requests.Auth;
using CampusServicesPortal.DTOs.Responses.Auth;
using CampusServicesPortal.Repositories.Interfaces;
using CampusServicesPortal.Services.Interfaces;
using CampusServicesPortal.Wrappers;
using System;
using System.Threading.Tasks;

namespace CampusServicesPortal.Services.Implementations
{
    public class StudentService : IStudentService
    {
        private readonly IStudentRepository _studentRepository;

        public StudentService(IStudentRepository studentRepository)
        {
            _studentRepository = studentRepository;
        }

        public async Task<ServiceResult<StudentProfileResponseDto>> RegisterStudentAsync(RegisterStudentRequestDto request)
        {
            // 1. Gate check: Verify if index number exists in the pre-approved university registrar file
            var masterRecord = await _studentRepository.GetMasterRecordAsync(request.IndexNumber);
            if (masterRecord == null)
            {
                return ServiceResult<StudentProfileResponseDto>.Failure("Registration rejected: Index number is not found in the university master list.", 400);
            }

            // 2. Duplication check: Verify if an account has already claimed this index number
            bool isIndexTaken = await _studentRepository.IsIndexRegisteredAsync(request.IndexNumber);
            if (isIndexTaken)
            {
                return ServiceResult<StudentProfileResponseDto>.Failure("Registration rejected: An account has already been registered with this index number.", 409);
            }

            // 3. Email check: Enforce parameters uniqueness across data records
            bool isEmailTaken = await _studentRepository.IsEmailRegisteredAsync(request.Email);
            if (isEmailTaken)
            {
                return ServiceResult<StudentProfileResponseDto>.Failure("Registration rejected: Email address is already in use.", 409);
            }

            // 4. Secure Hashing: Generate cryptographically safe salted password hash
            string securePasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);

            // 5. MANUAL MAPPING: Instantiate structural database fields exactly matching your schema
            var newStudent = new CampusServicesPortal.Models.Student
            {
                IndexNumber = masterRecord.IndexNumber,
                FullName = masterRecord.FullName, // Pulls authoritative trusted name from university master list
                ContactDetails = request.ContactDetails,
                EmailVerified = false, // Remains false until out-of-band token confirmation occurs
                FacultyId = request.FacultyId,
                EmailVerificationToken = Guid.NewGuid().ToString(),
                EmailVerificationTokenExpiresAt = DateTime.UtcNow.AddHours(24),
                DeactivatedAt = null,

                // Construct the related 1-to-1 security User profile anchor line block
                User = new CampusServicesPortal.Models.User
                {
                    Email = request.Email,
                    PasswordHash = securePasswordHash,
                    Role = "Student",
                    //EmailVerified = false, // Syncs with the credential tables constraints perfectly
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                }

            };

            await _studentRepository.AddStudentAsync(newStudent);
            await _studentRepository.SaveChangesAsync();

            // 6. MANUAL MAPPING: Copy over line-by-line out to the Response DTO
            var profileResponse = new StudentProfileResponseDto
            {
                Id = newStudent.Id,
                IndexNumber = newStudent.IndexNumber,
                Name = newStudent.FullName,
                Email = request.Email,
                ContactDetails = newStudent.ContactDetails,
                EmailVerified = newStudent.EmailVerified,
                IsActive = true,
                FacultyName = "Assigned Profile"
            };

            return ServiceResult<StudentProfileResponseDto>.Success(profileResponse, 201);
        }
    }
}

