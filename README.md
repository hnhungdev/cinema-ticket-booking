# 🎬Cinema Ticket Booking System

![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![React](https://img.shields.io/badge/React-19-61DAFB?style=for-the-badge&logo=react&logoColor=black)
![SQL Server](https://img.shields.io/badge/SQL%20Server-2019-CC292B?style=for-the-badge&logo=microsoftsqlserver&logoColor=white)
![Redis](https://img.shields.io/badge/Redis-6.2-DC382D?style=for-the-badge&logo=redis)
![Docker](https://img.shields.io/badge/Docker-29-2496ED?style=for-the-badge&logo=docker)

> A full-stack movie ticket booking platform built with **.NET 8**, **SQL Server**, and **React 19**, designed to demonstrate production-oriented Clean Architecture, Domain-Driven Design, CQRS, real-time communication, and containerized development.

---

## 📖 Table of Contents

* [📌 Overview](#-overview)
* [🚀 Key Features](#-key-features)
* [🛠 Tech Stack](#-tech-stack)
* [🏗 Architecture](#-architecture)
* [📂 Project Structure](#-project-structure)
* [⚙️ Getting Started](#️-getting-started)
* [🧪 Testing](#-testing)
* [🔄 CI](#-ci)
* [📬 Contact](#-contact)
* [📄 License](#-license)

---

## 📌 Overview

**Vicinema** is an end-to-end web application for movie ticket booking. Customers can browse movies, select showtimes, choose seats in real time, and complete payments through **VNPay** or **Momo**.

The system also includes a **React admin portal** for cinema operators to manage movies, cinemas, screens, showtimes, pricing policies, bookings, customers, and system access.

### Goals

* Deliver a real-time booking experience with temporary seat locking and live seat status updates.
* Demonstrate software architecture and design patterns including Clean Architecture, Domain-Driven Design, CQRS, Repository, Unit of Work, and Domain Events.
* Integrate external services such as payment gateways, Redis, MinIO, and email infrastructure.
* Provide a containerized development environment using Docker Compose.
* Apply permission-based authorization for administrative features.

---

## 🚀 Key Features

| Feature                            | Description                                                                                                                                           |
| ---------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------- |
| **Real-time Seat Status Update**   | SignalR hubs broadcast seat status changes instantly, allowing multiple users to see updated seat availability in real time.                          |
| **Seat Locking**                   | Temporary seat locking using SQL Server to prevent concurrent bookings and automatically release expired locks.                                       |
| **Online Payment Integration**     | VNPay and Momo payment integration with payment-attempt tracking, callback/IPN handling, expiration, and payment status management.               |
| **Dynamic Ticket Pricing**         | Flexible pricing policies based on cinema, screen type, day of week, and showtime configuration.                                                      |
| **Showtime Scheduling**            | Showtime management with conflict detection, movie duration, pre-show and cleanup buffers, and showtime status management.                            |
| **Authentication & Authorization** | JWT-based authentication with role-based and permission-based authorization for administrative features.                                              |
| **Admin Portal**                   | React administration interface for managing cinemas, screens, movies, showtimes, pricing policies, bookings, customers, and system access. |
| **Background Jobs**                | Background tasks for cleaning up expired seat locks and performing scheduled maintenance.                                                             |
| **File Storage**                   | MinIO-based object storage for uploaded images and application files.                                                                                 |
| **OTP Storage**                    | Redis-backed storage for one-time passwords.                                                                                                         |
| **Email**                          | SMTP-based email integration for application notifications.                                                                                           |

---

## 🛠 Tech Stack

### Backend

| Technology                      |  Purpose                                                                              |
| ------------------------------- | ------------------------------------------------------------------------------------ |
| **.NET / ASP.NET Core**         | Web framework — Minimal APIs organized with Carter |
| **Entity Framework Core**       | ORM, migrations, database access, and data seeding                                   |
| **MediatR**                     | CQRS request/handler pipeline                                                        |
| **FluentValidation**            | Request validation                                                                   |
| **SignalR**                     | Real-time communication for seat and booking status updates                          |
| **ASP.NET Core Authentication** | JWT-based authentication and authorization                                           |
| **Carter**                      | Minimal API endpoint organization                                                    |

### Frontend

| Technology             | Purpose                                        |
| ---------------------- | ---------------------------------------------- |
| **React**              | SPA for customer booking and administration |
| **TypeScript**         | Type-safe frontend development                 |
| **Vite**               | Development server and build tool              |
| **Tailwind CSS**       | Utility-first styling                          |
| **Axios**              | HTTP client for API communication              |
| **@microsoft/signalr** | Real-time connection to backend hubs           |
| **React Router**       | Client-side routing                            |

### Database & Infrastructure

| Technology                  | Purpose                                |
| --------------------------- | -------------------------------------- |
| **SQL Server**              | Primary relational database            |
| **Redis**                   | Temporary OTP storage |
| **MinIO**                   | Object and file storage                |
| **MailHog**                 | Local email testing                    |
| **Docker / Docker Compose** | Containerized development environment  |

---

## 🏗 Architecture

### Design Principles

* **Clean Architecture** — Separation of concerns between `Domain`, `Application`, `Infrastructure`, and `Web` layers.
* **Domain-Driven Design (DDD)** — Domain entities encapsulate business rules and support domain events.
* **CQRS** — Commands and queries are separated using MediatR handlers.
* **Repository Pattern** — Data access is abstracted through repository interfaces.
* **Unit of Work** — Coordinates transactional database operations and ensures consistency.
* **Domain Events** — Used to decouple domain behavior from application and infrastructure concerns.
* **Permission-Based Authorization** — Administrative operations are protected using role and permission checks.

---

## 📁 Project Structure

Vicinema follows a **monolithic architecture** based on Clean Architecture principles, with clear separation between domain logic, application use cases, infrastructure concerns, and web hosts.

```text
src/
│
├── CinemaTicketBooking.Domain/
│   ├── Abstractions/             # Base abstractions and domain contracts
│   ├── Constants/                # Domain constants and seat-grid definitions
│   ├── Entities/                 # Cinema, Movie, Screen, ShowTime, Booking, Ticket, etc.
│   ├── Enums/                    # BookingStatus, PaymentMethod, SeatType, etc.
│   ├── Events/                   # Domain events
│   ├── Repositories/             # Repository abstractions
│   └── Services/                 # Domain services
│
├── CinemaTicketBooking.Application/
│   ├── Abstractions/             # Application and infrastructure contracts
│   ├── Common/                   # Behaviors, constants, CQRS, exceptions,
│   │                             # helpers, pagination, and validators
│   └── Features/                 # CQRS commands, queries, handlers, and validators
│
├── CinemaTicketBooking.Infrastructure/
│   ├── FileStorages/             # MinIO and file storage implementations
│   ├── Notifications/            # Email and notification services
│   ├── Payments/                 # VNPay, Momo, and payment implementations
│   ├── Otp/                      # Redis-backed OTP services
│   └── Persistence/              # EF Core DbContext, configurations,
│                                 # migrations, and repositories
│
├── CinemaTicketBooking.Api/
│   ├── Endpoints/                # Minimal API endpoints
│   ├── BackgroundJobs/           # Background hosted services
│   ├── Hubs/                     # SignalR hubs
│   └── Middlewares/              # HTTP request/response middleware
│
└── CinemaTicketBooking.WebApp/
    └── src/
        ├── admin/                # Admin pages, API clients, hooks, and components
        ├── customer/             # Customer pages, API clients, hooks, and components
        └── shared/               # Shared state, helpers, and components
```

### Layer Responsibilities

| Layer              | Responsibility                                                                            |
| ------------------ | ----------------------------------------------------------------------------------------- |
| **Domain**         | Core business rules, entities, value objects, domain events, and repository contracts     |
| **Application**    | Business use cases, CQRS handlers, validation, orchestration, and application contracts   |
| **Infrastructure** | Database, Redis, payments, file storage, notifications, and external service integrations |
| **Api**             | ASP.NET Core host, Minimal APIs, SignalR hubs, middleware, and background jobs             |
| **WebApp**          | React SPA for customer booking and administration                                         |

---

## ⚙️ Getting Started

### Prerequisites

Make sure the following are installed:

* [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
* [Node.js 22 LTS](https://nodejs.org/)
* [Docker Desktop](https://www.docker.com/products/docker-desktop/)
* Git

Payment gateway credentials are only required if you want to test online payments.

### 1. Clone the repository

```powershell
git clone https://github.com/hnhungdev/cinema-ticket-booking.git
Set-Location CinemaTicketBooking
```

On macOS or Linux, use `cd CinemaTicketBooking` after cloning.

### 2. Configure environment variables

Copy the example environment file for Docker Compose. In PowerShell:

```powershell
Copy-Item .env.example .env
```

On macOS or Linux, use `cp .env.example .env` instead.

The `.env` file configures local infrastructure services: SQL Server, Redis, MinIO, RedisInsight, and MailHog. The example values are for local development only.

Create the API development settings file:

```powershell
Copy-Item .\src\CinemaTicketBooking.Api\appsettings.json .\src\CinemaTicketBooking.Api\appsettings.Development.json
```

On macOS or Linux, use `cp src/CinemaTicketBooking.Api/appsettings.json src/CinemaTicketBooking.Api/appsettings.Development.json`.

The copied settings use the local Docker service ports and demo credentials. Update them if your local configuration differs. Do not use the example credentials or secrets outside local development.

For VNPay or Momo payment testing, configure the corresponding sandbox credentials.

For VNPay, the API builds the browser return URL from `VnPay:PublicBaseUrl` and `VnPay:ReturnPath`. The VNPay IPN endpoint is currently fixed at `/api/payments/vnpay-ipn`; configure its public URL in your VNPay merchant settings and make it reachable by VNPay. The `VnPay:IpnPath` setting is not currently used by the application.

For Momo, the API builds the redirect and IPN URLs from `Momo:PublicBaseUrl`, `Momo:ReturnPath`, and `Momo:IpnPath`. Make the API base URL reachable by Momo. Callback URLs are generated by the API, not supplied by the browser.

In the Development environment, a **Mock (Development)** gateway is also available for testing the booking and payment-result flow without connecting to a provider or moving real money. Choose the mock gateway and select a simulated success or failure on the mock payment page. The mock gateway and completion endpoint are not registered outside Development.

The `BookingTimings` section controls how long seat selections are held, how long seats remain held during payment, and when a payment attempt expires. `Booking` owns one `PaymentDeadlineAt`: while an attempt is pending it is that attempt's payment deadline; after an attempt fails or expires it becomes the retry deadline. `PaymentSeatHoldMinutes` must be greater than `PaymentExpirationMinutes`; after a failed or expired attempt, the seat hold is extended for that bounded retry window. There is no fixed retry count; if the customer does not retry before the current window closes, the booking expires and releases its seats.

When a booking is created, its ID is attached to each reserved showtime seat and included in seat-map responses. Retry, sale, and cancellation act only on the matching booking reservation; expired seat holds are cleared automatically. The frontend treats any seat with a `BookingId` as unavailable.

Create the frontend environment file:

```powershell
Copy-Item .\src\CinemaTicketBooking.WebApp\.env.example .\src\CinemaTicketBooking.WebApp\.env
```

On macOS or Linux, use `cp src/CinemaTicketBooking.WebApp/.env.example src/CinemaTicketBooking.WebApp/.env`. The example points the frontend to `http://localhost:8080`.

### 3. Start infrastructure

```bash
docker compose up -d
```

Docker Compose starts only the local infrastructure services (SQL Server, Redis, MinIO, RedisInsight, and MailHog), not the API or frontend. Wait for SQL Server to become healthy before starting the API.

### 4. Start the API

```powershell
dotnet run --project .\src\CinemaTicketBooking.Api --launch-profile http
```

On macOS or Linux, use:

```bash
dotnet run --project src/CinemaTicketBooking.Api --launch-profile http
```

The API listens at `http://localhost:8080`. On startup it applies database migrations and seeds the local database with demo cinema data, roles, and accounts. Keep this process running in its own terminal.

The seeded local accounts are:

| Role | Email | Password |
| ---- | ----- | -------- |
| Admin | `admin@cinema.local` | `Admin123!` |
| Customer | `customer@cinema.local` | `Customer123!` |

These are public demo credentials and must only be used for local development.

### 5. Start the frontend

In a separate terminal:

```powershell
Set-Location .\src\CinemaTicketBooking.WebApp
npm ci
npm run dev
```

On macOS or Linux, use `cd src/CinemaTicketBooking.WebApp` before running the npm commands.

### 6. Access the application

| Service               | URL                   |
| --------------------- | --------------------- |
| **Customer Frontend** | http://localhost:5173/movies |
| **Admin Portal**      | http://localhost:5173/admin/dashboard |
| **API**               | http://localhost:8080 |
| **MinIO Console**     | http://localhost:9001 |
| **RedisInsight**      | http://localhost:5540 |
| **MailHog**           | http://localhost:8025 |

---

## 🧪 Testing

Run the unit tests:

```powershell
dotnet test .\tests\CinemaTicketBooking.UnitTests\CinemaTicketBooking.UnitTests.csproj
```

On macOS or Linux, use:

```bash
dotnet test tests/CinemaTicketBooking.UnitTests/CinemaTicketBooking.UnitTests.csproj
```

Run the API integration tests on Windows with SQL Server LocalDB installed:

```powershell
dotnet test .\tests\CinemaTicketBooking.IntegrationTests\CinemaTicketBooking.IntegrationTests.csproj
```

---

## 🔄 CI

GitHub Actions builds the .NET 8 solution and runs unit tests on Linux, runs SQL Server LocalDB integration tests on Windows, and checks the frontend with ESLint and a production build on pushes and pull requests.

---

## 📬 Contact

* **Name:** Hoàng Ngọc Hưng
* **Email:** `hnhungdev@gmail.com`

---

## 📄 License

This project is licensed under the [MIT License](LICENSE.txt).