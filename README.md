# Smart Accounting API
[![CI](https://github.com/PeterPrasanna/smart-accounting-api/actions/workflows/ci.yml/badge.svg)](https://github.com/PeterPrasanna/smart-accounting-api/actions/workflows/ci.yml)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)
![C#](https://img.shields.io/badge/Language-C%23-239120)
![SQL Server](https://img.shields.io/badge/SQL%20Server-2022-CC2927)
![Docker](https://img.shields.io/badge/Docker-Enabled-2496ED)
![Architecture](https://img.shields.io/badge/Architecture-Clean-blue)
![Tests](https://img.shields.io/badge/Tests-xUnit-brightgreen)
![API](https://img.shields.io/badge/API-REST-blue)

A production-oriented accounting REST API built with **.NET 10, ASP.NET Core, Clean Architecture, Entity Framework Core and SQL Server**.

The project demonstrates modern backend engineering practices through a realistic accounting domain, with business rule enforcement, secure authentication, optimistic concurrency, automated testing and CI/CD.

## Project Objectives

- Design a maintainable and scalable backend architecture.
- Separate business logic from infrastructure concerns.
- Implement realistic accounting workflows.
- Ensure data consistency and transactional integrity.
- Secure API endpoints with JWT and role-based authorization.
- Automate testing, containerization and software delivery.

## Technology Stack

| Category | Technology |
|---|---|
| Language | C# |
| Framework | .NET 10 / ASP.NET Core |
| Architecture | Clean Architecture |
| ORM | Entity Framework Core 10 |
| Database | SQL Server 2022 |
| Authentication | ASP.NET Core Identity / JWT |
| Authorization | Role-Based Access Control |
| API Documentation | Swagger / OpenAPI |
| Unit Testing | xUnit / Moq |
| Integration Testing | Testcontainers / WebApplicationFactory |
| Code Coverage | Coverlet / ReportGenerator |
| Containerization | Docker / Docker Compose |
| CI/CD | GitHub Actions |
| Container Registry | GitHub Container Registry (GHCR) |

## Architecture

The application follows Clean Architecture principles, separating domain logic, application use cases, infrastructure implementations and API concerns.

```mermaid
flowchart TD
    Client[API Consumer]
    API[Accounting.Api]
    Application[Accounting.Application]
    Infrastructure[Accounting.Infrastructure]
    Domain[Accounting.Domain]
    DB[(SQL Server)]

    Client --> API
    API --> Application
    API --> Infrastructure
    Infrastructure --> Application
    Infrastructure --> Domain
    Application --> Domain
    Infrastructure --> DB
```

### Domain Layer

Contains the core business model and business rules.

- Entities and aggregates
- Invoice lifecycle management
- Payment validation
- VAT calculation
- Domain exceptions
- Business invariants

The domain layer is independent of external frameworks and infrastructure.

### Application Layer

Coordinates business use cases.

- Application services
- Repository interfaces
- Data Transfer Objects
- Request validation
- Pagination and filtering
- Unit of Work abstraction

### Infrastructure Layer

Provides technical implementations.

- Entity Framework Core
- SQL Server persistence
- Repository implementations
- Database migrations
- ASP.NET Core Identity
- JWT token generation
- Development data seeding
- Optimistic concurrency control

### API Layer

Exposes application functionality through REST endpoints.

- ASP.NET Core controllers
- Dependency injection
- Authentication and authorization
- Swagger documentation
- Global exception handling
- RFC 7807-style Problem Details
- Database health checks

## Project Structure

```text
smart-accounting-api/
├── .github/
│   └── workflows/
│       ├── ci.yml
│       └── release.yml
├── docs/
│   ├── adr/
│   └── TROUBLESHOOTING.md
├── src/
│   ├── Accounting.Domain/
│   ├── Accounting.Application/
│   ├── Accounting.Infrastructure/
│   └── Accounting.Api/
├── tests/
│   ├── Accounting.UnitTests/
│   └── Accounting.IntegrationTests/
├── .dockerignore
├── .env.example
├── .gitignore
├── Dockerfile
├── docker-compose.yml
├── dotnet-tools.json
├── SmartAccounting.sln
└── README.md
```

## Core Features

### Customer Management

- Create, retrieve, update and delete customers.
- Validate email addresses and SIRET format.
- Search customers.
- Paginate customer collections.
- Prevent deletion of customers associated with invoices.

### Invoice Management

- Create draft invoices.
- Add and remove invoice lines.
- Calculate amounts excluding tax, VAT and total amounts.
- Issue invoices.
- Register partial and full payments.
- Cancel draft invoices.
- Filter invoices by status, customer, invoice number and due date.
- Prevent invalid invoice state transitions.

### Invoice Lifecycle

```mermaid
stateDiagram-v2
    [*] --> Draft
    Draft --> Issued: Issue invoice
    Draft --> Cancelled: Cancel
    Issued --> PartiallyPaid: Partial payment
    Issued --> Paid: Full payment
    PartiallyPaid --> PartiallyPaid: Additional payment
    PartiallyPaid --> Paid: Remaining balance paid
    Paid --> [*]
    Cancelled --> [*]
```

### Business Rules

- An invoice must belong to an existing customer.
- Invoice numbers must be unique.
- An invoice must contain at least one line before being issued.
- Issued invoices cannot be modified.
- Payments must have a positive amount.
- Payments cannot exceed the outstanding balance.
- Draft and cancelled invoices cannot receive payments.
- Only draft invoices can be cancelled.
- Monetary amounts are calculated using decimal arithmetic.
- VAT is rounded at invoice-line level.

## Security

Authentication is implemented using ASP.NET Core Identity and JWT Bearer tokens.

### Role-Based Access Control

| Operation | Admin | Accountant | Reader |
|---|---|---|---|
| Read customers | Yes | Yes | Yes |
| Create/update customers | Yes | Yes | No |
| Delete customers | Yes | No | No |
| Read invoices | Yes | Yes | Yes |
| Create/update invoices | Yes | Yes | No |
| Register payments | Yes | Yes | No |
| Register users | Yes | No | No |

Additional security features include:

- Password hashing
- Password complexity requirements
- Account lockout
- JWT expiration
- Token signature validation
- Environment-based secret management
- Restricted access to protected endpoints

## Optimistic Concurrency

Concurrent invoice modifications are protected using SQL Server RowVersion and an aggregate revision property.

This mechanism detects conflicting operations, including concurrent payments and invoice-line modifications.

```mermaid
sequenceDiagram
    participant A as Client A
    participant B as Client B
    participant DB as SQL Server

    A->>DB: Read invoice
    B->>DB: Read same invoice
    A->>DB: Update with original RowVersion
    DB-->>A: Update successful
    B->>DB: Update with stale RowVersion
    DB-->>B: Concurrency conflict
    Note over B: API maps conflict to HTTP 409
```

The architectural decision is documented in [ADR 001](docs/adr/001-optimistic-concurrency.md).

## API Endpoints

### Authentication

| Method | Endpoint | Description |
|---|---|---|
| POST | /api/v1/auth/login | Authenticate a user |
| POST | /api/v1/auth/register | Register a user |
| GET | /api/v1/auth/me | Retrieve current user |

### Customers

| Method | Endpoint | Description |
|---|---|---|
| GET | /api/v1/customers | List customers |
| GET | /api/v1/customers/{id} | Retrieve customer |
| POST | /api/v1/customers | Create customer |
| PUT | /api/v1/customers/{id} | Update customer |
| DELETE | /api/v1/customers/{id} | Delete customer |

### Invoices and Payments

| Method | Endpoint | Description |
|---|---|---|
| GET | /api/v1/invoices | List invoices |
| GET | /api/v1/invoices/{id} | Retrieve invoice |
| POST | /api/v1/invoices | Create draft invoice |
| POST | /api/v1/invoices/{id}/lines | Add invoice line |
| DELETE | /api/v1/invoices/{id}/lines/{lineId} | Remove invoice line |
| POST | /api/v1/invoices/{id}/issue | Issue invoice |
| POST | /api/v1/invoices/{id}/payments | Register payment |
| GET | /api/v1/invoices/{id}/payments | List payments |
| POST | /api/v1/invoices/{id}/cancel | Cancel draft invoice |

### Monitoring

| Method | Endpoint | Description |
|---|---|---|
| GET | /health | Application and database health |
| GET | /api/v1/status | Application status |

## Getting Started

### Prerequisites

- Docker Desktop with Linux containers
- Git
- .NET 10 SDK for local development

### Clone the Repository

```bash
git clone https://github.com/PeterPrasanna/smart-accounting-api.git
cd smart-accounting-api
```

### Configure Environment Variables

On Windows PowerShell:

```powershell
Copy-Item .env.example .env
```

Edit the `.env` file and configure strong, unique values for:

- MSSQL_SA_PASSWORD
- JWT_SECRET_KEY
- SEED_ADMIN_EMAIL
- SEED_ADMIN_PASSWORD

The JWT secret must contain at least 32 bytes. Do not use the example credentials in a production environment.

The `.env` file must never be committed to Git.

### Start the Application

```bash
docker compose -f docker-compose.yml up -d --build
```

Check the running containers:

```bash
docker compose -f docker-compose.yml ps
```

The development environment automatically applies database migrations and initializes demonstration data and the configured administrator account.

### Access the Application

| Service | URL |
|---|---|
| Swagger UI | http://localhost:5000/swagger |
| Health Check | http://localhost:5000/health |
| API Status | http://localhost:5000/api/v1/status |

### Stop the Application

```bash
docker compose -f docker-compose.yml down
```

Database data is preserved in a Docker volume.

## API Usage Examples

### Authenticate

POST `/api/v1/auth/login`

```json
{
  "email": "admin@smartaccounting.local",
  "password": "YOUR_CONFIGURED_PASSWORD"
}
```

Use the returned access token in the Authorization header:

```text
Authorization: Bearer YOUR_ACCESS_TOKEN
```

### Create a Customer

POST `/api/v1/customers`

```json
{
  "name": "Tech Consulting