using CampusServicesPortal.DTOs.Requests.Auth;
using CampusServicesPortal.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

namespace CampusServicesPortal.Controllers
{
    [ApiController]
    [Route("api/students")]
    public class StudentsController : BaseApiController // Inherits your automatic mapping logic base
    {
        private readonly IStudentService _studentService;

        public StudentsController(IStudentService studentService)
        {
            _studentService = studentService;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterStudentRequestDto request)
        {
            var result = await _studentService.RegisterStudentAsync(request);

            // Automatically packs ServiceResult straight into your uniform ApiResponse envelope
            return ProcessServiceResult(result, "Student profile registration completed successfully.");
        }
    }
}
