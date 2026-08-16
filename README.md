# Movies API

A RESTful Movies API built with ASP.NET Core, Entity Framework Core, and SQL Server.

The project demonstrates more than basic CRUD operations. It includes DTO-based API contracts, validation, filtering, sorting, pagination, optimistic concurrency, centralized exception handling, health checks, OpenAPI documentation, and automated unit and integration testing.

## Technologies

- C#
- ASP.NET Core Web API
- .NET 9
- Entity Framework Core
- SQL Server
- JWT Bearer Authentication
- ASP.NET Core Rate Limiting
- xUnit
- Moq
- ASP.NET Core `WebApplicationFactory`
- OpenAPI
- Docker

## Features

### Movie Management

The API supports:

- Create movies
- Retrieve a movie by ID
- Retrieve paginated movie results
- Update movie information
- Soft delete movies
- Reactivate inactive movies

### Querying

The movie collection endpoint supports:

- Pagination
- Title filtering
- Rating filtering
- Release year filtering
- Active/inactive filtering
- Sorting
- Ascending and descending results

Example:

```http
GET /api/Movies?page=2&pageSize=10&title=Goonies
```

Pagination responses include:

```json
{
  "items": [],
  "page": 2,
  "pageSize": 10,
  "totalCount": 25,
  "totalPages": 3,
  "hasPreviousPage": true,
  "hasNextPage": true
}
```

## API Endpoints

| Method | Endpoint | Description |
|---|---|---|
| POST | `/api/auth/login` | Authenticate and obtain a JWT | No |
| GET | `/api/Movies` | Retrieve paginated and filtered movies |
| GET | `/api/Movies/{id}` | Retrieve a movie by ID |
| POST | `/api/Movies` | Create a movie |
| PUT | `/api/Movies/{id}` | Update a movie |
| DELETE | `/api/Movies/{id}` | Soft delete a movie |
| PATCH | `/api/Movies/{id}/reactivate` | Reactivate an inactive movie |
| GET | `/health` | API and database health check |

## DTO-Based API Contracts

Entity Framework entities are kept separate from the public API contract.

The API uses dedicated request and response DTOs including:

- `CreateMovieRequest`
- `UpdateMovieRequest`
- `MovieResponse`
- `MovieQueryRequest`
- `PagedResponse<T>`

This prevents database entities from becoming tightly coupled to the external API contract.

The general request flow is:

```text
HTTP Request
     ↓
Request DTO
     ↓
Controller
     ↓
Domain/EF Model
     ↓
Repository
     ↓
SQL Server
```

Responses follow the reverse path:

```text
SQL Server
     ↓
EF Model
     ↓
Controller
     ↓
Response DTO
     ↓
HTTP Response
```

## Validation

Request DTOs use validation rules to protect the API boundary.

Examples include:

- Required movie title
- Required rating
- Maximum title length
- Maximum rating length
- Valid release year range
- Valid pagination values

ASP.NET Core `[ApiController]` automatically returns `400 Bad Request` when request validation fails.

## Authentication

The Movies API is protected using JWT Bearer authentication.

Clients authenticate through:

```http
POST /api/auth/login
```

A successful login returns an access token and expiration time:

```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIs...",
  "expiresAt": "2026-08-16T12:00:00Z"
}
```

Protected requests send the token using the standard HTTP Authorization header:

```http
Authorization: Bearer <access-token>
```

The request pipeline validates:

- JWT signature
- Issuer
- Audience
- Token expiration
- User identity claims

The Movies controller uses `[Authorize]`, so requests without a valid access token return:

```http
401 Unauthorized
```

The authentication flow is:

```text
POST /api/auth/login
        ↓
Credentials validated
        ↓
JWT generated
        ↓
Client receives access token
        ↓
Authorization: Bearer <token>
        ↓
JWT authentication
        ↓
[Authorize]
        ↓
Movies API
```

The JWT contains a stable user identifier that can also be used by infrastructure such as the rate limiter.

The demo credentials and JWT signing key are stored using .NET User Secrets during development rather than being committed to source control.

> The built-in login implementation is intended for demonstrating JWT authentication. A production application would typically delegate credential management and token issuance to a dedicated identity provider.

## Rate Limiting

