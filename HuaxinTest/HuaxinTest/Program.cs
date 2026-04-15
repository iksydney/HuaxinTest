using AutoMapper;
using FirebaseAdmin;
using Google.Apis.Auth.OAuth2;
using Hangfire;
using HealthChecks.UI.Client;
using HuaxinTest.Configuration;
using Lafarge.TemplateService.API.Extensions;
using Lafarge.TemplateService.API.Infrastructure;
using Lafarge.TemplateService.API.MappingConfigurations;
using Lafarge.TemplateService.Business.Services.Interface;
using Lafarge.TemplateService.Business.Services.Implementation;
using Lafarge.TemplateService.Data;
using Lafarge.TemplateService.Data.DataAccess;
using Lafarge.TemplateService.Data.UnitOfWork;
using Lafarge.TemplateService.Data.ViewModel;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Newtonsoft.Json;
using Serilog;
using System.Text;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

var services = builder.Services;
var config = builder.Configuration;

Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("logs/log-.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();

builder.Host.UseSerilog();

try
{
    builder.Services.AddHangfire(config =>
    config.UseSqlServerStorage(builder.Configuration.GetConnectionString("DefaultConnection")));
    builder.Services.AddHangfireServer();

    services.AddSingleton(builder.Configuration.GetSection("AppSettings").Get<AppSettings>() ?? new AppSettings());
    services.AddSingleton(config.GetSection("JWT").Get<JWT>() ?? new JWT());
    services.Configure<EmailSettings>(config.GetSection("EmailSettings"));
    services.Configure<StorageSettings>(config.GetSection("StorageSettings"));

    #region rate limiting options
    //Rate Limiter
    services.AddRateLimiter(options =>
    {
        options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
            RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.User.Identity?.Name ?? httpContext.Request.Headers.Host.ToString(),
            factory : partition => new FixedWindowRateLimiterOptions
            {
                AutoReplenishment = true,
                PermitLimit = 100,
                QueueLimit = 0,
                Window = TimeSpan.FromMinutes(1)
            }));
    });

    #endregion
    #region
    var mappingConfiguration = new MapperConfiguration(c =>
    {
        c.AddProfile(new MappingConfiguration());
    });
    var mapper = mappingConfiguration.CreateMapper();
    services.AddSingleton(mapper);

    #endregion
    services.AddHealthChecks()
        .AddCheck<RandomHealthChecks>("random-check")
        .AddCheck<SqlHealthCheck>("sql-check", HealthStatus.Unhealthy);

    services.Configure<ApiBehaviorOptions>(options =>
    {
        options.SuppressModelStateInvalidFilter = false;
    });

    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

    if (string.IsNullOrEmpty(connectionString))
    {
        throw new InvalidOperationException("Database connection string is not configured.");
    }

    services.AddDbContext<AppDbContext>(options =>
    {
        options.UseSqlServer(connectionString);
    }, ServiceLifetime.Scoped);
    //Identity Connection
    var Identityconnection = builder.Configuration.GetConnectionString("Identity");

    services.AddSingleton(config.GetSection("AppSettings").Get<AppSettings>() ?? new AppSettings());


    services.AddScoped(typeof(IUnitOfWork), typeof(UnitofWork));
    services.AddSingleton<IStoragePathProvider, StoragePathProvider>();
    services.AddSingleton<IFileStorage, FileSystemFileStorage>();
    services.RegisterApplicationService<EmailService>();
    services.AddCustomIdentity(config);
    services.AddRateLimit();
    services.AddEndpointsApiExplorer();
    services.AddSwaggerGen();
    services.SwaggerExtensions();
    services.AddJwtSecurityKey(config);

    var firebaseConfig = builder.Configuration.GetSection("FireBaseConfiguration").Get<FireBaseConfiguration>();
    if (firebaseConfig != null && FirebaseApp.DefaultInstance == null)
    {
        var serializerSettings = new JsonSerializerSettings
        {
            ContractResolver = new Newtonsoft.Json.Serialization.CamelCasePropertyNamesContractResolver(),
            Formatting = Formatting.None
        };

        var firebaseJson = JsonConvert.SerializeObject(firebaseConfig, serializerSettings);
        var stream = new MemoryStream(Encoding.UTF8.GetBytes(firebaseJson));

        FirebaseApp.Create(new AppOptions
        {
            Credential = GoogleCredential.FromStream(stream)
        });
    }

    builder.Services.AddControllers();
    services.AddHttpClient();
    // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen();

    var app = builder.Build();

    await app.ApplyPendingMigrationsAsync();
    // Configure the HTTP request pipeline.
    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
        app.UseDeveloperExceptionPage();
    }
    else
    {
        app.UseExceptionHandler("/Home/Error");
        app.UseHsts();
    }
    app.SwaggerDocumentation();
    app.UseCors(c => c.AllowAnyHeader().AllowAnyOrigin().AllowAnyMethod());
    app.UseHttpsRedirection();
    app.UseSwagger();

    app.UseHangfireDashboard("/hangfire", new DashboardOptions
    {
        DashboardTitle = "My Jobs Dashboard",
        DarkModeEnabled = true,
        DisplayStorageConnectionString = false
    });

    app.MapGet("/runtime", () => new
    {
        Version = Environment.Version.ToString(),
        Runtime = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription
    });

    app.UseAuthentication();
    app.UseAuthorization();


    app.MapControllers();

    app.MapHealthChecks("/health",
        new HealthCheckOptions
        {
            ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
        });

    Log.Information("Starting application");

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex.Message, "Host terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}

