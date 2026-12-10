# Inter-Service Communication Strategy

## 1. Purpose

Define how the Product, Inventory and Order services communicate.

## 2. Communication choices

The architecture uses synchronous HTTP and asynchronous messaging.

### Synchronous HTTP

Used when an immediate response is required.

Initial use case:
- Order Service requests product information and the current price from Product Service.

### Asynchronous messaging

RabbitMQ will be used for communication that does not require the sender to wait for processing to finish.

Initial use case:
- Order Service publishes a stock reservation command.
- Inventory Service processes the command.
- Inventory Service publishes a success or rejection event.

## 3. Initial message contracts

### ReserveStock command

```csharp
public record ReserveStock(
    Guid OrderId,
    Guid ProductId,
    int Quantity,
    Guid CorrelationId
);
```

### StockReserved event

```csharp
public record StockReserved(
    Guid OrderId,
    Guid ProductId,
    int Quantity,
    Guid CorrelationId
);
```

### StockReservationRejected event

```csharp
public record StockReservationRejected(
    Guid OrderId,
    Guid ProductId,
    string Reason,
    Guid CorrelationId
);
```

## 4. Reliability considerations

The implementation will address:

- Message delivery and acknowledgement.
- Duplicate message processing.
- Idempotent consumers.
- Retry policies.
- Dead-letter queues.
- Correlation IDs and message tracing.
- Transactional Outbox pattern.

## 5. Consistency

Each service maintains its own transactional consistency.

Cross-service workflows use eventual consistency. Services may temporarily have different views of a business operation while messages are being processed.

No distributed database transaction will be used to coordinate the services.