Protected API endpoints use ASP.NET Core rate limiting to protect the application from excessive request traffic.

Rate limiting is partitioned by the authenticated user's identity.

```text
User A
  ↓
JWT User ID
  ↓
Rate Limit Partition A

User B
  ↓
JWT User ID
  ↓
Rate Limit Partition B
```

Each authenticated user therefore receives an independent request quota rather than all users sharing one global limit.

The API uses a fixed-window rate limiter.

For example:

```text
Permit Limit: 100 requests
Window:       1 minute
```

When a user exceeds the configured limit, the API returns:

```http
429 Too Many Requests
```

The request pipeline is:

```text
HTTP Request
     ↓
JWT Authentication
     ↓
User Identity
     ↓
Per-User Rate Limiter
     ↓
Authorization
     ↓
Controller
```

The limiter uses the authenticated user's stable identifier as the partition key, allowing request limits to be enforced independently for each user.

## Optimistic Concurrency

The API uses SQL Server `rowversion` for optimistic concurrency control.

When a movie is retrieved, its current `RowVersion` is returned to the client.

The client sends that value when performing an update.

```text
Client A retrieves RowVersion A
Client B retrieves RowVersion A

Client A updates movie
        ↓
SQL Server generates RowVersion B

Client B attempts update with RowVersion A
        ↓
Concurrency conflict
        ↓
409 Conflict
```

This prevents one client from silently overwriting changes made by another client.

## Soft Delete

Movies are not physically deleted from the database.

```http
DELETE /api/Movies/{id}
```

sets:

```text
IsActive = false
```

Inactive movies can be restored using:

```http
PATCH /api/Movies/{id}/reactivate
```

This keeps lifecycle operations separate from normal movie updates.

## Duplicate Protection

The database contains a unique index protecting the combination of movie title and release year.

Duplicate database violations are handled by the global exception handler and translated into:

```http
409 Conflict
```

with a `ProblemDetails` response rather than exposing a SQL Server exception to the client.

## Global Exception Handling

The API uses ASP.NET Core `IExceptionHandler` for centralized exception handling.

The handler provides consistent `ProblemDetails` responses for conditions including:

- Optimistic concurrency conflicts
- Duplicate records
- Unexpected server errors

This avoids duplicating `try/catch` blocks throughout the controllers.

## Cancellation Tokens

Asynchronous controller and repository operations accept `CancellationToken`.

If a client disconnects or cancels an HTTP request, the cancellation can propagate through:

```text
HTTP Request
     ↓
Controller
     ↓
Repository
     ↓
EF Core
     ↓
SQL Server operation
```

This prevents unnecessary database work from continuing after the request is no longer needed.

## HTTP Status Codes

The API uses standard HTTP status codes including:

| Status | Meaning |
|---|---|
| `200 OK` | Request completed successfully |
| `201 Created` | Movie created successfully |
| `204 No Content` | Update/delete/reactivate completed successfully |
| `400 Bad Request` | Request or query validation failed |
| `401 Unauthorized` | Missing, invalid, or expired authentication token |
| `404 Not Found` | Movie does not exist |
| `409 Conflict` | Concurrency or duplicate record conflict |
| `429 Too Many Requests` | User exceeded the configured request rate |
| `500 Internal Server Error` | Unexpected server error |

## OpenAPI

The project uses ASP.NET Core OpenAPI support to generate the API contract.

When running in development:

```text
https://localhost:7165/openapi/v1.json
```

The OpenAPI document describes:

- Routes
- Query parameters
- Request DTOs
- Response DTOs
- Pagination responses
- Validation constraints
- HTTP response codes
- `ProblemDetails` error responses

## Health Checks

The API exposes:

```http
GET /health
```

The health check verifies both:

- The ASP.NET Core application is running
- SQL Server is reachable

A healthy application returns:

```text
Healthy
```

with:

```http
200 OK
```

## Testing

The project contains multiple levels of automated testing.

### Controller Unit Tests

Controller tests use xUnit and Moq.

These tests isolate the controller from the database by mocking `IMovieRepository`.

They verify behavior such as:

- Correct response types
- `404 Not Found`
- `201 Created`
- DTO mapping
- Repository interaction

### Repository Integration Tests

Repository integration tests execute against a dedicated SQL Server test database.

