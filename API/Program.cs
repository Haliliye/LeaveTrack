using System.Reflection;
using System.Text;
using FluentValidation;
using LeaveTrack.API.Middleware;
using LeaveTrack.Application.Common.Behaviors;
using LeaveTrack.Application.Common.Interfaces;
using LeaveTrack.Domain.Employees;
using LeaveTrack.Domain.LeaveRequests;
using LeaveTrack.Infrastructure.Auth;
using LeaveTrack.Infrastructure.Persistence;
using LeaveTrack.Infrastructure.Persistence.Repositories;
using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;

var builder = WebApplication.CreateBuilder(args);

// ---- MongoDB class maps ----
// The domain model (LeaveRequest, Employee) uses private setters and factory
// methods on purpose — persistence should never force the domain to expose
// mutation surface it doesn't need. These class maps tell the Mongo driver
// how to (de)serialize them without adding public setters.
RegisterMongoClassMaps();

// ---- Infrastructure: MongoDB ----
var mongoConnectionString = builder.Configuration.GetConnectionString("MongoDb")
    ?? "mongodb://localhost:27017";
builder.Services.AddSingleton<IMongoClient>(new MongoClient(mongoConnectionString));
builder.Services.AddSingleton(sp =>
    new MongoDbContext(sp.GetRequiredService<IMongoClient>(), builder.Configuration["MongoDb:DatabaseName"] ?? "leavetrack"));

builder.Services.AddScoped<ILeaveRequestRepository, LeaveRequestRepository>();
builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();
builder.Services.AddScoped<IPendingApprovalsReadStore, PendingApprovalsReadStore>();
builder.Services.AddScoped<IAuditLogReadStore, AuditLogReadStore>();
builder.Services.AddScoped<INotificationsReadStore, NotificationsReadStore>();

// ---- Infrastructure: Auth ----
builder.Services.AddSingleton<IPasswordHasher, PasswordHasherAdapter>();
builder.Services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();

// ---- Application: MediatR + FluentValidation ----
var applicationAssembly = Assembly.Load("LeaveTrack.Application");
var infrastructureAssembly = Assembly.Load("LeaveTrack.Infrastructure");

builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(applicationAssembly);
    cfg.RegisterServicesFromAssembly(infrastructureAssembly); // event handlers live here
});
builder.Services.AddValidatorsFromAssembly(applicationAssembly);
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

// ---- API: JWT authentication ----
// Login (Application/Auth/Commands/Login) issues the token; everywhere else
// just validates it. Roles and identity come from claims baked into the
// token at login — no endpoint here trusts a client-supplied user id.
var jwtSection = builder.Configuration.GetSection("Jwt");
var jwtSecret = jwtSection["Secret"];
if (string.IsNullOrWhiteSpace(jwtSecret))
{
    throw new InvalidOperationException(
        "Jwt:Secret is not configured. appsettings.json intentionally ships with an " +
        "empty value so a real secret never ends up in source control. Set one via " +
        "user secrets (from the API/ folder): " +
        "dotnet user-secrets set \"Jwt:Secret\" \"<a long random string>\" " +
        "— or via the Jwt__Secret environment variable in non-dev environments.");
}

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSection["Issuer"],
            ValidAudience = jwtSection["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });
builder.Services.AddAuthorization();

// ---- Rate limiting ----
// Login is the obvious brute-force target — a fixed window per client IP
// keeps guessing attempts slow without needing an external service for
// a project this size. (Built into ASP.NET Core since .NET 7, no extra package.)
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("login", limiterOptions =>
    {
        limiterOptions.PermitLimit = 5;
        limiterOptions.Window = TimeSpan.FromMinutes(1);
        limiterOptions.QueueLimit = 0;
    });
});

// ---- Health check ----
// A minimal liveness probe — doesn't check MongoDB connectivity itself
// (that's a reasonable next step, but a broken DB shouldn't necessarily
// make the process report "unhealthy" and get killed/restarted by an
// orchestrator, since MongoDB itself can recover independently).
builder.Services.AddHealthChecks();

