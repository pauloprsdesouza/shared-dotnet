namespace Paulo.Shared.Options;

public sealed class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    public string Host { get; set; } = "localhost";

    /// <summary>Alias for Host (LifeOS / ASP.NET style).</summary>
    public string HostName
    {
        get => Host;
        set => Host = value;
    }

    public int Port { get; set; } = 5672;
    public string Username { get; set; } = "guest";

    public string UserName
    {
        get => Username;
        set => Username = value;
    }

    public string Password { get; set; } = "guest";
    public string VirtualHost { get; set; } = "/";
    public bool Enabled { get; set; } = true;
}

public sealed class RedisOptions
{
    public const string SectionName = "Redis";
    public string ConnectionString { get; set; } = "localhost:6379";
    public bool Enabled { get; set; } = true;
}

public sealed class ObjectStorageOptions
{
    public const string SectionName = "ObjectStorage";

    /// <summary>MinIO locally / S3-compatible in production.</summary>
    public string Provider { get; set; } = "MinIO";
    public string Endpoint { get; set; } = "localhost:9000";
    public string Bucket { get; set; } = "app";
    public string AccessKey { get; set; } = "minioadmin";
    public string SecretKey { get; set; } = "minioadmin";
    public bool UseSsl { get; set; }
    public bool Enabled { get; set; }
    public string? Region { get; set; }
}
