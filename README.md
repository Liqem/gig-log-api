# Gig Log API

[![CI](https://github.com/Liqem/gig-log-api/actions/workflows/ci.yml/badge.svg)](https://github.com/Liqem/gig-log-api/actions/workflows/ci.yml)

A small, production-style REST API for a personal gig log: the concerts I have been to, who played, where, and how good they were. Built with ASP.NET Core on .NET 10, Entity Framework Core and PostgreSQL, and runs with one command.

**In two minutes:** four layers (API, Application, Domain, Infrastructure) with dependency injection; CRUD for artists, venues and gigs; filtering and paging; a stats endpoint; FluentValidation with RFC 7807 problem details; OpenAPI with Swagger UI; a health check; Docker Compose for the API plus PostgreSQL. 74 unit tests and 38 integration tests against a real PostgreSQL (Testcontainers) all pass in CI, with 97.5% line coverage.

## Run it

Requires Docker.

```bash
docker compose up --build
```

Then open <http://localhost:8080/swagger>. The database is migrated on start and filled with a small set of sample gigs. To start with an empty log:

```bash
SEED_SAMPLE_DATA=false docker compose up --build
```

Other settings (ports, database password) can be set in a `.env` file; see [.env.example](.env.example).

To run the API outside Docker (needs the .NET 10 SDK), start only the database and use the Development settings:

```bash
docker compose up db -d
dotnet run --project src/GigLog.Api      # then open http://localhost:5000/swagger
```

## What it does

| Method and path | What it does |
|-----------------|--------------|
| `GET /api/artists`, `GET /api/artists/{id}` | List artists (by name) or get one |
| `POST /api/artists`, `PUT /api/artists/{id}`, `DELETE /api/artists/{id}` | Create, rename, delete (only if not in any gig) |
| `GET /api/venues`, `GET /api/venues/{id}` | List venues or get one |
| `POST /api/venues`, `PUT /api/venues/{id}`, `DELETE /api/venues/{id}` | Create, update, delete (only if it has no gigs) |
| `GET /api/gigs?artistId=&venueId=&year=&page=&pageSize=` | List gigs newest first, filtered and paged (page size up to 100) |
| `GET /api/gigs/{id}` | One gig with its venue and artists |
| `POST /api/gigs`, `PUT /api/gigs/{id}`, `DELETE /api/gigs/{id}` | Log, update or delete a gig |
| `GET /api/stats?top=5` | Gigs per year, most seen artists, average rating per venue |
| `GET /health` | `Healthy` when the database is reachable, 503 otherwise |
| `GET /openapi/v1.json`, `GET /swagger` | OpenAPI document and Swagger UI |

Rules: a gig has one venue, at least one artist, a date from 1900 to today, a rating from 1 to 5 and optional notes. Artist names are unique, as are venue name and city pairs, ignoring case.

## Example requests

The two `GET` responses were captured from the Docker Compose smoke test in CI, running against the sample data. The validation error further down came from a local run.

```bash
curl "http://localhost:8080/api/gigs?pageSize=2"
```

```json
{
  "items": [
    {
      "id": 8, "date": "2025-08-30", "rating": 5, "notes": "Double headline, both brilliant.",
      "venue": { "id": 2, "name": "Old Corn Exchange", "city": "Leeds" },
      "artists": [ { "id": 1, "name": "Paper Lanterns" }, { "id": 4, "name": "The Hollow Pines" } ]
    },
    {
      "id": 7, "date": "2025-04-12", "rating": 4, "notes": null,
      "venue": { "id": 1, "name": "The Foundry Rooms", "city": "Sheffield" },
      "artists": [ { "id": 3, "name": "Northern Drift" } ]
    }
  ],
  "page": 1, "pageSize": 2, "totalCount": 8, "totalPages": 4
}
```

```bash
curl "http://localhost:8080/api/stats"
```

```json
{
  "totalGigs": 8,
  "gigsPerYear": [ { "year": 2023, "gigCount": 3 }, { "year": 2024, "gigCount": 3 }, { "year": 2025, "gigCount": 2 } ],
  "mostSeenArtists": [
    { "artistId": 3, "name": "Northern Drift", "gigCount": 3 },
    { "artistId": 1, "name": "Paper Lanterns", "gigCount": 3 },
    { "artistId": 5, "name": "Amber Static", "gigCount": 2 },
    { "artistId": 2, "name": "Key of Seas", "gigCount": 2 },
    { "artistId": 4, "name": "The Hollow Pines", "gigCount": 2 }
  ],
  "averageRatingPerVenue": [
    { "venueId": 2, "name": "Old Corn Exchange", "city": "Leeds", "gigCount": 3, "averageRating": 5 },
    { "venueId": 1, "name": "The Foundry Rooms", "city": "Sheffield", "gigCount": 3, "averageRating": 4 },
    { "venueId": 3, "name": "Harbour Hall", "city": "Bristol", "gigCount": 2, "averageRating": 2.5 }
  ]
}
```

Logging a gig:

```bash
curl -X POST http://localhost:8080/api/gigs \
  -H "Content-Type: application/json" \
  -d '{ "venueId": 1, "artistIds": [2, 3], "date": "2025-11-08", "rating": 4, "notes": "Great support act" }'
```

Every error is an RFC 7807 problem details response. For example, an empty artist name:

```bash
curl -X POST http://localhost:8080/api/artists -H "Content-Type: application/json" -d '{ "name": "" }'
```

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "name": [ "'Name' must not be empty." ] },
  "traceId": "00-1e01e6a43a913bfdb75616af3a556dad-56739a2d991f0811-00"
}
```

## Architecture

```mermaid
flowchart LR
    client([HTTP client]) --> api

    subgraph api [GigLog.Api]
        endpoints[Minimal API endpoints]
        errors[Problem details exception handler]
        openapi[OpenAPI and Swagger UI]
    end

    subgraph app [GigLog.Application]
        services[Artist, Venue, Gig and Stats services]
        validators[FluentValidation validators]
        ports[Repository interfaces and IUnitOfWork]
    end

    subgraph domain [GigLog.Domain]
        entities[Artist, Venue, Gig and their rules]
    end

    subgraph infra [GigLog.Infrastructure]
        dbcontext[EF Core DbContext and migrations]
        repos[Repositories and stats queries]
        seed[Migrate and seed on start]
    end

    endpoints --> services
    services --> validators
    services --> ports
    services --> entities
    repos -. implements .-> ports
    repos --> dbcontext
    dbcontext --> db[(PostgreSQL)]
