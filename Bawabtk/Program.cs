using CleanArchitecture.Infrastructre;
using CleanArchitecture.Service;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Text;

// The web root has to exist before the app starts: static files are served from a file
// provider captured at startup, so a file uploaded into a folder created later would 404.
var webRootPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
Directory.CreateDirectory(webRootPath);

var builder = WebApplication.CreateBuilder(args);

// Every endpoint needs a valid token unless it is marked [AllowAnonymous]. This is applied
// as a global filter instead of a fallback policy so the login endpoint can be exempted by
// route (see AnonymousLoginConvention) without editing the login files.
var authenticatedUserPolicy = new AuthorizationPolicyBuilder()
    .RequireAuthenticatedUser()
    .Build();

builder.Services.AddControllers(options =>
{
    options.Filters.Add(new AuthorizeFilter(authenticatedUserPolicy));
    options.Conventions.Add(new Bawabtk.Security.AnonymousLoginConvention());
});

var AddBawabtkDbContextString = builder.Configuration.GetSection("ConnectionStrings:DefaultConnection");
builder.Services.AddBawabtkDbContext(AddBawabtkDbContextString.Value!);

builder.Services.AddEndpointsApiExplorer();

// The signing key belongs in configuration, not in the source: the repository is public, so
// anyone who reads this line can mint a token for any role. Set Security:JwtKey (or the
// BAWABTK_JWT_KEY environment variable) in production. The old constant stays as the fallback
// so a deployment without the setting keeps working until the key is rotated.
CleanArchitecture.Service.Security.JwtKeyProvider.Configure(
    Environment.GetEnvironmentVariable("BAWABTK_JWT_KEY") ?? builder.Configuration["Security:JwtKey"],
    builder.Configuration.GetValue<int?>("Security:AccessTokenMinutes"));
string securityKey = CleanArchitecture.Service.Security.JwtKeyProvider.Value;

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(securityKey)),
            ValidateLifetime = true,
            ValidateIssuer = false,
            ValidateAudience = false
        };
    });

builder.Services.AddAuthorization();

// Payments: gateway settings come from appsettings.json -> PaymentSettings, and the
// gateway itself sits behind IPaymentProvider so it can be replaced without touching the flow.
var paymentSettings = new CleanArchitecture.Service.Payments.PaymentSettings();
builder.Configuration.GetSection("PaymentSettings").Bind(paymentSettings);
builder.Services.AddSingleton(paymentSettings);
builder.Services.AddScoped<CleanArchitecture.Core.Interfaces.IPaymentProvider, CleanArchitecture.Service.Payments.FawaterakPaymentProvider>();
builder.Services.AddScoped<CleanArchitecture.Core.Interfaces.IPaymentService, CleanArchitecture.Service.Services.Payment.PaymentService>();

// Team screen: assistants, their permissions, and the audit trail of every change.
builder.Services.AddScoped<CleanArchitecture.Core.Interfaces.IStaffService, CleanArchitecture.Service.Services.Staff.StaffService>();

// The admin panel: teachers, teams, payments (read only), platform settings and the change log.
builder.Services.AddScoped<CleanArchitecture.Core.Interfaces.IAdminService, CleanArchitecture.Service.Services.Admin.AdminService>();
builder.Services.AddScoped<CleanArchitecture.Core.Interfaces.IProgressService, CleanArchitecture.Service.Services.Progress.ProgressService>();

// Password reset and refresh tokens (appsettings.json -> "Security").
var accountSecuritySettings = new CleanArchitecture.Service.Security.AccountSecuritySettings();
builder.Configuration.GetSection("Security").Bind(accountSecuritySettings);
builder.Services.AddSingleton(accountSecuritySettings);
builder.Services.AddScoped<CleanArchitecture.Core.Interfaces.IAccountSecurityService, CleanArchitecture.Service.Services.Account.AccountSecurityService>();

// Where a password reset code goes: the project mailbox over SMTP when it is configured,
// otherwise the n8n webhook (appsettings.json -> "N8nWebhook"), which talks to WhatsApp
// through Evolution API. Both are configuration; neither is committed with a secret.
builder.Services.Configure<CleanArchitecture.Service.Notifications.N8nWebhookOptions>(builder.Configuration.GetSection("N8nWebhook"));
builder.Services.AddHttpClient<CleanArchitecture.Core.Interfaces.IN8nWebhookService, CleanArchitecture.Service.Notifications.N8nWebhookService>();
builder.Services.AddScoped<CleanArchitecture.Core.Interfaces.IResetCodeSender, CleanArchitecture.Service.Notifications.ResetCodeSender>();
builder.Services.AddScoped<CleanArchitecture.Core.Interfaces.ICenterService, CleanArchitecture.Service.Services.Center.CenterService>();
builder.Services.AddScoped<CleanArchitecture.Core.Interfaces.IParentPortalService, CleanArchitecture.Service.Services.Parent.ParentPortalService>();
builder.Services.AddScoped<CleanArchitecture.Core.Interfaces.IPublicCatalogService, CleanArchitecture.Service.Services.Course.PublicCatalogService>();
builder.Services.AddScoped<CleanArchitecture.Core.Interfaces.IPreviewMediaService, CleanArchitecture.Service.Services.Course.PreviewMediaService>();

