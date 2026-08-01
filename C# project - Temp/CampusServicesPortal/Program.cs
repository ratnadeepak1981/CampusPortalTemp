
using CampusServicesPortal.Data;
using CampusServicesPortal.Services.Implementations;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace CampusServicesPortal
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.

            builder.Services.AddControllers();
            // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();

            builder.Services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(builder.Configuration.GetConnectionString("CampusServicesPortalConnection")));

            // Add these lines to map your Module 1 Interfaces to their Implementation classes
            builder.Services.AddScoped<CampusServicesPortal.Repositories.Interfaces.IStudentRepository, CampusServicesPortal.Repositories.Implementations.StudentRepository>();
            builder.Services.AddScoped<CampusServicesPortal.Services.Interfaces.IStudentService, CampusServicesPortal.Services.Implementations.StudentService>();

            // Add these Dependency Injection registrations inside Program.cs
            builder.Services.AddScoped<CampusServicesPortal.Repositories.Interfaces.ILabRepository, CampusServicesPortal.Repositories.LabRepository>();
            builder.Services.AddScoped<CampusServicesPortal.Services.Interfaces.ILabService, CampusServicesPortal.Services.LabService>();

            // Add these Dependency Injection registrations inside Program.cs
            builder.Services.AddScoped<CampusServicesPortal.Repositories.Interfaces.IEventRepository, CampusServicesPortal.Repositories.Implementations.EventRepository>();
            builder.Services.AddScoped<CampusServicesPortal.Services.Interfaces.IEventService, CampusServicesPortal.Services.Implementations.EventService>();

            builder.Services.AddScoped<CampusServicesPortal.Repositories.Interfaces.IHostelRepository, CampusServicesPortal.Repositories.Implementations.HostelRepository>();
            builder.Services.AddScoped<CampusServicesPortal.Services.Interfaces.IHostelService, CampusServicesPortal.Services.Implementations.HostelService>();

            builder.Services.AddScoped<CampusServicesPortal.Repositories.Interfaces.IBillingRepository, CampusServicesPortal.Repositories.Implementations.BillingRepository>();
            builder.Services.AddScoped<CampusServicesPortal.Services.Interfaces.IBillingService, CampusServicesPortal.Services.Implementations.BillingService>();


            builder.Services.AddHostedService<BookingExpiryWorker>();



            // 1. Add Authentication Services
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
                    ValidIssuer = "CampusServicesPortal", // Change to match your JWT service configuration issuer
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

            app.UseAuthorization();


            app.MapControllers();

            app.Run();
        }
    }
}
