# Inventory Management System — Architecture

## 1. Purpose

This document describes the current architecture of the Inventory Management System, the architectural decisions made so far, and the planned evolution toward a distributed e-commerce microservices architecture.

The project deliberately starts as a modular monolith before introducing independently deployable services.

The objective is to understand not only how to build microservices, but also why service boundaries, independent data ownership, asynchronous communication, and distributed failure handling matter.

## 2. Current architecture

### Architecture style: Modular monolith

The current system is a single ASP.NET Core Web API application.

Its code is separated into logical responsibilities:

- Contracts: API request and response models.
- Domain: business entities and invariants.
- Application: product operations and business workflows.
- Infrastructure: database access and persistence.

```mermaid
flowchart TD
    Client[HTTP Client]
    API[ASP.NET Core Inventory API]
    Contracts[Contracts / DTOs]
    Domain[Product Domain]
    Service[ProductService]
    EF[EF Core / DbContext]
    DB[(SQL Server)]
    KC[Keycloak]

    Client --> API
    API --> Contracts
    API --> Service
    Service --> Domain
    Service --> EF
    EF --> DB
    Client --> KC
    KC -. JWT .-> API
```

The API currently handles product management and stock reservations.

It is deployed as one application rather than independently deployable services.

## 3. Application design

### Domain model

The Product domain model contains:

- Id
- Name
- Price
- TotalStock
- ReservedStock
- Version

AvailableStock is calculated:

```csharp
AvailableStock = TotalStock - ReservedStock;
```

The domain model enforces business invariants, including valid prices and stock quantities.

### Application layer

`ProductService` contains product-related operations:

- Create product
- Retrieve product
- Retrieve products
- Update product
- Delete product
- Reserve stock

The service uses Entity Framework Core through an injected scoped DbContext.

### Persistence

SQL Server is the primary application database.

Entity Framework Core handles persistence and migrations.

The application uses asynchronous database operations and optimistic concurrency control.

## 4. API and error handling

The API exposes REST endpoints under:

```text
/api/v1/products
```

Implemented operations include:

| Method | Endpoint | Purpose |
|---|---|---|
| POST | /api/v1/products | Create product |
| GET | /api/v1/products | List products |
| GET | /api/v1/products/{id} | Retrieve product |
| PUT | /api/v1/products/{id} | Update product |
| DELETE | /api/v1/products/{id} | Delete product |
| POST | /api/v1/products/{id}/reservations | Reserve stock |

Request validation is implemented using FluentValidation.

Global exception handling and ProblemDetails provide consistent error responses.

## 5. Concurrency and data consistency

The application uses optimistic concurrency through the Product Version property.

EF Core maps Version as a concurrency token.

When two requests attempt to modify the same product concurrently:

1. Each request loads the current product version.
2. Each request attempts to update the product.
3. SQL Server checks the original version in the UPDATE condition.
4. The first successful update increments the version.
5. The second update detects that its original version no longer matches.
6. EF Core raises DbUpdateConcurrencyException.
7. The API returns HTTP 409 Conflict.

This prevents lost updates during concurrent stock reservations.

## 6. Authentication and authorization

Keycloak is used as the identity provider.

The ASP.NET Core API validates incoming JWT access tokens.

Validation includes:

- Issuer
- Audience
- Signature
- Token lifetime

Two realm roles are configured:

| Role | Access |
|---|---|
| inventory-user | View products |
| inventory-admin | View and manage products |

Authorization policies:

- CanViewProducts
- CanManageProducts

The API distinguishes between:

- 401 Unauthorized: missing or invalid authentication.
- 403 Forbidden: authenticated user lacks the required permission.

The current password-grant workflow is only for local testing.

## 7. Automated testing

The test project uses xUnit and ASP.NET Core WebApplicationFactory.

SQLite in-memory is used for isolated API integration testing.

Test coverage includes:

- Product domain rules.
- Product endpoint behavior.
- Validation and error responses.
- Authorization policies.
- Authentication behavior.

The last recorded test run passed 12 tests.

## 8. Container architecture

Docker Compose currently manages:

- Inventory API
- SQL Server
- Keycloak

```mermaid
flowchart TD
    Host[Host Machine]
    API[Inventory API Container]
    SQL[SQL Server Container]
    KC[Keycloak Container]
    Vol1[(SQL Data Volume)]
    Vol2[(Keycloak Data Volume)]

    Host --> API
    Host --> KC
    API --> SQL
    SQL --> Vol1
    KC --> Vol2
```

The API connects to SQL Server using the Docker Compose service name and internal network.

Named volumes preserve database and Keycloak data beyond container recreation.

The API uses a multi-stage Docker build to separate the SDK build environment from the ASP.NET Core runtime image.

## 9. Important architectural decisions

