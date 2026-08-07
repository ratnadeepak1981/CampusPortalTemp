using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CampusServicesPortal.DTOs.Requests.Billing;
using CampusServicesPortal.DTOs.Responses.Billing;
using CampusServicesPortal.Models;
using CampusServicesPortal.Repositories.Interfaces;
using CampusServicesPortal.Services.Interfaces;
using CampusServicesPortal.Wrappers;

namespace CampusServicesPortal.Services.Implementations
{
    public class BillingService : IBillingService
    {
        private readonly IBillingRepository _billingRepository;

        public BillingService(IBillingRepository billingRepository)
        {
            _billingRepository = billingRepository;
        }

        public async Task<ServiceResult<object>> AssignFeeAsync(AssignFeeDto request)
        {
            // Check for duplicates before creating any fee records [PDF: 0.1.15]
            if (request.StudentId.HasValue)
            {
                bool isDuplicate = await _billingRepository.HasDuplicateUnpaidFeeAsync(request.StudentId.Value, request.FeeTypeId, request.BillingPeriod);
                if (isDuplicate)
                    return ServiceResult<object>.Failure("Duplicate Blocked. This student already has an outstanding unpaid fee of this exact type and billing period.", 400);

                var payment = new FeePayment
                {
                    StudentId = request.StudentId.Value,
                    FeeTypeId = request.FeeTypeId,
                    Amount = request.Amount,
                    BillingPeriod = request.BillingPeriod,
                    Description = request.Description,
                    Status = "Outstanding"
                };

                await _billingRepository.AddFeePaymentAsync(payment);
                await _billingRepository.SaveChangesAsync();
                return ServiceResult<object>.Success(new { Message = "Individual university fee successfully assigned." }, 201);
            }

            if (request.FacultyId.HasValue)
            {
                var students = await _billingRepository.GetStudentsByFacultyIdAsync(request.FacultyId.Value);
                var bulkInvoices = new List<FeePayment>();

                foreach (var student in students)
                {
                    // Business Rule #15: Bulk assignment must not create duplicate unpaid fee items [PDF: 0.1.15]
                    bool isDuplicate = await _billingRepository.HasDuplicateUnpaidFeeAsync(student.Id, request.FeeTypeId, request.BillingPeriod);
                    if (!isDuplicate)
                    {
                        bulkInvoices.Add(new FeePayment
                        {
                            StudentId = student.Id,
                            FeeTypeId = request.FeeTypeId,
                            Amount = request.Amount,
                            BillingPeriod = request.BillingPeriod,
                            Description = request.Description,
                            Status = "Outstanding"
                        });
                    }
                }

                if (bulkInvoices.Any())
                {
                    await _billingRepository.AddFeePaymentsBulkAsync(bulkInvoices);
                    await _billingRepository.SaveChangesAsync();
                }

                return ServiceResult<object>.Success(new { Message = $"Bulk generation run complete. Allocated {bulkInvoices.Count} non-duplicate records." }, 201);
            }

            return ServiceResult<object>.Failure("Invalid target profiles. Specify a valid StudentId or FacultyId parameter.", 400);
        }


        public async Task<ServiceResult<object>> IssueLabFineAsync(GenerateLabFineDto request)
        {
            // Pre-seeded identifier index mapping for Lab Fines in your catalog [PDF: 0.1.16]
            int labFineTypeId = 4;

            var fineRecord = new FeePayment
            {
                StudentId = request.StudentId,
                FeeTypeId = labFineTypeId,
                Amount = request.Amount,
                BillingPeriod = "2026/2027 - Sem 1", // Standard system fallback string setting
                Description = $"[Laboratory Sanction] {request.Reason}",
                Status = "Outstanding"
            };

            await _billingRepository.AddFeePaymentAsync(fineRecord);
            await _billingRepository.SaveChangesAsync();

            return ServiceResult<object>.Success(new { Message = "Laboratory regulatory fine issued and logged successfully." }, 201);
        }


        public async Task<ServiceResult<FeePaymentResponseDto>> ProcessPaymentAsync(int paymentId, int studentId)
        {
            var fee = await _billingRepository.GetFeePaymentByIdAsync(paymentId);
            if (fee == null)
                return ServiceResult<FeePaymentResponseDto>.Failure("Target invoice billing statement was not found.", 404);

            if (fee.StudentId != studentId)
                return ServiceResult<FeePaymentResponseDto>.Failure("Access Denied. Identity footprint context mismatches resource ownership.", 403);

            // Consolidated rule: Prevent duplicate settlements on clear funds [PDF: 0.1.14]
            if (fee.Status == "Paid")
                return ServiceResult<FeePaymentResponseDto>.Failure("This financial invoice line item is already paid and cleared.", 400);

            // Execute mock payment processing checkout simulation block [PDF: 0.1.14]
            fee.Status = "Paid";
            fee.PaidAt = DateTime.UtcNow;

            await _billingRepository.SaveChangesAsync();
            return ServiceResult<FeePaymentResponseDto>.Success(MapToResponseDto(fee), 200);
        }

        public async Task<ServiceResult<IEnumerable<FeePaymentResponseDto>>> GetStudentLedgerAsync(int studentId)
        {
            var fees = await _billingRepository.GetOutstandingFeesByStudentIdAsync(studentId);
            var response = fees.Select(MapToResponseDto);
            return ServiceResult<IEnumerable<FeePaymentResponseDto>>.Success(response, 200);
        }

        private static FeePaymentResponseDto MapToResponseDto(FeePayment fee)
        {
            return new FeePaymentResponseDto
            {
                Id = fee.Id,
                StudentId = fee.StudentId,
                FeeTypeName = fee.FeeType?.Name ?? "Academic Fee Allocation",
                Amount = fee.Amount,
                BillingPeriod = fee.BillingPeriod,
                Description = fee.Description,
                Status = fee.Status,
                PaidAt = fee.PaidAt
            };
        }
    }
}
