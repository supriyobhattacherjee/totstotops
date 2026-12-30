namespace TotsToTops.Infrastructure;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TotsToTops.Application.Abstractions;
using TotsToTops.Infrastructure.Auth;
using TotsToTops.Infrastructure.Email;
using TotsToTops.Infrastructure.Persistence;
using TotsToTops.Infrastructure.Seeding;
using TotsToTops.Infrastructure.Storage;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is not configured.");

        services.AddDbContext<TotsToTopsDbContext>(options =>
            options.UseSqlServer(connectionString, sql => sql.MigrationsAssembly(typeof(TotsToTopsDbContext).Assembly.FullName)));

        services.AddScoped<ITotsToTopsDbContext>(sp => sp.GetRequiredService<TotsToTopsDbContext>());
        services.AddScoped<IAttachmentStorage, LocalAttachmentStorage>();
        services.AddScoped<TotsToTopsDbInitializer>();

        var jwtSection = configuration.GetSection(JwtOptions.SectionName);
        var jwtOptions = new JwtOptions
        {
            Issuer = jwtSection["Issuer"] ?? "TotsToTops",
            Audience = jwtSection["Audience"] ?? "TotsToTops.StudentPortal",
            SecretKey = jwtSection["SecretKey"] ?? "CHANGE_ME_DEV_SECRET_KEY_AT_LEAST_32_BYTES_LONG!",
            ExpirationMinutes = int.TryParse(jwtSection["ExpirationMinutes"], out var expMin) ? expMin : 480
        };
        services.AddSingleton(Options.Create(jwtOptions));

        var smtpSection = configuration.GetSection(SmtpOptions.SectionName);
        var smtpOptions = new SmtpOptions
        {
            Enabled = bool.TryParse(smtpSection["Enabled"], out var enabled) && enabled,
            Host = smtpSection["Host"] ?? string.Empty,
            Port = int.TryParse(smtpSection["Port"], out var port) ? port : 587,
            UseSsl = !bool.TryParse(smtpSection["UseSsl"], out var useSsl) || useSsl,
            Username = smtpSection["Username"],
            Password = smtpSection["Password"],
            FromEmail = smtpSection["FromEmail"] ?? "no-reply@totstotops.local",
            FromName = smtpSection["FromName"] ?? "TotsToTops Learning Portal",
            PortalLoginUrl = smtpSection["PortalLoginUrl"] ?? "http://localhost:4200/student/login"
        };
        services.AddSingleton(Options.Create(smtpOptions));

        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        return services;
    }
}
