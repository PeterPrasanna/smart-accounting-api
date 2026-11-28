# ADR-001: Optimistic Concurrency for Invoice Aggregates

## Status

Accepted

## Context

Smart Accounting API manages invoices and financial transactions.

Multiple users may modify the same invoice concurrently, potentially causing inconsistent balances, lost updates or overpayments.

## Decision

Use optimistic concurrency control with SQL Server RowVersion and Entity Framework Core.

The Invoice aggregate includes a Revision property that changes whenever a business operation modifies the aggregate.

This ensures that modifications to invoice lines and payments also trigger an update of the aggregate root.

## Implementation

- SQL Server RowVersion as a concurrency token.
- Revision tracking on the Invoice aggregate.
- Transactional persistence through EF Core.
- DbUpdateConcurrencyException mapped to HTTP 409 Conflict.
- Integration tests using a real SQL Server instance through Testcontainers.

## Alternatives considered

- Pessimistic database locking.
- Serializable transaction isolation.
- Application-level distributed locking.

## Consequences

### Benefits

- Prevents lost updates.
- Protects invoice balance consistency.
- Avoids long-lived pessimistic locks.
- Supports concurrent API requests.
- Provides explicit conflict detection.

### Trade-offs

- Clients must handle HTTP 409 responses.
- Conflicting operations require reloading the aggregate before retrying.
- Additional aggregate root updates are required.
- Payment idempotency must be addressed separately.

## Validation strategy

Integration tests cover concurrent payments, concurrent partial payments and concurrent invoice line modifications.