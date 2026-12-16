# Decisions

Short records of the main choices in this project: what was chosen, the alternatives, and why.

## 1. Four projects: Api, Application, Domain, Infrastructure

- **Chosen:** Domain (entities and rules, no dependencies), Application (use cases, validation, repository interfaces), Infrastructure (EF Core and PostgreSQL), Api (HTTP only). Dependencies point inwards.
- **Alternatives:** a single project with folders; vertical slices.
- **Why:** it lets the business rules be unit tested without a database or web server. For an app this size a single project would also be reasonable.

## 2. Minimal APIs instead of controllers

- **Chosen:** minimal API endpoint groups with `TypedResults`, one static class per resource.
- **Alternatives:** MVC controllers.
- **Why:** less ceremony for a small JSON API, they are the default in current ASP.NET Core templates, and `TypedResults` gives accurate OpenAPI response types.

## 3. Repository interfaces in Application, implemented with EF Core

- **Chosen:** small, use-case shaped repository interfaces (for example `NameExistsAsync`, `HasGigsAsync`) plus an `IUnitOfWork` implemented by the `DbContext`.
- **Alternatives:** inject the `DbContext` straight into the services; a generic repository.
- **Why:** the services can be unit tested with simple in-memory fakes, and the interfaces only expose what the use cases need. A generic repository would hide EF Core's strengths without adding anything.

## 4. FluentValidation for request validation, domain guards as a second line

- **Chosen:** FluentValidation validators in the Application layer, called by the services. The domain entities also guard their own invariants (rating 1 to 5, at least one artist).
- **Alternatives:** data annotations; the built-in minimal API validation in .NET 10.
- **Why:** FluentValidation keeps rules testable outside ASP.NET and reports every problem at once. The domain guards mean an invalid entity cannot exist even if a caller skips validation.

## 5. RFC 7807 problem details for every error

- **Chosen:** `AddProblemDetails()`, `UseStatusCodePages()` and one `IExceptionHandler` that maps application exceptions: validation to 400 (with an `errors` map), not found to 404, conflict to 409, domain rule to 400. Anything else becomes a plain 500 without internal details.
- **Alternatives:** returning error results from every endpoint; a custom error format.
- **Why:** one consistent, standard error shape that clients already know how to read, and endpoints stay focused on the success path.

## 6. Unknown venue or artist ids are validation errors (400), not 404

- **Chosen:** `POST /api/gigs` with a venue or artist id that does not exist returns 400 with the bad ids listed under `venueId` and `artistIds`.
- **Alternatives:** 404, or 422.
- **Why:** the resource being addressed (`/api/gigs`) exists; it is the request body that is wrong. Listing every missing id at once is the most useful response.

## 7. Deleting an artist or venue that is in use is a 409 Conflict

- **Chosen:** refuse the delete and explain why.
- **Alternatives:** cascade delete the gigs; soft delete.
- **Why:** silently deleting someone's gig history would be surprising, and removing an artist could leave a gig with no artists, which the domain does not allow. The foreign keys use `ON DELETE RESTRICT`, so the database also refuses if a gig is logged between the check and the delete.

## 8. Names are unique ignoring case, with a database index as a backstop

- **Chosen:** the services check for an existing name (artist) or name plus city (venue) ignoring case, and the database has unique indexes on the lower-cased values (`lower(name)`), so it applies the same rule. If two requests race past the check, the unique violation is turned into a 409.
- **Alternatives:** database check only; a case-insensitive `citext` column.
- **Why:** the service check gives a clear error message in the normal case, and the index keeps the data correct under concurrency.

## 9. Gig dates run from 1900 to today

- **Chosen:** the validator rejects dates after today (UTC), using an injected `TimeProvider`, and dates before 1900. The lower limit also catches a date left out of the JSON, which would otherwise arrive as 0001-01-01.
- **Alternatives:** allow any date.
- **Why:** it is a log of gigs attended. Injecting `TimeProvider` makes the rule unit testable with a fixed clock.

## 10. Paging with page and pageSize, newest first

