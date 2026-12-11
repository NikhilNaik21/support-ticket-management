using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using TicketSystem.Data;
using TicketSystem.DTOs.Common;
using TicketSystem.Interfaces;
using TicketSystem.Middleware;
using TicketSystem.Services;

var builder = WebApplication.CreateBuilder(args);
var services = builder.Services;

// JWT secret must be set (appsettings.Development.json, user-secrets or env var Jwt__Key)
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrEmpty(jwtKey) || jwtKey.Length < 32)
{
    throw new Exception("Jwt:Key is missing or shorter than 32 characters (see README).");
}
var key = Encoding.UTF8.GetBytes(jwtKey);

// Controllers
// Enums are sent/received as text only ("Open", "Closed" ...); numbers such as 7 are rejected with 400.
services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(
        new JsonStringEnumConverter(allowIntegerValues: false)))
     .AddJsonOptions(o => o.AllowInputFormatterExceptionMessages = false)
    .ConfigureApiBehaviorOptions(options =>
    {
        // Validation errors use the same ErrorResponse shape as every other error
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState
                .Where(entry => entry.Value!.Errors.Count > 0)
                .ToDictionary(
                    entry => entry.Key,
                    entry => entry.Value!.Errors
                        .Select(e => string.IsNullOrEmpty(e.ErrorMessage) ? "Invalid value." : e.ErrorMessage)
                        .ToArray());

            return new BadRequestObjectResult(new ErrorResponse
            {
                Status = StatusCodes.Status400BadRequest,
                Message = "One or more validation errors occurred.",
                Errors = errors,
                TraceId = context.HttpContext.TraceIdentifier
            });
        };
    });

// Database
var connectionStr = builder.Configuration.GetConnectionString("DefaultConnection");
services.AddDbContext<AppDbContext>(option => option.UseSqlServer(connectionStr));

// Dependency injection
// Scoped    = one instance per HTTP request (needed because the services use the DbContext)
// Singleton = one instance for the whole app (TokenService has no per-request data)
services.AddScoped<IAuthService, AuthService>();
services.AddScoped<ITicketService, TicketService>();
services.AddSingleton<ITokenService, TokenService>();

// JWT authentication
services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(x =>
    {
        x.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(key),
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = true
        };

        // 401 and 403 return the same JSON error shape as every other error
        x.Events = new JwtBearerEvents
        {
            // No token, or an invalid/expired token
            OnChallenge = async context =>
            {
                context.HandleResponse(); // skip the default empty 401 response
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new ErrorResponse
                {
                    Status = StatusCodes.Status401Unauthorized,
                    Message = "You must be logged in.",
                    TraceId = context.HttpContext.TraceIdentifier
                });
            },

            // Valid token, but the wrong role (for example a User calling an Admin endpoint)
            OnForbidden = async context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(new ErrorResponse
                {
                    Status = StatusCodes.Status403Forbidden,
                    Message = "You do not have permission to do this.",
                    TraceId = context.HttpContext.TraceIdentifier
                });
            }
        };
    });

// CORS: allow the React app
var frontendUrl = builder.Configuration["FrontendUrl"] ?? "http://localhost:5173";
services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy.WithOrigins(frontendUrl).AllowAnyHeader().AllowAnyMethod();
    });
});

// Swagger (with an "Authorize" button for the JWT token)
services.AddEndpointsApiExplorer();
services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// Create/migrate the database and add the Admin user if no Admin exists
await DbSeeder.InitializeAsync(app.Services);

// Middleware (order matters)
app.UseMiddleware<RequestLoggingMiddleware>();     // logs method, path, status, time
app.UseMiddleware<ExceptionHandlingMiddleware>();  // turns exceptions into JSON errors

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

// Lets the test project start the app with WebApplicationFactory<Program>
public partial class Program { }