// Notifications (appsettings.json -> "Notifications"): the API writes the log rows and n8n
// does the actual WhatsApp delivery.
var notificationSettings = new CleanArchitecture.Service.Notifications.NotificationSettings();
builder.Configuration.GetSection("Notifications").Bind(notificationSettings);
builder.Services.AddSingleton(notificationSettings);
builder.Services.AddScoped<CleanArchitecture.Core.Interfaces.INotificationDispatcher, CleanArchitecture.Service.Notifications.N8nNotificationDispatcher>();
builder.Services.AddScoped<CleanArchitecture.Core.Interfaces.INotificationService, CleanArchitecture.Service.Services.Notifications.NotificationService>();

builder.Services.AddSwaggerGen(c =>
{
    c.CustomSchemaIds(type => type.FullName?.Replace('+', '_'));
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "put brear tokean"
    });

    c.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

builder.Services.AddInfrastructureResgistertion();
builder.Services.AddServicesRegistrations();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<CleanArchitecture.Core.Interfaces.ICurrentUser, Bawabtk.Security.HttpCurrentUser>();
builder.Services.AddScoped<CleanArchitecture.Core.Interfaces.IAccessGuard, CleanArchitecture.Service.Security.AccessGuard>();

var app = builder.Build();

// Load the platform settings the admin can change (duration, refund text, support email,
// registrations on/off) once at startup, so the whole app reads the saved values.
using (var startupScope = app.Services.CreateScope())
{
    try
    {
        var settingsRepo = startupScope.ServiceProvider.GetRequiredService<
            huzcodes.Persistence.Interfaces.Repositories.IRepository<CleanArchitecture.Core.Entites.Platform.PlatformSetting>>();

        var rows = settingsRepo.ListAsync(
            new CleanArchitecture.Core.Entites.Platform.Specification.ReadAllPlatformSettingsSpecification())
            .GetAwaiter().GetResult();

        int months = CleanArchitecture.Service.Platform.PlatformSettingsProvider.DefaultSubscriptionMonths;
        string? refund = null;
        string? support = null;
        bool open = true;

        foreach (var row in rows)
        {
            switch (row.Key)
            {
                case "subscriptionDurationMonths":
                    int.TryParse(row.Value, out months);
                    break;
                case "refundPolicyText":
                    refund = row.Value;
                    break;
                case "supportEmail":
                    support = row.Value;
                    break;
                case "registrationsOpen":
                    open = !string.Equals(row.Value, "false", StringComparison.OrdinalIgnoreCase);
                    break;
            }
        }

        CleanArchitecture.Service.Platform.PlatformSettingsProvider.Load(months, refund, support, open);
    }
    catch
    {
        // A missing table must not stop the site: the built-in defaults stay in place.
    }
}
app.Use(async (context, next) =>
{
    try
    {
        await next(context);
    }
    catch (Exception ex)
    {
        // 1. إجبار المتصفح على قبول الرد حتى لو حدث خطأ (حل مشكلة سقوط الـ CORS)
        context.Response.Headers.Append("Access-Control-Allow-Origin", "*");

        // 2. تحديد نوع الرد ليكون JSON
        context.Response.ContentType = "application/json";

        // 3. جعل حالة الطلب 400 لكي يدخل الـ React في بلوك الـ else
        context.Response.StatusCode = 400;

        // 4. إرسال الرسالة القادمة من (ResultException). ResultException keeps its own text in
        // ResultExceptionMessage; ex.Message is only the generic "Exception of type ... was thrown".
        var message = ex is huzcodes.Extensions.Exceptions.ResultException result
            ? result.ResultExceptionMessage
            : ex.Message;

        await context.Response.WriteAsJsonAsync(new { message });
    }
});
// Swagger lists every endpoint, including the student and parent deletes and the payment
// callbacks, so it stays off in production unless Swagger:Enabled is set explicitly.
if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Swagger:Enabled"))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// UseDefaultFiles maps "/" to wwwroot/index.html, so a redeploy from GitHub serves the SPA
// at the root instead of a 404. It has to sit before UseStaticFiles.
app.UseDefaultFiles();

// Serves the files uploaded under wwwroot/uploads (lesson videos and PDFs).
app.UseStaticFiles();

// A wrong page address answers with an Arabic 404 page; API paths keep their JSON answer.
app.UseMiddleware<Bawabtk.Security.ArabicNotFoundMiddleware>();
app.UseCors("AllowAll");
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();