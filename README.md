# PaymentPlatform

A RESTful payment platform API built with ASP.NET Core 10 Minimal API, Entity Framework Core 10, and SQLite.

## Running the Application

### With Docker (recommended)

```bash
docker compose up --build
```

API available at: `http://localhost:8080`  
API reference UI at: `http://localhost:8080/scalar/v1`

### Without Docker

```bash
cd src/PaymentPlatform.Api
dotnet run
```

Requires .NET 10 SDK installed locally.

## Running the Tests

```bash
dotnet test
```

No additional setup required. Tests run fully offline using an isolated in-memory SQLite database per test run.

## API Endpoints

### Cards

| Method | Endpoint | Description |
|---|---|---|
| POST | `/cards` | Create a new card |
| GET | `/cards/{cardId}/balance?currency=` | Get available balance in a specified currency |

### Transactions

| Method | Endpoint | Description |
|---|---|---|
| POST | `/cards/{cardId}/transactions` | Store a transaction against a card |
| GET | `/transactions/{id}?currency=` | Retrieve a transaction converted to a specified currency |

## Example Requests

**Create a card**
```json
POST /cards
{
  "name": "My Visa",
  "creditLimit": 5000
}
```

**Store a transaction**
```json
POST /cards/{cardId}/transactions
{
  "description": "Coffee",
  "transactionDate": "2024-10-01",
  "amount": 4.50
}
```

**Retrieve transaction in a currency**
```
GET /transactions/{id}?currency=Australia-Dollar
```

**Get card balance in a currency**
```
GET /cards/{cardId}/balance?currency=Euro Zone-Euro
```

## Currency Format

Currency values must match the `country_currency_desc` field from the Treasury Reporting Rates of Exchange API exactly. These are not ISO 4217 codes.

Common examples:

| Country | Value to use |
|---|---|
| Australia | `Australia-Dollar` |
| Eurozone | `Euro Zone-Euro` |
| United Kingdom | `United Kingdom-Pound` |
| Canada | `Canada-Dollar` |
| Japan | `Japan-Yen` |
| New Zealand | `New Zealand-Dollar` |
| Singapore | `Singapore-Dollar` |

Currency input is case-insensitive. `australia-dollar` and `AUSTRALIA-DOLLAR` are both normalised to `Australia-Dollar` automatically. `USD` is handled natively and does not call the Treasury API.

## Architecture

### Structure

Vertical slice architecture was chosen over traditional layered architecture given the scope of the problem. Each feature folder is self-contained and can be understood, modified, or tested in isolation without navigating across multiple projects or layers.

```
src/PaymentPlatform.Api/
  Common/         # Shared Result pattern, ApiResponse, CurrencyHelper
  Cards/          # Card creation, balance retrieval
  Transactions/   # Transaction storage, currency conversion
  Exchange/       # Treasury API client and exchange rate service
```

### Key Patterns

**Result pattern** - all service methods return `Result<T>` instead of throwing exceptions across boundaries. This makes error handling explicit and consistent throughout the codebase.

**Conversion at retrieval time** - amounts are always stored in USD. Currency conversion is performed at read time using the Treasury API. This avoids storing redundant converted values that could become stale.

**EF Core migrations on startup** - the database schema is created and migrated automatically when the application starts. No manual database setup is required.

### Tech Stack

| Concern | Choice |
|---|---|
| Framework | ASP.NET Core 10 Minimal API |
| ORM | Entity Framework Core 10 |
| Database | SQLite (embedded, no external dependency) |
| API documentation | Scalar via built-in ASP.NET Core OpenAPI |
| HTTP resilience | `Microsoft.Extensions.Http.Resilience` with standard retry policy |
| Testing | xUnit with `WebApplicationFactory` |

## Design Decisions

**SQLite over a server database** - the assessment requires no local tooling beyond Docker and the .NET SDK. SQLite is embedded and requires no additional container or configuration. It is appropriate for the scope of this assessment.

**Vertical slices over Clean Architecture** - adding a `Domain`, `Application`, and `Infrastructure` project split for four endpoints would be over-engineering for the time constraints. The current structure demonstrates the same separation of concerns with less ceremony.

**Treasury API base URL in configuration** - the URL is read from `appsettings.json` under `TreasuryApi:BaseUrl`. This allows environment-specific overrides without code changes and supports mocking in local development via `appsettings.Development.json` or Docker environment variables.

**HTTP resilience** - the Treasury API is an external dependency and treated as unreliable. The standard resilience handler adds automatic retries with exponential backoff for transient failures.

## Assumptions

**Default currency is USD** - the assessment does not specify a default currency. All monetary values (credit limit and transaction amounts) are stored in USD. The Treasury API provides rates relative to USD which makes conversion straightforward in any direction.

**No overdraft protection** - the assessment specifies that available balance is calculated as credit limit minus total transactions. It does not specify that transactions should be rejected when the limit is exceeded. The balance endpoint will report a negative value if total transactions exceed the credit limit.

**Transaction date validation** - transaction dates cannot be in the future. This is not explicitly stated in the requirements but is an obvious real-world constraint.

**Currency name format** - the Treasury API uses descriptive currency names rather than ISO 4217 codes. The API accepts case-insensitive input and normalises it to the correct format before calling the Treasury API.

**Exchange rate data availability** - the Treasury API publishes rates quarterly. Exchange rate lookups may fail for very recent dates if the latest quarter has not yet been published. Using a transaction date from the most recently completed quarter is recommended for testing.

## Known Limitations

**No authentication** - the API has no authentication or authorisation. This was not a requirement of the assessment.

**No overdraft enforcement** - as noted above, transactions are accepted regardless of available balance.

**No currency code validation** - the API does not validate whether a currency name exists in the Treasury dataset before calling the API. An unrecognised currency name will return a rate-not-found error rather than an explicit validation error.

**No concurrency protection** - the available balance calculation is not protected against concurrent transaction submissions. Under high concurrency, the balance could be inconsistent between reads and writes.

**External API unavailability** - if the Treasury API is unavailable after retries, the error surfaces as a rate-not-found message rather than explicitly indicating an external service failure.

**No pagination** - list endpoints were not required by the assessment and have not been implemented.

## What Would Be Added with More Time

- Authentication for endpoints.
- ISO 4217 currency code mapping to Treasury currency names so callers can use standard codes.
- Overdraft protection with a configurable policy per card.
- Concurrency-safe balance calculation using database-level locking.
- Response caching for exchange rates to reduce Treasury API calls.
- Pagination for any future list endpoints.
- Structured correlation IDs for request tracing across logs.
- A dedicated external API error type to distinguish Treasury API failures from missing data.