```

Dependencies point inwards: Domain depends on nothing, Application depends only on Domain, and Infrastructure and Api plug in at the edges. Each layer registers its own services through an `AddApplication()` or `AddInfrastructure()` extension method.

```text
src/
  GigLog.Domain/           entities and invariants
  GigLog.Application/      services, request and response records, validators, repository interfaces
  GigLog.Infrastructure/   EF Core, PostgreSQL, migrations, repositories, seeding, health check
  GigLog.Api/              endpoints, error handling, OpenAPI, Program.cs
tests/
  GigLog.UnitTests/        domain rules and services against in-memory fakes
  GigLog.IntegrationTests/ the real API against PostgreSQL in Testcontainers
```

## Design decisions in brief

The full list, with alternatives, is in [docs/decisions.md](docs/decisions.md).

- **Layered, with repository interfaces in Application.** Business rules are unit tested without a database or web server.
- **Minimal APIs with `TypedResults`.** Less ceremony than controllers and accurate OpenAPI response types.
- **FluentValidation plus domain guards.** Validation reports every problem at once; the entities still refuse to be put into an invalid state.
- **One exception handler for problem details.** Validation is 400 with an `errors` map, unknown ids are 404, duplicates and deletes of in-use records are 409.
- **Unique names checked in the service and enforced by the database.** A race between two requests still ends in a clean 409.
- **Stats aggregated in PostgreSQL, rounding in C#.** The heavy work stays in the database, the business rule is unit tested.
- **Testcontainers rather than an in-memory database.** Tests exercise the real SQL, constraints and indexes.
- **Migrations and seeding on start, switchable by configuration.** That is what makes `docker compose up` enough.

## Tests and quality checks

Results from the CI run on GitHub Actions (`ubuntu-latest`, .NET 10):

| Check | Result |
|-------|--------|
| Unit tests (`GigLog.UnitTests`) | 74 passed, 0 failed |
| Integration tests (`GigLog.IntegrationTests`, PostgreSQL 17 in Testcontainers) | 38 passed, 0 failed |
| Line coverage, unit and integration combined | 97.5% (593 of 608 lines) |
| Branch coverage | 90% (63 of 70 branches) |
| `dotnet list package --vulnerable --include-transitive` | no vulnerable packages |
| `dotnet format --verify-no-changes` | clean |
| Docker image build and `docker compose up --wait` smoke test | passed |

Coverage excludes the generated EF Core migrations. The build treats warnings as errors with the recommended .NET analysers enabled.

Run the checks yourself:

```bash
dotnet test tests/GigLog.UnitTests
dotnet test tests/GigLog.IntegrationTests    # needs Docker for Testcontainers
dotnet test --settings coverlet.runsettings --collect:"XPlat Code Coverage"
```

## Known limits

- **No authentication or rate limiting.** It is a single-user demo, so Docker Compose publishes the API and the database on `127.0.0.1` only. Add authentication before hosting it anywhere.
- **Migrations run when the API starts.** With several instances, they should be a separate deployment step.
- **"Today" is the UTC date.** Just after midnight in a timezone ahead of UTC, a gig from that day is rejected until UTC catches up.

## Licence

[MIT](LICENSE)