// ---- API ----
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    // Adds the "Authorize" button in Swagger UI so a bearer token can be
    // attached to try-it-out requests against protected endpoints.
    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Paste the token returned by /api/auth/login (no 'Bearer ' prefix needed)."
    });
    options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins(builder.Configuration["FrontendUrl"] ?? "http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod());
});

var app = builder.Build();

// Idempotent — safe on every restart. Wrapped in try/catch because if
// test data already has duplicate emails from before this index existed,
// CreateOneAsync throws; we log and continue rather than block startup,
// since a stale demo database shouldn't brick the whole app.
using (var scope = app.Services.CreateScope())
{
    var mongoContext = scope.ServiceProvider.GetRequiredService<MongoDbContext>();
    var startupLogger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        await mongoContext.EnsureIndexesAsync();
    }
    catch (Exception ex)
    {
        startupLogger.LogWarning(ex,
            "Could not create one or more MongoDB indexes at startup (existing data may violate " +
            "a new constraint, e.g. duplicate employee emails). The app will still start.");
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseHttpsRedirection();
app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

static void RegisterMongoClassMaps()
{
    // Storing Guid as a plain string (rather than BinData/Standard/Legacy)
    // sidesteps GUID representation ambiguity in the MongoDB C# driver
    // entirely — the value looks the same whether written by the driver
    // or inspected by hand in Compass, and comparisons can't silently
    // mismatch on byte order the way binary representations can.
    // Same reasoning as the Guid fix above: without an explicit
    // serializer, the driver falls back to representing DateOnly as a
    // nested BSON document (its internal fields), which round-trips
    // correctly through the driver itself but produces garbage when the
    // API tries to serialize it back out to JSON for the frontend.
    // Storing it as a plain "yyyy-MM-dd" string sidesteps that entirely.
    BsonSerializer.RegisterSerializer(new DateOnlyStringSerializer());
    BsonSerializer.RegisterSerializer(new GuidSerializer(BsonType.String));

    var pack = new ConventionPack { new CamelCaseElementNameConvention() };
    ConventionRegistry.Register("LeaveTrackConventions", pack, _ => true);

    // Id is inherited from Entity, not declared directly on LeaveRequest/Employee,
    // so MapIdProperty(x => x.Id) would throw (it requires a member declared on
    // the mapped type itself). AutoMap() already recognizes a member named "Id"
    // as the identifier by convention, so no explicit call is needed here.
    // Same problem as LeaveBalance below: DateRange is an immutable value
    // object with only a private, parameterized constructor — without an
    // explicit creator map, the driver can't figure out how to construct
    // it back from stored data, and it silently (de)serializes as empty.
    BsonClassMap.RegisterClassMap<DateRange>(cm =>
    {
        cm.MapProperty(x => x.StartDate);
        cm.MapProperty(x => x.EndDate);
        cm.MapCreator(x => DateRange.Create(x.StartDate, x.EndDate));
        cm.SetIgnoreExtraElements(true);
    });

    // LeaveBalance is an immutable value object with only a private,
    // parameterized constructor — AutoMap() skips read-only properties
    // before a creator exists to justify keeping them, so we map the two
    // persisted properties explicitly and skip the computed RemainingDays
    // property entirely (it's derived, not stored data).
    BsonClassMap.RegisterClassMap<LeaveBalance>(cm =>
    {
        cm.MapProperty(x => x.TotalAnnualDays);
        cm.MapProperty(x => x.UsedDays);
        cm.MapCreator(x => LeaveBalance.Create(x.TotalAnnualDays, x.UsedDays));
        cm.SetIgnoreExtraElements(true);
    });

    BsonClassMap.RegisterClassMap<LeaveRequest>(cm =>
    {
        cm.AutoMap();
        cm.SetIgnoreExtraElements(true);
    });

    BsonClassMap.RegisterClassMap<Employee>(cm =>
    {
        cm.AutoMap();
        cm.SetIgnoreExtraElements(true);
    });
}
