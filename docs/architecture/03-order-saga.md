# Order Processing - Saga Orchestration

## 1. Purpose

The Order Service will coordinate the order lifecycle using the Saga orchestration pattern.

The Saga coordinates business operations across independently managed services without relying on a single distributed database transaction.

## 2. Participants

- Order Service: Saga orchestrator.
- Product Service: Supplies product details and current price.
- Inventory Service: Manages stock reservations.
- RabbitMQ: Asynchronous message transport.

Payment Service may be introduced in a later iteration.

## 3. Initial order workflow

1. Customer submits an order through the Order Service HTTP API.
2. Order Service retrieves product details and current price from Product Service.
3. Order Service creates an order with Pending status and stores price snapshots.
4. Order Service publishes a ReserveStock command.
5. Inventory Service processes the reservation.
6. Inventory Service publishes either StockReserved or StockReservationRejected.
7. Order Service consumes the result and updates the order status.

## 4. Initial order states

- Pending
- Confirmed
- Rejected

Additional states such as Cancelled and PaymentFailed will be introduced when the workflow is extended.

## 5. Failure handling

If stock reservation is rejected, the Order Service marks the order as Rejected.

If a later operation fails after a previous operation succeeded, the Saga may execute a compensating action.

Example:
- Inventory reservation succeeds.
- Payment fails.
- Order Service requests Inventory Service to release the reservation.
- Order Service updates the order to a suitable failure or cancellation state.

A compensating action is a new business operation, not a rollback of another service's database transaction.

## 6. Saga implementation approach

We will initially implement orchestration.

The Order Service will maintain the Saga state and coordinate the participating services through commands and events.

## 7. Reliability requirements

The implementation will progressively introduce:

- Transactional Outbox.
- Idempotent message processing.
- Retry and dead-letter handling.
- Correlation IDs.
- Timeout handling.
- Compensation and recovery logic.

## 8. Implementation status

This document describes the planned architecture. The Saga workflow and its reliability mechanisms will be implemented and verified incrementally.