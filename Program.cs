
using CampusServicesPortal.Data;
using Microsoft.EntityFrameworkCore;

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
