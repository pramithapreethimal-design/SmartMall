
using Microsoft.EntityFrameworkCore;
using SmartMall.API.Security;
using SmartMall.API.Services;

namespace SmartMall.API
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // ==========================================
            // 1. Controllers
            // ==========================================

            builder.Services.AddControllers();

            // ==========================================
            // 2. Security Services
            // ==========================================

            builder.Services.AddSingleton<
                AdminRequestSignatureValidator>();

            builder.Services.AddSingleton<
                AdminRequestReplayProtection>();

            // ==========================================
            // 3. CORS Configuration
            // ==========================================

            builder.Services.AddCors(options =>
            {
                options.AddPolicy("SmartMallFrontend", policy =>
                {
                    policy.WithOrigins(
                        "http://localhost:5173",
                        "http://10.110.70.1:5173"
                    )
                    .AllowAnyHeader()
                    .AllowAnyMethod();
                });
            });

            // ==========================================
            // 4. Swagger / OpenAPI
            // ==========================================

            builder.Services.AddOpenApi();

            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();

            // ==========================================
            // 5. Database Configuration
            // ==========================================

            builder.Services.AddDbContext<
                SmartMall.API.Data.AppDbContext>(options =>
                {
                    options.UseNpgsql(
                        builder.Configuration.GetConnectionString(
                            "DefaultConnection"
                        ),
                        npgsqlOptions =>
                        {
                            npgsqlOptions.EnableRetryOnFailure(
                                maxRetryCount: 5,
                                maxRetryDelay: TimeSpan.FromSeconds(10),
                                errorCodesToAdd: null
                            );
                        }
                    );
                });

            // ==========================================
            // 6. Application Services
            // ==========================================

            builder.Services.AddScoped<SearchService>();
            builder.Services.AddScoped<ParkingService>();

            // ==========================================
            // 7. HTTP Client - AI Agentic RAG
            // ==========================================

            builder.Services.AddHttpClient();

            // ==========================================
            // 8. HTTP Client - ANPR Service
            // ==========================================

            builder.Services.AddHttpClient<AnprService>(client =>
            {
                var anprUrl =
                    builder.Configuration["ANPRService:BaseUrl"];

                if (string.IsNullOrWhiteSpace(anprUrl))
                {
                    throw new InvalidOperationException(
                        "ANPRService:BaseUrl is not configured."
                    );
                }

                client.BaseAddress = new Uri(
                    anprUrl.TrimEnd('/') + "/"
                );

                client.Timeout = TimeSpan.FromSeconds(70);
            });

            // ==========================================
            // 9. Build Application
            // ==========================================

            var app = builder.Build();

            // ==========================================
            // 10. Swagger
            // ==========================================

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();

                app.MapOpenApi();
            }

            // ==========================================
            // 11. HTTPS Configuration
            // ==========================================

            if (!app.Environment.IsDevelopment())
            {
                app.UseHttpsRedirection();
            }

            // ==========================================
            // 12. CORS Middleware
            // ==========================================

            app.UseCors("SmartMallFrontend");

            // ==========================================
            // 13. Authentication / Security Middleware
            // ==========================================

            app.UseMiddleware<
                AdminRequestAuthenticationMiddleware>();

            app.UseAuthorization();

            // ==========================================
            // 14. Map Controllers
            // ==========================================

            app.MapControllers();

            // ==========================================
            // 15. Health Check
            // ==========================================

            app.MapGet("/api/health", () =>
            {
                return Results.Ok(new
                {
                    status = "SmartMall API is running"
                });
            });

            // ==========================================
            // 16. Run Application
            // ==========================================

            app.Run();
        }
    }
}
