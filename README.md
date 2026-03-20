# CacheBenchmarks

Benchmark-tool на C# / .NET 8 для сравнения Redis, Memcached и VoidCache.

## Запуск

```bash
dotnet restore
dotnet build -c Release
docker compose up -d
dotnet run -c Release
```

## Открытие в Visual Studio 2022

Открой файл `CacheBenchmarks.sln`.

## Результаты

После запуска результаты сохраняются в:
- `artifacts/results.csv`
- `artifacts/results.json`
