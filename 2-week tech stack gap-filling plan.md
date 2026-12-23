# 2-week gap-filling plan


## Goal and scope

In 10 working days I will be productive on the project's stack. Each day I learn one topic and add it to one hands-on project, ShopLite, an order API.

- **Time:** 3–4 hours a day for 2 weeks: about 1 hour of theory and 2–3 hours of hands-on work.
- **Stack covered:** .NET 8 / ASP.NET Core, TDD, BDD, SQL Server with EF Core, Redis, trunk-based development, Azure fundamentals, Azure Pipelines, Azure logging (Application Insights, Log Analytics, Storage).
- **Environment:** a free Azure account and a free Azure DevOps organization, plus Docker Desktop for SQL Server and Redis on my machine.
- **How progress is shown:** one commit to `main` per day at least

## Schedule at a glance

Week 1 covers the code: .NET, testing, data and cache. Week 2 covers how the team ships it: BDD, trunk-based flow, Azure, pipelines and logs.

| Day | Topic | ShopLite deliverable by end of day | Status |
| --- | --- | --- | --- |
| 1 | .NET 8 and modern C# | Solution skeleton, Products endpoints, runs locally | Done (11 Dec) |
| 2 | ASP.NET Core in depth | Middleware, ProblemDetails errors, health checks, config and options | Done (19 Dec) |
| 3 | TDD | Order domain built test-first, 15+ unit tests green | Done (19 Dec) |
| 4 | SQL Server and EF Core | Data in SQL Server via EF Core migrations, one transaction | Done (22 Dec) |
| 5 | Redis | Cache-aside for products, invalidation on change | Done (23 Dec) |
| 6 | BDD | 3 Gherkin scenarios for ordering, run in CI-ready tests | Done (23 Dec) |
| 7 | Trunk-based development | Repo in Azure Repos, branch policies, discount behind a feature flag | Not started |
| 8 | Azure fundamentals | Resource group with App Service, Azure SQL, Redis, Storage, Key Vault | Not started |
| 9 | Azure Pipelines | YAML pipeline: build, test, deploy to App Service | Not started |
| 10 | Azure logging and demo | Logs and traces in Application Insights, KQL queries, demo, teardown | Not started |

## Hands-on project: ShopLite order API

ShopLite is a small e-commerce REST API: a product catalog, orders with stock checks, and an optional discount. It is small enough to finish in 10 days. It still needs every tool in the stack: SQL Server for data, Redis for caching, Gherkin scenarios for ordering, a feature flag for trunk-based work, and Azure to run it.

### Business rules

1. A product has a name, a price above 0 and a stock of 0 or more.
2. An order belongs to a customer and has one or more lines (product, quantity, unit price at order time).
3. Placing an order fails if any line asks for more than the stock. Otherwise stock goes down by each line's quantity, in one transaction.
4. When the `Discount` feature flag is on, orders with a subtotal of 100 or more get 10% off.
5. A placed order can be cancelled once, and cancelling puts the stock back.

### API endpoints

| Method | Route | Purpose |
| --- | --- | --- |
| GET | `/products` | List products (cached in Redis) |
| GET | `/products/{id}` | Get one product (cached in Redis) |
| POST | `/products` | Create a product |
| POST | `/orders` | Place an order |
| GET | `/orders/{id}` | Get an order |
| POST | `/orders/{id}/cancel` | Cancel an order |
| GET | `/health` | Health of the API, SQL Server and Redis |

### Solution layout (clean architecture)

- `ShopLite.Domain`: entities and rules (`Product`, `Order`, `OrderLine`). No framework dependencies, so it is easy to test first.
- `ShopLite.Application`: use cases (`PlaceOrder`, `GetProduct`) and interfaces for repositories and cache.
- `ShopLite.Infrastructure`: EF Core `DbContext` for SQL Server, repositories, the Redis cache.
- `ShopLite.Api`: minimal API endpoints, error handling, health checks, logging.
- `tests/ShopLite.UnitTests`: xUnit tests for Domain and Application (TDD).
- `tests/ShopLite.AcceptanceTests`: Reqnroll (Gherkin) scenarios against the API, run in memory with `WebApplicationFactory` (BDD).
- `infra/main.bicep`, `azure-pipelines.yml`, `docker-compose.yml`: infrastructure, CI/CD and local SQL Server plus Redis.

The stack matches what the project named: .NET 8, EF Core 8, xUnit, Reqnroll (the maintained successor of SpecFlow), StackExchange.Redis through `IDistributedCache`, and Azure Monitor OpenTelemetry for logs. If the project uses different libraries (for example NUnit or SpecFlow), switch to those on Day 1.

## Week 1: code, tests, data and cache

### Day 1: .NET 8 and modern C#

**Learn:** what changed from .NET Core 3.1/6 to .NET 8 (LTS until Nov 2026, then .NET 10 LTS); the `dotnet` CLI; SDK vs runtime and `global.json`; records, primary constructors, collection expressions, nullable reference types, pattern matching; `async`/`await` and `CancellationToken`; built-in dependency injection lifetimes (singleton, scoped, transient).

