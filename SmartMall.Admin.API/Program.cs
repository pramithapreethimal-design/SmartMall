
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using SmartMall.Admin.API.Authorization;
using SmartMall.Admin.API.Data;
using SmartMall.Admin.API.Models;
using System.Text;
using SmartMall.Admin.API.Security;

namespace SmartMall.Admin.API
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // ==========================================
            // 1. DATABASE CONNECTION
            // ==========================================

            var adminConnection =
                builder.Configuration.GetConnectionString("AdminConnection")
                ?? throw new InvalidOperationException(
                    "AdminConnection is missing.");

            builder.Services.AddDbContext<AdminDbContext>(options =>
                options.UseNpgsql(adminConnection));


            // ==========================================
            // 2. ASP.NET CORE IDENTITY
            // ==========================================

            builder.Services
                .AddIdentity<ApplicationUser, IdentityRole>()
                .AddEntityFrameworkStores<AdminDbContext>()
                .AddDefaultTokenProviders();


            // ==========================================
            // 3. JWT AUTHENTICATION
            // ==========================================

            var jwtSettings = builder.Configuration.GetSection("Jwt");

            var secretKey = jwtSettings["SecretKey"]
                ?? throw new InvalidOperationException(
                    "JWT SecretKey is not configured.");

            var issuer = jwtSettings["Issuer"]
                ?? throw new InvalidOperationException(
                    "JWT Issuer is not configured.");

            var audience = jwtSettings["Audience"]
                ?? throw new InvalidOperationException(
                    "JWT Audience is not configured.");

            var expiryMinutes = jwtSettings.GetValue<int>("ExpiryMinutes");

            if (Encoding.UTF8.GetByteCount(secretKey) < 32)
            {
                throw new InvalidOperationException(
                    "JWT SecretKey must contain at least 32 bytes.");
            }

            if (expiryMinutes <= 0)
            {
                throw new InvalidOperationException(
                    "JWT ExpiryMinutes must be greater than zero.");
            }

            var key = Encoding.UTF8.GetBytes(secretKey);

            builder.Services
                .AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme =
                        JwtBearerDefaults.AuthenticationScheme;

                    options.DefaultChallengeScheme =
                        JwtBearerDefaults.AuthenticationScheme;
                })

.AddJwtBearer(options =>
{
    options.TokenValidationParameters =
        new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            ValidIssuer = issuer,
            ValidAudience = audience,

            IssuerSigningKey =
                new SymmetricSecurityKey(key),

            ClockSkew = TimeSpan.FromSeconds(30)
        };

    options.Events = new JwtBearerEvents
    {
        OnAuthenticationFailed = context =>
        {
            var logger = context.HttpContext.RequestServices
                .GetRequiredService<ILogger<Program>>();

            logger.LogError(
                context.Exception,
                "JWT authentication failed.");

            return Task.CompletedTask;
        },

        OnChallenge = context =>
        {
            var logger = context.HttpContext.RequestServices
                .GetRequiredService<ILogger<Program>>();

            logger.LogWarning(
                "JWT challenge: {Error}. {Description}",
                context.Error,
                context.ErrorDescription);

            return Task.CompletedTask;
        }
    };
});

            // ==========================================
            // 4. AUTHORIZATION
            // ==========================================

            // Permission-based authorization
            builder.Services.AddAuthorization();

            builder.Services.AddSingleton<
                IAuthorizationPolicyProvider,
                PermissionPolicyProvider>();

            builder.Services.AddSingleton<
                IAuthorizationHandler,
                PermissionAuthorizationHandler>();


            // ==========================================
            // 5. CONTROLLERS AND API DOCUMENTATION
            // ==========================================


            builder.Services.AddCors(options =>
            {
                options.AddPolicy("SmartMallAdminFrontend", policy =>
                {
                    policy.WithOrigins(
                         "http://localhost:5173",
                         "http://localhost:5174"
                         )
                          .AllowAnyHeader()
                          .AllowAnyMethod();
                });
            });


            builder.Services.AddControllers();
            builder.Services.AddTransient<AdminRequestSigningHandler>();

            builder.Services.AddHttpClient("MainApi", client =>
            {
                var baseUrl = builder.Configuration["MainApi:BaseUrl"]
                    ?? throw new InvalidOperationException(
                        "MainApi:BaseUrl is missing.");

                client.BaseAddress = new Uri(baseUrl);
                client.Timeout = TimeSpan.FromSeconds(30);
            })
            .AddHttpMessageHandler<AdminRequestSigningHandler>();
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen(options =>
            {
                options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "Enter your JWT access token."
                });

                options.AddSecurityRequirement(document =>
                    new OpenApiSecurityRequirement
                    {
                        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
                    });
            });


            // ==========================================
            // 6. BUILD APPLICATION
            // ==========================================

            var app = builder.Build();


            // ==========================================
            // 7. DATABASE INITIALIZATION / SEEDING
            // ==========================================

            using (var scope = app.Services.CreateScope())
            {
                var services = scope.ServiceProvider;

                var roleManager = services
                    .GetRequiredService<RoleManager<IdentityRole>>();

                var dbContext = services
                    .GetRequiredService<AdminDbContext>();

                await RoleSeeder.SeedRolesAsync(roleManager);

                await PermissionSeeder.SeedPermissionsAsync(dbContext);

                await RolePermissionSeeder.SeedRolePermissionsAsync(
                    dbContext,
                    roleManager);

                var userManager = services
                    .GetRequiredService<UserManager<ApplicationUser>>();

                await AdminUserSeeder.SeedOwnerAsync(
                    userManager,
                    services.GetRequiredService<IConfiguration>());
            }


            // ==========================================
            // 8. DEVELOPMENT API DOCUMENTATION
            // ==========================================

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }


            // ==========================================
            // 9. HTTP REQUEST PIPELINE
            // ==========================================

            app.UseHttpsRedirection();
            app.UseCors("SmartMallAdminFrontend");

            app.UseAuthentication();

            app.UseAuthorization();

            app.MapControllers();


            // ==========================================
            // 10. RUN APPLICATION
            // ==========================================

            await app.RunAsync();
        }
    }
}
