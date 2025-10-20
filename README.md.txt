# 🧾 Order Processing Service

A small .NET 8 application that demonstrates asynchronous order processing using **ASP.NET Core**, **Entity Framework Core**, **PostgreSQL**, and **RabbitMQ**.

The service exposes two main endpoints for submitting and tracking orders.  
When an order is submitted, it’s stored in a PostgreSQL database and sent to RabbitMQ for background tax calculation and processing.

---

## How to Run

1. Clone the repository.
2. From the root of the `scr/` directory, run:
   ```bash
   docker compose up --build
(or you can run project from visual studio if you choose docker-compose like startup project)
3. Access:
Swagger UI → http://localhost:5000/swagger
RabbitMQ UI → http://localhost:*check inner port in docker desktop*(user: guest, pass: guest)

This starts three containers:

1. orderprocessingservice (the API)
2. db (PostgreSQL)
3. rabbitmq (message broker)
All configuration is injected via environment variables defined in docker-compose.yml.

## Design Decisions & Trade-offs

1. Asynchronous Processing via RabbitMQ
Why: Decouples the request/response cycle — API returns immediately while heavy processing (tax calculation, DB updates) happens in the background.
Trade-off: Requires extra infrastructure (**RabbitMQ**) and introduces eventual consistency — the client must later check processing results.
2. Background worker using BackgroundService
A long-running hosted service listens for new messages from RabbitMQ and processes them continuously. Background job handle taxation of order.
Alternative: Could have used **Quartz.NET** or **Hangfire** for scheduling, but event-driven processing is more natural here.
3. Entity Framework Core (Code-First)
Enables database migrations and schema evolution through code.
Trade-off: Slightly slower startup (migrations applied at runtime), but much easier to maintain and deploy in **Docker**.
4. Seed Data via Migration
Default products inserted in the **InitialCreate** migration for immediate usability.