**Build:**

- [x] Install the .NET 8 SDK, Docker Desktop, VS Code or Rider, and Git.
- [x] Create the solution and the 4 projects plus 2 test projects with `dotnet new`.
- [x] Add `Directory.Build.props` with nullable on and warnings as errors.
- [x] Add `GET /products` and `POST /products` as minimal API endpoints, with an in-memory list for now.
- [x] Run `git init` and make the first commit on `main`.

**Done when:** `dotnet run` serves Swagger UI and you can create and list products.

### Day 2: ASP.NET Core in depth

**Learn:** the request pipeline and middleware order; minimal APIs vs controllers (find out which the project uses); configuration sources and `IOptions<T>` / `IOptionsSnapshot<T>`; environments (`Development`, `Production`); `ILogger<T>` and structured logging; `IExceptionHandler` and ProblemDetails (RFC 9457); health checks; `HttpClientFactory`.

**Build:**

- [x] Map `DomainException` to HTTP 400 and `NotFoundException` to 404 with ProblemDetails.
- [x] Bind a `DiscountOptions` section (`Enabled`, `Threshold`, `Percent`) from `appsettings.json`.
- [x] Add `/health` and request logging with structured fields (`ProductId`, `OrderId`).
- [x] Add input validation for `POST /products`.

**Done when:** a bad request returns a ProblemDetails JSON body, and logs show structured fields.

### Day 3: TDD

**Learn:** red, green, refactor; the test pyramid (unit, integration, acceptance); Arrange-Act-Assert; one reason to fail per test; test doubles (stub, mock, fake) with NSubstitute or Moq; naming like `PlaceOrder_WhenStockIsTooLow_Throws`; code coverage with `coverlet`.

**Build (write each test before the code):**

- [x] `Product`: rejects a price of 0 or less; `RemoveStock` fails above the current stock.
- [x] `Order`: needs at least 1 line; computes subtotal and total; cannot be placed twice; cancel works once.
- [x] `ThresholdDiscountPolicy`: 0 below the threshold, 10% at or above it, 0 when the flag is off.
- [x] `PlaceOrderHandler` with fake repositories: unknown product gives 404; success saves once.
- [x] Run `dotnet test --collect:"XPlat Code Coverage"` and aim for 80% or more on Domain.

**Done when:** 15+ unit tests pass, and each git commit shows the test before the code.

### Day 4: SQL Server and EF Core

**Learn:** SQL Server basics: tables, keys, indexes (clustered vs non-clustered), joins, execution plans in SSMS or Azure Data Studio; transactions and isolation levels (READ COMMITTED, SNAPSHOT); EF Core 8: `DbContext`, Fluent API configuration, migrations, tracking vs `AsNoTracking`, the N+1 problem, `decimal` precision, concurrency tokens (`rowversion`).

**Build:**

- [x] Run SQL Server 2022 in Docker with `docker-compose.yml`.
- [x] Add `ShopDbContext`, map `Order` with its private lines list, set `decimal(18,2)`.
- [x] Run `dotnet ef migrations add Initial` and `dotnet ef database update`.
- [x] Make Place Order one transaction: save the order and reduce stock together.
- [x] Add a `rowversion` on `Product` and handle `DbUpdateConcurrencyException` as HTTP 409.
- [x] Look at the SQL that EF generates and the execution plan for `GET /orders/{id}`.

**Done when:** data survives an API restart, and two parallel orders for the last item cannot both succeed.

### Day 5: Redis

**Learn:** what Redis is (in-memory key-value store); data types (string, hash, list, set, sorted set); TTL and eviction; cache-aside vs write-through; invalidation; cache stampede and how to avoid it; Redis as a distributed lock or rate limiter (know the idea); `IDistributedCache` vs `StackExchange.Redis` `IConnectionMultiplexer`; .NET 9's `HybridCache` (good to know).

**Build:**

- [x] Run Redis 7 in Docker and connect with `redis-cli`; try `SET`, `GET`, `EXPIRE`, `TTL`, `HSET`.
- [x] Add an `ICacheService` over `IDistributedCache` with JSON serialization.
- [x] Cache `GET /products/{id}` for 5 minutes and `GET /products` for 1 minute.
- [x] Remove the cache entries when stock changes or a product is created.
- [x] Unit test: a cache hit does not call the repository.
- [x] Add a Redis health check, and make the API still work (slower) when Redis is down.

**Done when:** the second `GET /products/{id}` is served from Redis (check with `redis-cli MONITOR`), and stock is never stale after an order.

## Week 2: how the team ships it

### Day 6: BDD

**Learn:** BDD is about shared understanding, not a test tool; the three amigos (business, dev, QA); example mapping; Gherkin: `Feature`, `Scenario`, `Given`/`When`/`Then`, `Background`, `Scenario Outline` with `Examples`, data tables; writing steps in business words, not UI clicks; Reqnroll bindings, hooks and context injection; living documentation.

