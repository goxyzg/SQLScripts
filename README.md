# SQL Job Runner (C#)

Ovo je **ASP.NET Core Web API** aplikacija koja može zamijeniti SQL Server Agent jobove za scenarij gdje su job stepovi SQL skripte.

## Funkcionalnosti

- kreiranje joba
- dodavanje više stepova po jobu (redoslijed izvođenja preko `Sequence`)
- dodavanje schedule-a po jobu (cron + timezone)
- periodično pokretanje schedule-ova u pozadini
- ručno pokretanje joba kroz API endpoint
- zapis loga izvršavanja

## Tehnologije

- .NET 8 Minimal API
- EF Core + SQL Server
- Cronos (cron parser)

## Pokretanje

1. Uredi connection stringove u `src/SqlJobRunner/appsettings.json`
   - `AppDatabase`: baza za metapodatke jobova (jobs, steps, schedules, logs)
   - `TargetSqlServer`: SQL Server gdje se izvršavaju SQL skripte iz stepova
2. Pokreni aplikaciju:

```bash
dotnet run --project src/SqlJobRunner/SqlJobRunner.csproj
```

3. U development modu koristi Swagger UI na `/swagger`.

## Primjeri API poziva

### Kreiraj job

```http
POST /api/jobs
Content-Type: application/json

{
  "name": "Nightly cleanup",
  "description": "Čišćenje starih zapisa"
}
```

### Dodaj step

```http
POST /api/jobs/{jobId}/steps
Content-Type: application/json

{
  "name": "Delete old rows",
  "sequence": 1,
  "sqlScript": "DELETE FROM dbo.Logs WHERE CreatedAt < DATEADD(day, -30, GETUTCDATE());"
}
```

### Dodaj schedule

```http
POST /api/jobs/{jobId}/schedules
Content-Type: application/json

{
  "name": "Daily at 01:00",
  "cronExpression": "0 1 * * *",
  "timeZoneId": "Central European Standard Time"
}
```

### Ručno pokreni job

```http
POST /api/jobs/{jobId}/run
```
