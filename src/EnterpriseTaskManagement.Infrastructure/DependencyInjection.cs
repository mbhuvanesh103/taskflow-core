using EnterpriseTaskManagement.Application.Common.Interfaces;
using EnterpriseTaskManagement.Application.Interfaces.Authentication;
using EnterpriseTaskManagement.Application.Interfaces.Persistence;
using EnterpriseTaskManagement.Infrastructure.Authentication;
using EnterpriseTaskManagement.Infrastructure.Events;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using EnterpriseTaskManagement.Infrastructure.Persistence.Repositories;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EnterpriseTaskManagement.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        string? connectionString = configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:DefaultConnection is required. Configure it in appsettings.json " +
                "or the ConnectionStrings__DefaultConnection environment variable.");
        }

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddScoped<IUnitOfWork>(provider =>
            provider.GetRequiredService<ApplicationDbContext>());

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IDepartmentRepository, DepartmentRepository>();
        services.AddScoped<IProjectRepository, ProjectRepository>();
        services.AddScoped<ITaskRepository, TaskRepository>();
        services.AddScoped<IPasswordHasher, PasswordHasher>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IDomainEventDispatcher, LoggingDomainEventDispatcher>();

        services.AddOptions<JwtSettings>()
            .Configure(settings =>
            {
                var section = configuration.GetSection(JwtSettings.SectionName);
                settings.Issuer = section["Issuer"] ?? string.Empty;
                settings.Audience = section["Audience"] ?? string.Empty;
                settings.SecretKey = section["SecretKey"] ?? string.Empty;
                settings.ExpirationMinutes =
                    int.TryParse(section["ExpirationMinutes"], out int minutes) ? minutes : 60;
            })
            .Validate(
                settings =>
                {
                    settings.Validate();
                    return true;
                },
                "The Jwt configuration section is missing or invalid.")
            .ValidateOnStart();

        return services;
    }
}