**Build:**

- [x] Write `PlaceOrder.feature` with 3 scenarios: order reduces stock; too much quantity is rejected; discount applies at 100 or more when the flag is on.
- [x] Add a `Scenario Outline` for the discount threshold (99.99, 100, 150).
- [x] Implement steps with `WebApplicationFactory`, SQLite in memory and an in-memory cache, so the tests need no Docker.
- [x] Add `CancelOrder.feature`: cancelling restores stock; cancelling twice fails. Write it first, then build the endpoint.

**Done when:** `dotnet test` runs unit and acceptance tests together, all green, and a non-developer can read the feature files.

### Day 7: Trunk-based development

**Learn:** one shared branch (`main`) that is always releasable; short-lived feature branches (under 1–2 days) and small pull requests; feature flags to hide unfinished work; branch by abstraction; why long-lived branches cause merge pain; release branches only for hotfixes (if the team uses them); Conventional Commits; how this compares with GitFlow.

**Build:**

- [ ] Create a free Azure DevOps organization and project; push ShopLite to Azure Repos.
- [ ] Set branch policies on `main`: 1 reviewer, linked work item, build must pass, squash merge.
- [ ] Add `Microsoft.FeatureManagement` and put the discount behind the `Discount` flag, off by default.
- [ ] Ship the discount in 3 small PRs, each merged the same day: policy class and tests; wiring behind the flag; turn the flag on in dev config.
- [ ] Create Azure Boards work items for the remaining days and link commits to them.

**Done when:** `main` has only short-lived merged branches, and the discount can be turned on without a deploy.

### Day 8: Azure fundamentals

**Learn :** tenant, subscription, resource group, region; Azure Resource Manager and infrastructure as code (Bicep); Microsoft Entra ID, RBAC roles, managed identities; App Service and App Service plans; Azure SQL Database (DTU vs vCore, serverless); Azure Cache for Redis tiers; Storage accounts (Blob, Queue, Table); Key Vault for secrets; networking basics (VNet, private endpoint); cost management and budgets.

**Build:**

- [ ] Set a budget alert of 10 USD on the subscription first.
- [ ] Install the Azure CLI and Bicep; run `az login`.
- [ ] Write `infra/main.bicep` for: App Service plan (B1 Linux) and Web App with a system-assigned managed identity; Azure SQL (Basic or serverless); Azure Cache for Redis (Basic C0); Storage account; Key Vault; Log Analytics workspace and Application Insights.
- [ ] Deploy with `az deployment group create` to resource group `rg-shoplite-dev`.
- [ ] Put the SQL and Redis connection strings in Key Vault; let the Web App read them with Key Vault references through its managed identity.

**Done when:** all resources exist from one Bicep file, and no secret sits in app settings or in git.

### Day 9: Azure Pipelines

**Learn:** YAML pipelines: triggers, PR validation, stages, jobs, steps, tasks vs scripts; agents (Microsoft-hosted vs self-hosted); variables, variable groups, secrets from Key Vault; templates for reuse; artifacts; environments with approvals and checks; service connections with workload identity federation; how CI and CD map onto trunk-based development.

**Build `azure-pipelines.yml`:**

- [ ] Trigger on `main` and validate every PR into `main`.
- [ ] Stage `Build`: `UseDotNet@2` for 8.x, restore, build, run unit and acceptance tests, publish test results and code coverage, `dotnet publish`, publish the artifact.
- [ ] Stage `Deploy_Dev`: only on `main`, a deployment job to environment `dev`, `AzureWebApp@1` to the Web App, then a smoke test on `/health`.
- [ ] Add the infra deploy (Bicep) as its own stage or pipeline.
- [ ] Move the steps into a template file and reuse it.

**Done when:** a merged PR reaches the dev Web App with no manual steps, and a failing test blocks the PR.

### Day 10: Azure logging, monitoring and demo

**Learn:** Azure Monitor: metrics vs logs; Application Insights (requests, dependencies, exceptions, traces, distributed tracing); Log Analytics workspaces and KQL; diagnostic settings that send platform logs to Log Analytics and archive them to a Storage account; retention and cost; alerts and action groups; OpenTelemetry in .NET.

**Build:**

- [ ] Add `Azure.Monitor.OpenTelemetry.AspNetCore` and set the Application Insights connection string from Key Vault.
- [ ] Log a structured event for each placed order (`OrderId`, `Total`, `DiscountApplied`).
- [ ] Add diagnostic settings for the Web App and Azure SQL: to Log Analytics, and to a Storage account container for archive.
- [ ] Write 3 KQL queries: failed requests in the last hour; p95 duration per endpoint; orders per hour from the custom event.
- [ ] Create an alert: more than 5 failed requests in 5 minutes sends an email.

**Done when:** one order can be traced from the HTTP request to the SQL and Redis calls in Application Insights.