### Modular monolith before microservices

We chose to begin with a modular monolith to establish clear domain responsibilities and working business functionality before introducing distributed complexity.

### Optimistic concurrency

Stock reservations are subject to concurrent modification. Optimistic concurrency provides conflict detection without requiring pessimistic locks for every operation.

### Database access

The application uses a scoped DbContext. A DbContext is not shared across concurrent requests.

### Separate test database provider

SQLite in-memory isolates API tests from the development SQL Server instance.

### Containerized dependencies

Docker Compose provides a reproducible local environment for the API, SQL Server, and Keycloak.

## 10. Target architecture — planned microservices evolution

The following architecture is a future target, not the current implementation.

We plan to evolve the application into three independently deployable services.

```mermaid
flowchart TD
    Client[Web / Mobile Client]
    Gateway[API Gateway]
    Product[Product Service]
    Inventory[Inventory Service]
    Order[Order Service]
    DB1[(Product DB)]
    DB2[(Inventory DB)]
    DB3[(Order DB)]
    MQ[RabbitMQ]

    Client --> Gateway
    Gateway --> Product
    Gateway --> Inventory
    Gateway --> Order

    Product --> DB1
    Inventory --> DB2
    Order --> DB3

    Product <--> MQ
    Inventory <--> MQ
    Order <--> MQ
```

### Product Service

Responsibilities:

- Product catalogue.
- Product details.
- Product lifecycle.
- Product information ownership.

Owns its database.

### Inventory Service

Responsibilities:

- Total and available stock.
- Stock reservations.
- Reservation lifecycle.
- Stock adjustments.

Owns its database.

### Order Service

Responsibilities:

- Order creation.
- Order lifecycle.
- Order status.
- Coordination with Inventory Service.

Owns its database.

### API Gateway

The gateway will provide a single client-facing entry point.

YARP is a candidate implementation.

Responsibilities may include:

- Routing.
- Authentication integration.
- Cross-cutting request handling.
- Rate limiting where appropriate.

### Messaging

RabbitMQ will be introduced for asynchronous event communication.

Potential events:

- ProductCreated
- StockReserved
- StockReservationRejected
- OrderCreated
- OrderConfirmed
- OrderCancelled

Event contracts will be versioned and owned deliberately.

### Distributed consistency

A traditional database transaction cannot atomically commit changes across independent service databases.

We will explore:

- Eventual consistency.
- Saga orchestration and choreography.
- Compensating actions.
- Transactional Outbox.
- Idempotent consumers.
- Duplicate message handling.
- Retry and dead-letter strategies.

For example, if an order is created but inventory reservation fails, the system must execute a defined failure-handling or compensation workflow.

## 11. Production engineering roadmap

The future production architecture will introduce:

- Docker Compose for multi-service local development.
- Kubernetes for orchestration.
- OpenTelemetry for distributed tracing and metrics.
- Centralized structured logging.
- Correlation IDs.
- Liveness and readiness probes.
- Retries, timeouts and circuit breakers.
- CI/CD pipelines.
- Independent service deployment.

## 12. Architecture evolution principles

The project will follow these principles as it evolves:

1. Each service owns its business capability and data.
2. Services should be independently deployable.
3. Avoid direct access to another service's database.
4. Prefer synchronous communication when an immediate response is genuinely required.
5. Use asynchronous messaging when loose coupling and eventual consistency are appropriate.
6. Design consumers to tolerate duplicate message delivery.
7. Treat network failures as normal possibilities.
8. Make security and observability part of the architecture, not afterthoughts.
9. Introduce complexity only when there is a clear architectural reason.

## 13. Current status

| Capability | Status |
|---|---|
| Modular monolith | Implemented |
| REST API | Implemented |
| SQL Server persistence | Implemented |
| Optimistic concurrency | Implemented |
| Validation and error handling | Implemented |
| Automated testing | Implemented |
| Keycloak authentication | Implemented |
| Role-based authorization | Implemented |
| Docker Compose | Implemented |
| RabbitMQ | Planned |
| Multiple independent services | Planned |
| API Gateway | Planned |
| Database per service | Planned |
| Saga and Outbox | Planned |
| Kubernetes | Planned |
| Distributed tracing | Planned |

---

# Architecture

InventoryManagement is evolving from a modular monolith into a
microservices-based system.

## Target services

- Product Service
- Inventory Service
- Order Service

## Architecture documentation

- [Service Boundaries](docs/architecture/01-service-boundaries.md)
- [Communication Strategy](docs/architecture/02-communication-strategy.md)
- [Order Saga](docs/architecture/03-order-saga.md)

## Implementation status

The existing Inventory API is the starting point.
The independent microservices architecture is being developed incrementally.

**Document status:** Living architecture document. Update it as implementation decisions change and new milestones are completed.