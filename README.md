# Paulo shared-dotnet

> **DEPRECATED for Epilogik suite products.** Use [`Epilogik.Shared`](https://github.com/Epilogik/shared-dotnet) (v1.3.0+) instead — it now includes MinIO/S3 `IObjectStorage`. Keep `Paulo.Shared` only for personal/homelab apps that are not part of the Epilogik suite.

NuGet packages published to [GitHub Packages (pauloprsdesouza)](https://github.com/pauloprsdesouza?tab=packages):

| Package | Contents |
|---------|----------|
| `Paulo.Shared` | RabbitMQ (publish/consume), Redis connection + idempotency, MinIO/S3 object storage, MediatR behaviors, JSON helpers |

Inspired by the Epilogik shared-dotnet layout (contracts + infra), with MinIO/object-storage added for apps that need attachments/exports.

## Consume

```xml
<PackageReference Include="Paulo.Shared" Version="1.0.0" />
```

```xml
<!-- nuget.config -->
<add key="github-pauloprsdesouza" value="https://nuget.pkg.github.com/pauloprsdesouza/index.json" />
```

Authenticate with a PAT that has `read:packages` (and `write:packages` to publish).

## Register

```csharp
builder.Services.AddPauloShared(builder.Configuration);
```

### Configuration sections

```json
{
  "RabbitMq": {
    "Host": "localhost",
    "Port": 5672,
    "Username": "guest",
    "Password": "guest",
    "VirtualHost": "/",
    "Enabled": true
  },
  "Redis": {
    "ConnectionString": "localhost:6379",
    "Enabled": true
  },
  "ObjectStorage": {
    "Provider": "MinIO",
    "Endpoint": "localhost:9000",
    "Bucket": "app",
    "AccessKey": "minioadmin",
    "SecretKey": "...",
    "UseSsl": false,
    "Enabled": true
  }
}
```

## Local pack

```bash
dotnet pack -c Release -o ./artifacts
```
