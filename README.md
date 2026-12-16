# NetLMS

[![CI](https://github.com/nimbusphagia/NetLMS/actions/workflows/ci.yml/badge.svg)](https://github.com/nimbusphagia/NetLMS/actions/workflows/ci.yml)

A library management backend in .NET 10 and SQL Server, rewritten from a
Spring Boot original. Both backends expose the same HTTP API, and the same
acceptance suite passes against each of them.

- Original backend (Spring Boot, PostgreSQL): [RedBibliotecaria_Api](https://github.com/nimbusphagia/RedBibliotecaria_Api)
- Angular frontend, which runs on either backend: [Red-Bibliotecas](https://github.com/nimbusphagia/Red-Bibliotecas)

## Background

Red Bibliotecaria began as an MVP for a library services team that manages the
libraries of several schools and other institutions. It handles a shared
catalog, inventory, spine labels, loans and reader reputation, with each
organization's data kept separate. The project is currently on hold for
reasons unrelated to the software.

With the business rules already settled, the domain made a good basis for an
in-depth .NET project: the rewrite could focus entirely on the platform and on
how .NET and Spring solve the same problems. The
[original README](https://github.com/nimbusphagia/RedBibliotecaria_Api#readme)
describes the domain in detail.

## Verifying parity

`tests/Acceptance.Tests` uses only HTTP and is independent of both
implementations. Given a `BASE_URL`, it drives the API the way the frontend
does, with separate session and CSRF cookies per account. Its 98 cases cover
role permissions, isolation between organizations and institutions, and the
business rules of every module; 16 more run only against a backend in demo
mode. Assertions check status codes, error `code`s and resulting state, never
message text.

The suite was written against the Spring backend first, and each phase of the
rewrite was complete only once its part passed against .NET. CI builds the
Docker image, starts it with Compose and runs the suite against it.

## Matching Spring's API contract

The Angular client relies on behavior that ASP.NET Core doesn't provide out of
the box:

| Topic | Spring | ASP.NET Core default | NetLMS |
| --- | --- | --- | --- |
| Errors | `problem+json` with a `code` | ProblemDetails, no `code` | An `IExceptionHandler` maps typed exceptions to codes; other error statuses get a code too |
| Validation | `errors: {field: "message"}` | `errors: {Field: ["..."]}` | An action filter runs FluentValidation and returns one message per field, keyed by its JSON name |
| 401 / 403 | `problem+json` | Redirects to `/Account/Login` | An `IAuthorizationMiddlewareResultHandler` returns problem details; a 403 names the minimum role required |
| Paging | `{content, page: {size, number, totalElements, totalPages}}` | None | `PagedResponse<T>` with the same shape, zero-based pages |
| Sorting | `?sort=title,desc`, 400 on unknown fields | None | Per-endpoint allowlists of sort fields, translated to LINQ |
| Enums | `SNAKE_CASE` strings | Numbers | A global JSON converter and a model binder for query parameters |
| Dates | ISO 8601 with `Z` | No `Z` unless the value is UTC | A converter that always writes UTC |
| CSRF | `XSRF-TOKEN` cookie, `X-XSRF-TOKEN` header | Different names | Antiforgery configured with Angular's names |

## Porting the SQL from PostgreSQL to T-SQL

Most queries are LINQ, but reader reputation and open-loan counts are
set-based SQL that Spring keeps in three views.

- **Views became inline table-valued functions that take `@now`.** The original
  views call `now()`, so the database decides when a loan is overdue. Passing
  the time in lets the app's `TimeProvider` decide instead, and integration
  tests advance a `FakeTimeProvider` rather than wait days. EF Core maps the
  functions with `HasDbFunction`, so services still query them with LINQ.
- **Postgres syntax with no T-SQL equivalent.** `COUNT(*) FILTER (WHERE …)`
  became `COUNT(CASE WHEN … END)`, and `interval '12 months'` became `DATEADD`.
- **`jsonb` and accent-insensitive search.** Label layouts are plain JSON text
  handled by an EF Core value converter, and the queries that read inside
  Spring's `jsonb` with `jsonb_each` and `->>` became LINQ plus checks in C#.
  Instead of `lower()` and `unaccent`, the `Latin1_General_100_CI_AI` collation
  makes searches and unique indexes ignore case and accents.

## Other differences from the Spring version

| | Spring | .NET |
| --- | --- | --- |
| Structure | One package per module | Clean Architecture in four projects, modules as folders, boundaries enforced by architecture tests |
| Schema | Flyway with hand-written SQL | EF Core code-first migrations |
| Sessions | Spring Session JDBC | ASP.NET Core Identity cookies; the security stamp is checked on every request, so revoked sessions end immediately |
| Concurrency | JPA `@Version` | `rowversion` on every domain entity; when a rule spans several rows, the operation also updates their parent (a new loan touches the reader) |
| Cross-module events | `ApplicationEvent` | Direct calls to the owning module's interface, in the same transaction |
| PDF | PDFBox with Helvetica | QuestPDF with an embedded font that covers characters outside Latin-1 |
| Sample data | SQL scripts | A console app that replays a school year through the application's services |

Each module has application services (`LoanService`, `CopyService`, …), with
no MediatR, CQRS or generic repositories: `DbContext` is the unit of work, and
controllers only bind, authorize and call a service.

```
src/
  NetLMS.Domain/          Entities and domain rules, no dependencies
  NetLMS.Application/     Services per module, DTOs, validators, IAppDbContext
  NetLMS.Infrastructure/  EF Core context, configurations and migrations, Identity, PDF
  NetLMS.Api/             Controllers, authorization, error handling, demo mode
tools/
  NetLMS.DemoSeed/        Loads the sample data
tests/
  Acceptance.Tests/       HTTP flows against any backend
  Api.IntegrationTests/   In-memory API against SQL Server in a container
  Architecture.Tests/     Dependency rules between layers and modules
```

**Stack:** .NET 10, ASP.NET Core, EF Core 10, SQL Server 2025, Identity,
FluentValidation, QuestPDF, Serilog, OpenAPI with Scalar; xUnit v3,
Testcontainers, Shouldly and NetArchTest for tests.

## Running locally

Requires Docker. Copy the environment file, set the passwords and start the
stack:

    cp .env.example .env
    docker compose up --build

The API runs on `http://localhost:8080`, with API docs at `/scalar`. Startup
applies the migrations and creates the first organization and owner account
from `.env`.

To load sample data (two schools with libraries, catalog, labelled copies,
readers and a year of loans) while the database is up:

    ConnectionStrings__Default="Server=localhost;Database=NetLMS;User Id=sa;Password=<MSSQL_SA_PASSWORD>;TrustServerCertificate=True" \
    Owner__Password=<OWNER_PASSWORD> \
    dotnet run --project tools/NetLMS.DemoSeed

Sample accounts: `sanmartin.bibliotecario`, `sanmartin.staff`,
`santarosa.bibliotecario` and `santarosa.staff`, password `password123`.

## Tests

    dotnet test --project tests/Architecture.Tests
    dotnet test --project tests/Api.IntegrationTests
    BASE_URL=http://localhost:8080 dotnet test --project tests/Acceptance.Tests

Integration tests start their own SQL Server with Testcontainers. The
acceptance suite needs a running backend with `REGISTRATION_OPEN=true`; its
demo cases also need `DEMO_USERNAME` set and the backend in demo mode with the
sample data loaded.

## Demo mode

With `DEMO_ENABLED=true`, visitors sign in as `DEMO_USERNAME` through
`POST /api/auth/demo`, without a password. Actions that could lock other
visitors out or change shared settings return `403 DEMO_RESTRICTED`, and
per-address rate limits cap requests, writes and demo sign-ins. An optional
nightly workflow resets the database and reloads the sample data.

## Limitations

- In Docker, the API connects as `sa`, while the Spring version separates the
  migration owner from a read-write application user.
- Demo rate limits trust `X-Forwarded-For`, so they depend on how the hosting
  proxy forwards the client address.

## Development

Developed with Claude Code from a phased plan. Scope and design decisions, such
as leaving out MediatR and keeping revocable cookie sessions instead of JWT,
were set before implementation, every phase was reviewed, and a phase was
complete only once the acceptance suite passed against .NET.