- **Chosen:** `page` (from 1) and `pageSize` (default 20, maximum 100), returning `items`, `page`, `pageSize`, `totalCount` and `totalPages`. Year filtering uses a date range so the index on `date` can be used.
- **Alternatives:** cursor (keyset) paging.
- **Why:** offset paging is simple to use and explain and is fine at personal-log scale. Keyset paging would be the next step for very large tables.

## 11. Stats aggregated in the database, rounding in the Application layer

- **Chosen:** the repository runs grouped queries for counts and rating sums; `StatsService` turns sums into averages rounded to 2 decimal places and sorts them.
- **Alternatives:** load all gigs and aggregate in memory; do everything in SQL.
- **Why:** the heavy lifting stays in PostgreSQL, while the rounding and tie-break rules are plain C# that is unit tested.

## 12. PostgreSQL naming: snake_case

- **Chosen:** `EFCore.NamingConventions` with `UseSnakeCaseNamingConvention()`.
- **Alternatives:** EF Core's default PascalCase names, which PostgreSQL requires quoting.
- **Why:** snake_case is the PostgreSQL convention and makes hand-written SQL and `psql` sessions pleasant.

## 13. Integer ids

- **Chosen:** database-generated `int` identity keys.
- **Alternatives:** GUIDs.
- **Why:** short, readable ids in URLs and examples. There is no need to generate ids on clients or merge data from several databases.

## 14. Migrations and seeding at startup, controlled by configuration

- **Chosen:** `Database:MigrateOnStartup` (default true) and `Database:SeedSampleData` (default false; true in Docker Compose and the Development environment). Seeding only runs on an empty database.
- **Alternatives:** a separate migration step or EF Core migration bundle.
- **Why:** it makes `docker compose up` a single step. With several API instances, migrations should move to a separate deployment step; that is noted as a production change.

## 15. Testcontainers with one shared container and table truncation

- **Chosen:** one PostgreSQL container per test run (an xUnit collection fixture); each test truncates the tables first. Tests in the collection run one at a time.
- **Alternatives:** a container per test class; the EF Core in-memory provider; SQLite.
- **Why:** tests run against the same database engine as production, so SQL translation, constraints and indexes are really exercised, while sharing the container keeps the run fast.

## 16. OpenAPI with the built-in generator and Swagger UI

- **Chosen:** `Microsoft.AspNetCore.OpenApi` to generate `/openapi/v1.json` and `Swashbuckle.AspNetCore.SwaggerUI` to show it at `/swagger`, enabled in every environment.
- **Alternatives:** Swashbuckle's generator; Scalar.
- **Why:** the built-in generator is the supported path from .NET 9 onwards, and Swagger UI is the viewer most people recognise. For a demo project, having the docs always available is more useful than hiding them outside Development.

## 17. Docker: multi-stage build, non-root user, health check without curl

- **Chosen:** build in the SDK image and run in the ASP.NET runtime image as the built-in non-root user. The container health check calls `/health` using bash's `/dev/tcp`, so no extra packages are installed.
- **Alternatives:** single-stage image; installing curl for the health check.
- **Why:** a smaller image with a smaller attack surface, and Compose can still wait for the API to be healthy (`docker compose up --wait`), which CI uses for its smoke test.

## 18. .NET 10 and central package management

- **Chosen:** .NET 10 (the current LTS) with EF Core 10 and Npgsql 10, versions pinned in `Directory.Packages.props`, nullable reference types on, warnings as errors.
- **Alternatives:** .NET 11 (a standard-term release); per-project package versions.
- **Why:** an LTS release gets the longest support, and one file for versions makes upgrades and vulnerability fixes a one-line change.

## 19. No authentication, so Compose only listens on this machine

- **Chosen:** the API has no login, and Docker Compose publishes both ports on `127.0.0.1` only.
- **Alternatives:** add API keys or JWT authentication; publish on every network interface (the Compose default).
- **Why:** it is a single-user demo. Anyone who can reach the port can edit the data, and the default database password is in the repository, so neither should be reachable from the network. Authentication is the first thing to add before hosting it.