These tests verify actual EF Core and SQL Server behavior including:

- Create
- Retrieve
- Update
- Soft delete
- Reactivate
- Filtering
- Sorting
- Pagination
- `rowversion` generation
- Optimistic concurrency

The test database is reset between tests to provide predictable test data.

Database integration tests are placed in a non-parallel test collection to prevent tests from modifying shared test data simultaneously.

### Full API Integration Tests

The API is also tested through ASP.NET Core `WebApplicationFactory`.

These tests send real HTTP requests through the application:

```text
HttpClient
    ↓
ASP.NET Core Middleware
    ↓
Routing
    ↓
Model Binding
    ↓
Validation
    ↓
Controller
    ↓
Repository
    ↓
Entity Framework Core
    ↓
SQL Server
```

The integration suite verifies scenarios including:

- Login and JWT token generation
- Unauthorized access returning `401`
- Authenticated access to protected endpoints
- Successful movie creation
- Database persistence
- Invalid requests returning `400`
- Missing resources returning `404`
- Duplicate movies returning `409`
- Stale `RowVersion` updates returning `409`
- Soft delete
- Reactivation
- Pagination and pagination metadata

Protected API integration tests authenticate through the actual `/api/auth/login` endpoint and attach the returned JWT as a Bearer token. This allows the tests to exercise the same authentication pipeline used by real API clients.

The API integration tests replace the normal database registration with the dedicated test database to ensure automated tests never modify the normal application database.

## Running the Tests

From the solution directory:

```bash
dotnet test
```

The full test suite includes:

```text
Controller Unit Tests
        +
Repository Integration Tests
        +
Full HTTP API Integration Tests
```

## Database

The application uses SQL Server with Entity Framework Core.

The movie table includes fields for:

- Movie ID
- Title
- Rating
- Release year
- Active status
- Row version

`RowVersion` is generated by SQL Server and used as the EF Core concurrency token.

A unique index on movie title and release year prevents duplicate movies.

## Docker

The API and SQL Server can be run using Docker.

The development environment has been tested with:

- ASP.NET Core API container
- SQL Server 2022 container
- SQL Server database restore into the container
- Container-to-container SQL Server communication

Example API port mapping:

```text
localhost:5000 → container:8080
```

## Architecture

The API follows a layered request flow:

```text
Client
  ↓
HTTPS
  ↓
JWT Authentication
  ↓
Per-User Rate Limiting
  ↓
Authorization
  ↓
ASP.NET Core Controller
  ↓
DTO Mapping
  ↓
Repository Interface
  ↓
Repository Implementation
  ↓
Entity Framework Core
  ↓
SQL Server
```

Cross-cutting concerns such as exception handling and health monitoring are handled outside of individual controllers.

## Design Decisions

Several decisions were intentionally made to keep responsibilities separated:

**DTOs instead of exposing EF entities**

The database model can change without automatically changing the external API contract.

**Repository abstraction**

Controllers depend on `IMovieRepository` rather than directly depending on EF Core database operations.

**Soft delete**

Movie records remain available for historical or administrative purposes.

**Dedicated reactivate endpoint**

Activation state is treated as a lifecycle operation rather than a normal property update.

**Optimistic concurrency**

`rowversion` protects against lost updates without requiring long-running database locks.

**Global exception handling**

Expected infrastructure exceptions are translated into consistent HTTP responses in one location.

**Database-enforced uniqueness**

SQL Server remains the final authority for duplicate protection, avoiding race conditions that could occur with application-only duplicate checks.

**Multiple levels of automated testing**

Unit tests provide fast isolated feedback while integration tests verify actual EF Core, SQL Server, and HTTP pipeline behavior.

## Project Goal

This project demonstrates how a straightforward CRUD API can be evolved into a more production-style ASP.NET Core application.

The focus is not simply implementing endpoints, but applying patterns commonly used in enterprise .NET development:

- Clear API contracts
- Separation of concerns
- Validation
- JWT authentication and authorization
- Secure development secret management
- Per-user rate limiting
- Error handling
- Optimistic concurrency protection
- Database integrity
- Asynchronous programming and cancellation
- Health monitoring
- OpenAPI documentation
- Automated unit and integration testing
- Containerization