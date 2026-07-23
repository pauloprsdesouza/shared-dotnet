using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Paulo.Shared.Abstractions;
using Paulo.Shared.Behaviors;
using Paulo.Shared.Messaging;
using Paulo.Shared.Options;
using Paulo.Shared.Redis;
using Paulo.Shared.Storage;

namespace Paulo.Shared;

public static class DependencyInjection
{
    /// <summary>
    /// Registers RabbitMQ, Redis (optional), object storage (optional), and MediatR pipeline behaviors.
    /// </summary>
    public static IServiceCollection AddPauloShared(
        this IServiceCollection services,
        IConfiguration configuration,
        bool registerMediatRBehaviors = true)
    {
        // Prefer "RabbitMq"; fall back to "RabbitMQ" (LifeOS / ASP.NET style).
        var rabbitSection = configuration.GetSection(RabbitMqOptions.SectionName);
        if (!rabbitSection.Exists() || !rabbitSection.GetChildren().Any())
        {
            rabbitSection = configuration.GetSection("RabbitMQ");
        }

        services.Configure<RabbitMqOptions>(rabbitSection);
        services.Configure<RedisOptions>(configuration.GetSection(RedisOptions.SectionName));
        services.Configure<ObjectStorageOptions>(configuration.GetSection(ObjectStorageOptions.SectionName));

        services.AddSingleton<IRabbitMqConnectionFactory, RabbitMqConnectionFactory>();
        services.AddSingleton<IRabbitMqJsonPublisher, RabbitMqJsonPublisher>();
        services.AddSingleton<IIntegrationEventPublisher, RabbitMqIntegrationEventPublisher>();

        var redis = configuration.GetSection(RedisOptions.SectionName).Get<RedisOptions>() ?? new RedisOptions();
        if (redis.Enabled)
        {
            services.AddSingleton<RedisConnection>();
            services.AddSingleton<IIdempotencyStore, RedisIdempotencyStore>();
        }

        var storage = configuration.GetSection(ObjectStorageOptions.SectionName).Get<ObjectStorageOptions>()
                      ?? new ObjectStorageOptions();
        if (storage.Enabled)
        {
            services.AddSingleton<IObjectStorage, MinioObjectStorage>();
        }

        if (registerMediatRBehaviors)
        {
            services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
            services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        }

        return services;
    }
}
