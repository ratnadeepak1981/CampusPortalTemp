using CampusServicesPortal.Data;
using CampusServicesPortal.Repositories;
using CampusServicesPortal.Repositories.Implementations;
using CampusServicesPortal.Repositories.Interfaces;
using CampusServicesPortal.Services;
using CampusServicesPortal.Services.Implementations;
using CampusServicesPortal.Services.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;

namespace CampusServicesPortal
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Temporary hash generator tool:
            var testHash = BCrypt.Net.BCrypt.HashPassword("Password123!");
            Console.WriteLine($"YOUR_GENERATED_HASH_IS: {testHash}");

            // Add services to the container.
            builder.Services.AddControllers();
            builder.Services.AddEndpointsApiExplorer();

            // 🛠️ Configured: Rich Swagger UI with active Bearer Token Security Locking [PDF: 0.1.20]
            builder.Services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo { Title = "Campus Services Portal API", Version = "v1" });

                c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Description = "JWT Authorization header using the Bearer scheme. Example: \"Bearer {token}\"",
                    Name = "Authorization",
                    In = ParameterLocation.Header,
                    Type = SecuritySchemeType.ApiKey,
                    Scheme = "Bearer"
                });

                c.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference
                            {
                                Type = ReferenceType.SecurityScheme,
                                Id = "Bearer"
                            }
                        },
                        Array.Empty<string>()
                    }
                });
            });

            builder.Services.AddDbContext<AppDbContext>(options =>
                options.UseSqlServer(builder.Configuration.GetConnectionString("CampusServicesPortalConnection")));

            // Core Identity Service & Repository Registrations
            builder.Services.AddScoped<IAuthRepository, AuthRepository>();
            builder.Services.AddScoped<IAuthService, AuthService>();

            // Module 1: Student Records Registrations
            builder.Services.AddScoped<IStudentRepository, StudentRepository>();
            builder.Services.AddScoped<IStudentService, StudentService>();

            // Module 2: Hostel Management Registrations [PDF: 0.1.6]
            builder.Services.AddScoped<IHostelRepository, HostelRepository>();
            builder.Services.AddScoped<IHostelService, HostelService>();

            // Module 3: Lab Reservations Registrations [PDF: 0.1.8]
            builder.Services.AddScoped<ILabRepository, LabRepository>();
            builder.Services.AddScoped<ILabService, LabService>();

            // Module 4: Event Scheduling Registrations [PDF: 0.1.9]
            builder.Services.AddScoped<IEventRepository, EventRepository>();
            builder.Services.AddScoped<IEventService, EventService>();

            // Module 7: Fees and Collections Billing Registrations [PDF: 0.1.14]
            builder.Services.AddScoped<IBillingRepository, BillingRepository>();
            builder.Services.AddScoped<IBillingService, BillingService>();

            // Module 3 & 4 Hold Sweeper Daemon Worker [PDF: 0.1.12, 0.1.19]
            builder.Services.AddHostedService<BookingExpiryWorker>();

            // Configure Token Verification Parameters [PDF: 0.1.2, 0.1.18]
            builder.Services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = "CampusServicesPortal",
                    ValidAudience = "CampusServicesPortalStudents",
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("YourSuperSecretKeyWithAtLeast32CharactersHere!"))
                };
            });

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();

            // 🛠️ Fixed Order: UseAuthentication MUST be configured ahead of UseAuthorization middleware
            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllers();

            app.Run();
        }
    }
}
