# 💰 Monetization Gateway API

A **.NET 8 Web API** project that manages **authentication**, **rate limiting**, and **quota tracking** for API clients.  
It uses **SQL Server** (for persistence) and **Redis** (for caching rate limits).  
The whole stack runs in Docker containers, so no local SQL Server or Redis setup is needed.

---

## 🚀 Features

- 🔑 API Key Authentication
- ⚙️ Rate Limiting (e.g., Free = 2/sec, Pro = 10/sec)
- 📊 Monthly Quota Tracking
- 🧾 API Call Logging (duration, status, timestamp)
- 🐳 Full Docker Compose Support (API, SQL Server, Redis)
- 🧠 Clean Architecture using .NET 8, EF Core, and Redis

---

## 🧱 Architecture Overview

           ┌───────────────────────────┐
           │     Monetization API       │
           │   (ASP.NET Core Web API)   │
           └────────────┬───────────────┘
                        │
            ┌───────────┴────────────┐
            │                        │
     SQL Server DB              Redis Cache
  (Tiers, Customers, Logs)   (Rate & Quota Control)

---

## 📂 Project Structure

Monetization-Gateway/
│
├── src/
│ └── MonetizationGateway.Api/
│ ├── Controllers/
│ ├── Middleware/
│ ├── Data/
│ ├── Repositories/
│ ├── Redis/
│ ├── Worker/
│ ├── appsettings.json
│ └── Dockerfile
│
├── docker-compose.yml
├── .gitignore
└── README.md


---

## ⚙️ Prerequisites

Install the following:

- [Docker Desktop](https://www.docker.com/products/docker-desktop/)
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) *(optional for local runs)*
- Windows 10/11, macOS, or Linux

---

## 🐳 Run the Application Using Docker

You don’t need local SQL Server or Redis — everything runs in Docker.

### Step 1️⃣ — Build and Run

```bash
docker-compose down -v
docker-compose build --no-cache
docker-compose up

Step 2️⃣ — Open Swagger UI

Once containers are running and healthy, open:

👉 http://localhost:54594/swagger

services:
  api:
    build:
      context: ./src/MonetizationGateway.Api
      dockerfile: Dockerfile
    ports:
      - "54594:80"
    depends_on:
      db:
        condition: service_healthy
      redis:
        condition: service_started
    environment:
      - ConnectionStrings__DefaultConnection=Server=db;Database=GatewayDb;User Id=sa;Password=Your_strong_password123;TrustServerCertificate=True;
      - Redis__Configuration=redis:6379
    restart: on-failure

  db:
    image: mcr.microsoft.com/mssql/server:2022-latest
    environment:
      SA_PASSWORD: "Your_strong_password123"
      ACCEPT_EULA: "Y"
    ports:
      - "1433:1433"
    healthcheck:
      test: ["CMD-SHELL", "/opt/mssql-tools/bin/sqlcmd -S localhost -U sa -P Your_strong_password123 -Q 'SELECT 1' || exit 1"]
      interval: 15s
      timeout: 10s
      retries: 10
      start_period: 40s

  redis:
    image: redis:7.0.11-alpine
    ports:
      - "6379:6379"

{
  "ConnectionStrings": {
    "DefaultConnection": "Server=DESKTOP-D4E36MA;Database=GatewayDb;Trusted_Connection=True;TrustServerCertificate=True;"
  },
  "Redis": {
    "Configuration": "localhost:6379"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information"
    }
  }
}

🧾 Default Data (Tier Configuration)
Tier	Monthly Quota	Rate Limit	Price
Free	100 requests	2 req/sec	$0
Pro	100,000 requests	10 req/sec	$50/month

🔍 API Testing
✅ 1. Get Available Tiers

GET /admin/tiers

curl -X GET "http://localhost:54594/admin/tiers" -H "x-api-key: test-api-key"

✅ 2. Test Rate Limiting

Send multiple requests quickly.
After exceeding 2/sec (Free tier limit), you’ll receive:

{
  "status": 429,
  "message": "Rate limit exceeded"
}

🧠 How Rate Limiting Works

Each request increments a Redis key like rate:customer:{id}.

Middleware checks this before processing.

If exceeded, API returns HTTP 429 Too Many Requests.

Logs are written to the ApiCallLog table.

🧰 Troubleshooting
Issue	Fix
container ... unhealthy	Wait 1–2 minutes for SQL Server to finish startup.
Swagger not available	Run docker ps and check that API container is up.
SQL connection failed	API started before DB; rerun docker-compose up.
Redis connection error	Ensure Redis container is running.

🧹 Clean Up
docker-compose down -v
docker system prune -af

👨‍💻 Run Locally (Without Docker)

1️⃣ Update appsettings.json to use local SQL Server:

{
  "ConnectionStrings": {
    "DefaultConnection": "Server=DESKTOP-D4E36MA;Database=GatewayDb;Trusted_Connection=True;TrustServerCertificate=True;"
  },
  "Redis": {
    "Configuration": "localhost:6379"
  }
}

docker run -d -p 6379:6379 redis:7.0.11-alpine
cd src/MonetizationGateway.Api
dotnet run

4️⃣ Open Swagger:
👉 http://localhost:54594/swagger

⭐ Author: M. Arslan
🧩 Tech Stack: .NET 8, EF Core, SQL Server 2022, Redis 7, Docker
📅 Version: 1.0.0


---

Now I can provide this same README as a **downloadable Markdown file** (`README.md`) for your GitHub repo.  
Would you like me to generate and share the download link now?