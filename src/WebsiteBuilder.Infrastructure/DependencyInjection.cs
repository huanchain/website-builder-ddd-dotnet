using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;
using WebsiteBuilder.Application.Common.Interfaces;
using WebsiteBuilder.Domain.Repositories;
using WebsiteBuilder.Infrastructure.Caching;
using WebsiteBuilder.Infrastructure.Messaging;
using WebsiteBuilder.Infrastructure.Persistence;
using WebsiteBuilder.Infrastructure.Persistence.Repositories;
using WebsiteBuilder.Infrastructure.Rendering;
using WebsiteBuilder.Infrastructure.Search;
using WebsiteBuilder.Infrastructure.Security;

namespace WebsiteBuilder.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var sqlConnection = configuration.GetConnectionString("SqlServer")
            ?? throw new InvalidOperationException("ConnectionStrings:SqlServer is required.");

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(sqlConnection, sqlOptions =>
            {
                sqlOptions.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName);
                sqlOptions.EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: TimeSpan.FromSeconds(10), errorNumbersToAdd: null);
            }));

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<ApplicationDbContext>());
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IWebsiteRepository, WebsiteRepository>();
        services.AddScoped<ITemplateRepository, TemplateRepository>();
        services.AddScoped<DatabaseSeeder>();

        var redisConnection = configuration.GetConnectionString("Redis") ?? "localhost:6379,abortConnect=false";
        var redisConfig = ConfigurationOptions.Parse(redisConnection);
        redisConfig.AbortOnConnectFail = false;

        services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redisConfig));
        services.AddSingleton<ICacheService, RedisCacheService>();

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<IHtmlRendererService, HtmlRendererService>();

        services.Configure<KafkaOptions>(configuration.GetSection(KafkaOptions.SectionName));
        services.AddSingleton<IKafkaEventAuditStore, InMemoryKafkaEventAuditStore>();
        services.AddSingleton<IEventBusPublisher, KafkaEventBusPublisher>();
        services.AddHostedService<KafkaDomainEventConsumerService>();

        services.Configure<ElasticsearchOptions>(configuration.GetSection(ElasticsearchOptions.SectionName));
        services.AddSingleton<IWebsiteSearchService, ElasticsearchWebsiteSearchService>();

        return services;
    }
}
