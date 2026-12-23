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

            // Add services to the container.
            builder.Services.AddControllers();
            builder.Services.AddSingleton<
            AdminRequestSignatureValidator>();

            builder.Services.AddSingleton<
                AdminRequestReplayProtection>();



            builder.Services.AddCors(options =>
{
    options.AddPolicy("SmartMallFrontend", policy =>
    {
        policy.WithOrigins(
            "http://localhost:5173",
            "http://10.155.106.1:5173"
        )
        .AllowAnyHeader()
        .AllowAnyMethod();
    });
});


            // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
            builder.Services.AddOpenApi();

            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();

            // Updated DbContext with Automatic Retries for transient network failures
            builder.Services.AddDbContext<SmartMall.API.Data.AppDbContext>(options =>
                options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"),
                    npgsqlOptionsAction: sqlOptions =>
                    {
                        sqlOptions.EnableRetryOnFailure(
                            maxRetryCount: 5,
                            maxRetryDelay: TimeSpan.FromSeconds(10),
                            errorCodesToAdd: null);
                    }));
            builder.Services.AddScoped<SearchService>();
            builder.Services.AddScoped<ParkingService>();
            builder.Services.AddHttpClient();
            builder.Services.AddHttpClient<AnprService>(client =>
            {
                var anprUrl = builder.Configuration["ANPRService:BaseUrl"];

                client.BaseAddress = new Uri(
                    anprUrl!.TrimEnd('/') + "/"
                );

                client.Timeout = TimeSpan.FromSeconds(70);
            });
            var app = builder.Build();

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
            }

            if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
            app.UseCors("SmartMallFrontend");

            app.UseMiddleware<AdminRequestAuthenticationMiddleware>();

            app.UseAuthorization();
            app.MapControllers();

            app.MapGet("/api/health", () =>
            {
                return Results.Ok(new { status = "SmartMall API is running" });
            });

            app.Run();
        }
    }
}