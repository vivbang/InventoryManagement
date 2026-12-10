# Service Boundaries and Data Ownership

## 1. Purpose

This document defines the proposed microservice boundaries for the InventoryManagement system.

The objective is to create independently deployable services with clear business responsibilities and independent data ownership.

## 2. Service boundaries

### Product Service

**Business responsibility:** Product catalogue management.

Owns:
- Product ID
- Product name and description
- Category
- Current catalogue price
- Product lifecycle

Does not own:
- Stock quantities
- Stock reservations
- Order details

### Inventory Service

**Business responsibility:** Stock and inventory management.

Owns:
- Total stock
- Available stock
- Reserved stock
- Stock adjustments
- Reservation lifecycle
- Stock release and confirmation

Does not own:
- Product catalogue pricing
- Customer orders

### Order Service

**Business responsibility:** Order management and order workflow coordination.

Owns:
- Order details
- Order items
- Product price snapshots
- Order status
- Saga orchestration state

The Order Service coordinates the order workflow but does not directly modify Product or Inventory data.

## 3. Database ownership

Each service owns its database.

| Service | Database |
|---|---|
| Product Service | ProductDb |
| Inventory Service | InventoryDb |
| Order Service | OrderDb |

Services must not directly access another service's database.

Initially, these databases may run on the same SQL Server instance. Logical ownership and access boundaries must still be enforced.

## 4. Important design principles

- Each service owns its business data.
- Services communicate through explicit APIs or messages.
- No shared domain entities or direct cross-service database access.
- Each service should be independently deployable.
- Internal database schema changes should not require other services to change.
- Cross-service workflows must account for distributed failures and eventual consistency.

## 5. Price snapshot

Product Service owns the current catalogue price.

When an order is created, Order Service stores the agreed product price as an order-item snapshot.

Subsequent catalogue price changes must not silently change existing orders.

## 6. Evolution strategy

The existing Inventory API will evolve into the Inventory Service.

Product Service and Order Service will be introduced as separate ASP.NET Core Web API projects.