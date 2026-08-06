# DEPRECATED for Epilogik suite

`Paulo.Shared` is **deprecated for Epilogik suite products** (LifeOS, life-finance, ScheduleAI-*, epilogik-identity, epilogik-commerce).

## Migration

1. Consume [`Epilogik.Shared`](https://github.com/Epilogik/shared-dotnet) instead (`AddEpilogikShared`).
2. Object storage (MinIO/S3) is now in `Epilogik.Shared` (`IObjectStorage` / `ObjectStorage` options).
3. JWT validation helpers live in `Epilogik.Shared.Auth`.

Personal/homelab apps outside the suite may keep using this package temporarily.

See: `Epilogik-Repos/docs/SOURCE_OF_TRUTH.md`.
