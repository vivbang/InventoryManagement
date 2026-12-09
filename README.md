# Inventory Management System

A .NET 10 backend project that starts as a production-minded modular monolith and evolves into a distributed e-commerce microservices system.

The project focuses on practical backend engineering, database design, API security, distributed systems, messaging, containerization, and cloud-native deployment.

## Project goals

- Build RESTful APIs using ASP.NET Core.
- Apply clean domain and application design principles.
- Implement secure authentication and role-based authorization.
- Understand database transactions and concurrency.
- Build automated integration and unit tests.
- Learn distributed systems and microservices through practical implementation.
- Deploy and operate services using Docker and Kubernetes.

## Current technology stack

| Area | Technology |
|---|---|
| Language | C# |
| Framework | .NET 10 / ASP.NET Core |
| API style | REST |
| Database | Microsoft SQL Server |
| ORM | Entity Framework Core |
| Validation | FluentValidation |
| Authentication | Keycloak / JWT Bearer |
| Authorization | Role-based policies |
| Testing | xUnit, ASP.NET Core WebApplicationFactory |
| Test database | SQLite in-memory |
| Containers | Docker, Docker Compose |
| Version control | Git / GitHub |

## Current architecture

The application is currently a **modular monolith**.

The API, domain logic, and persistence code are organized into logical areas but are deployed as one application.

```text
InventoryManagement/
│
├── Inventory.Api/
│   ├── Contracts/
│   │   └── Products/
│   ├── Domain/
│   ├── Application/
│   │   └── Products/
│   ├── Infrastructure/
│   │   └── Persistence/
│   ├── Migrations/
│   ├── Program.cs
│   ├── Dockerfile
│   └── Inventory.Api.csproj
│
├── Inventory.Api.Tests/
│   ├── Infrastructure/
│   ├── Products/
│   ├── Authorization/
│   └── Inventory.Api.Tests.csproj
│
├── compose.yaml
├── .env
├── .gitignore
└── InventoryManagement.slnx
```

## Implemented functionality

### REST API

- Create products.
- Retrieve a product by ID.
- Retrieve all products.
- Update product information.
- Delete products.
- Reserve stock.

### Domain and database

- Product domain model with business-rule validation.
- Entity Framework Core with SQL Server.
- Database migrations.
- Asynchronous database operations.
- Optimistic concurrency using a version property.
- Stock reservation conflict handling.
- Preservation of reserved stock during product updates.

### Validation and error handling

- FluentValidation for request validation.
- Global exception handling.
- ProblemDetails responses.
- Appropriate HTTP status codes for validation, missing resources, and conflicts.

### Authentication and authorization

- Keycloak identity provider.
- JWT Bearer authentication.
- JWT issuer, audience, signature, and lifetime validation.
- `inventory-user` and `inventory-admin` roles.
- `CanViewProducts` and `CanManageProducts` authorization policies.
- Protected product endpoints.

### Logging

- Structured application logging using `ILogger`.
- ASP.NET Core and EF Core logging.
- Container log inspection through Docker Compose.

### Automated testing

- xUnit test project.
- API integration tests.
- Domain tests.
- Authorization tests.
- SQLite in-memory database for integration testing.

The last recorded test run passed 12 tests.

### Docker

- Multi-stage Dockerfile.
- SQL Server running in a container.
- API and database orchestrated through Docker Compose.
- Persistent SQL Server volume.
- Keycloak container with persistent data.
- Container restart policies.
- Versioned API images.

## Running the project

### Prerequisites

- .NET 10 SDK
- Docker Desktop
- Git

### Run locally

From the solution root:

```bash
cd Inventory.Api
dotnet restore
dotnet run --urls http://localhost:5020
```

API base URL:

```text
http://localhost:5020
```

Health endpoint:

```text
http://localhost:5020/health
```

### Run with Docker Compose

Configure your local `.env` file with the required development credentials.

Do not commit `.env` or real credentials to GitHub.

From the solution root:

```bash
docker compose up -d --build
```

The API is exposed at:

```text
http://localhost:8080
```

Keycloak is exposed at:

```text
http://localhost:8081
```

Stop containers:

```bash
docker compose down
```

The named database volumes are preserved by this command. Avoid `docker compose down -v` unless you intentionally want to delete the persistent volumes.

### Run automated tests

From the solution root:

```bash
dotnet test
```

## Security notes

Keycloak is configured for local development.

The current test-token workflow uses Direct Access Grants (password grant) to simplify manual testing. This is not the recommended flow for production applications. Production user-facing applications should use Authorization Code Flow with PKCE.

Development credentials must remain outside source control.

## Known technical debt

- NuGet vulnerability warnings remain under investigation.
- Database transaction and isolation-level scenarios need further exploration.
- Production-grade resilience and service-to-service security are not yet implemented.

## Roadmap

### Phase 1 — Production-ready API

- [x] REST API and domain logic
- [x] EF Core and SQL Server
- [x] Optimistic concurrency
- [x] Global exception handling and ProblemDetails
- [x] Request validation
- [x] JWT authentication and authorization
- [x] Automated tests
- [ ] Deeper transaction and isolation-level scenarios
- [ ] NuGet vulnerability cleanup

### Phase 2 — Distributed systems fundamentals

- [ ] HTTP communication between services
- [ ] Synchronous vs asynchronous communication
- [ ] Service boundaries and database ownership
- [ ] RabbitMQ / message broker integration
- [ ] Event-driven architecture
- [ ] Eventual consistency
- [ ] Outbox pattern
- [ ] Saga pattern and distributed failure handling

### Phase 3 — Microservices implementation

- [ ] Product Service
- [ ] Inventory Service
- [ ] Order Service
- [ ] Independent database ownership
- [ ] Inter-service communication
- [ ] API Gateway
- [ ] Idempotency and duplicate message handling

### Phase 4 — Production engineering

- [ ] Multi-service Docker Compose environment
- [ ] Kubernetes fundamentals
- [ ] Centralized logging
- [ ] Distributed tracing and metrics
- [ ] Health and readiness checks
- [ ] Retries, timeouts, and circuit breakers
- [ ] CI/CD and deployment

## Learning philosophy

Rather than building isolated tutorials, this project evolves incrementally from a modular monolith into a small e-commerce microservices system.

Each milestone is implemented, tested, reviewed, and committed to GitHub.

The emphasis is on understanding architectural decisions, trade-offs, failure scenarios, and production engineering practices.