# Day 4: SQL Server and EF Core

**Goal:** ShopLite keeps its products and orders in SQL Server through EF Core. Placing an order saves the order and reduces stock in **one transaction**, and two people ordering the last item cannot both succeed.

**Done when:** data survives an API restart, and two parallel orders for the last item cannot both succeed (one gets `201`, the other `409`).

**Time:** about 1 hour of theory, then 3 hours of building. Day 4 is the heaviest day of week 1. If time runs short, finish Steps 0–7 first (the "done when" lives there) and leave Steps 8–9 for tomorrow morning.

---

## Part 1: Theory (about 1 hour)

Tick each topic when you can explain it in your own words. The links are from memory, so fix any that are broken.

- [x] **SQL Server basics.** Tables, primary and foreign keys, data types (`decimal`, `uniqueidentifier`, `datetime2`, `rowversion`), joins.
  - Read: [SQL Server documentation](https://learn.microsoft.com/sql/sql-server/)
- [x] **Indexes.** Clustered vs non-clustered; the primary key is clustered by default; a seek vs a scan; why a random GUID key fragments a clustered index.
  - Read: [Clustered and nonclustered indexes](https://learn.microsoft.com/sql/relational-databases/indexes/clustered-and-nonclustered-indexes-described)
- [x] **Execution plans.** How to ask SQL Server how it ran a query, and what to look for (seek vs scan, key lookups, estimated vs actual rows).
  - Read: [Execution plans](https://learn.microsoft.com/sql/relational-databases/performance/execution-plans)
- [x] **Transactions and isolation levels.** ACID; `READ COMMITTED` (the default) vs `SNAPSHOT`; what a dirty read, a lost update and a deadlock are.
  - Read: [SET TRANSACTION ISOLATION LEVEL](https://learn.microsoft.com/sql/t-sql/statements/set-transaction-isolation-level-transact-sql)
- [x] **EF Core basics.** `DbContext` and its **scoped** lifetime; the change tracker; `SaveChanges` runs everything pending in a single transaction.
  - Read: [Transactions in EF Core](https://learn.microsoft.com/ef/core/saving/transactions)
- [x] **Mapping with the Fluent API.** Private setters, backing fields, owned types, value conversions (enum as string), `decimal` precision, `IEntityTypeConfiguration<T>`.
  - Read: [Creating and configuring a model](https://learn.microsoft.com/ef/core/modeling/)
- [x] **Migrations.** What a migration is, the model snapshot, why migration files go in git, and how they reach production (a pipeline step on Day 9, not a manual command).
  - Read: [Migrations overview](https://learn.microsoft.com/ef/core/managing-schemas/migrations/)
- [x] **Querying.** Tracking vs `AsNoTracking`; `Include`; the N+1 problem; reading the SQL that EF generates.
  - Read: [Tracking vs no-tracking queries](https://learn.microsoft.com/ef/core/querying/tracking) and [Loading related data](https://learn.microsoft.com/ef/core/querying/related-data)
- [x] **Optimistic concurrency.** A concurrency token (`rowversion`); the `UPDATE ... WHERE RowVersion = @old` trick; `DbUpdateConcurrencyException`.
  - Read: [Handling concurrency conflicts](https://learn.microsoft.com/ef/core/saving/concurrency)
- [x] **Docker basics.** Image, container, volume, port mapping, `docker compose`.
  - Read: [Docker Compose overview](https://docs.docker.com/compose/)

---

## Part 2: Build (3 hours)

### How today differs from Day 3

- **Application layer changes stay test-first** (Step 2). You change the handler's tests first, see them fail, then change the handler.
- **Infrastructure code is checked against a real database**, not unit tests: you run it and look at the tables. Note that SQLite (planned for Day 6) does not support `rowversion`, so the concurrency test only works on real SQL Server.
- **Your 48 unit tests are your safety net** while you touch the Domain classes for EF. Run `dotnet test` after every Domain change.

### Step 0: Setup

- [ ] **Start Docker Desktop.** Today `docker info` cannot reach the engine, so the app is installed but not running. Wait until it says it is running, then check `docker info`.
- [x] Check the EF tool: `dotnet ef --version`. Your global tool is version 10 and the project uses EF Core 8. It usually works; if you see errors or odd warnings, install the matching one: `dotnet tool update -g dotnet-ef --version 8.0.*`.
- [ ] Pick a SQL client: SSMS, or the `mssql` extension for VS Code. (Azure Data Studio was due to be retired in early 2026, so do not rely on it.)
- [x] Add packages, matching EF Core 8 (do not take version 10):
  - `Microsoft.EntityFrameworkCore.SqlServer` 8.0.x in `ShopLite.Infrastructure`
  - `Microsoft.EntityFrameworkCore.Design` 8.0.x in `ShopLite.Api` (the startup project the EF tool runs)
  - `Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore` 8.0.x in `ShopLite.Api` (Step 8)

### Step 1: SQL Server in Docker

- [x] Create `docker-compose.yml` at the repo root with one service: image `mcr.microsoft.com/mssql/server:2022-latest`, `ACCEPT_EULA=Y`, a strong `MSSQL_SA_PASSWORD`, port `1433:1433`, and a **named volume** on `/var/opt/mssql` (without it, the data dies with the container).
- [x] Keep the password out of git: put it in a `.env` file (already in `.gitignore`) and reference it as `${MSSQL_SA_PASSWORD}` in the compose file. Commit a `.env.example` with a placeholder instead.
- [ ] `docker compose up -d`, then connect with your SQL client (`localhost,1433`, user `sa`).
- [x] Prove the volume works: `docker compose down`, then `up -d` again, and check that the server still starts cleanly. (You will test data survival properly in Step 5.)

### Step 2: One transaction for Place Order (test-first)

Right now the handler calls `IOrderRepository.AddAsync` and changes the products in memory, with nothing tying them together. With EF Core, the answer is **one `SaveChanges` call**: it sends the new order and the stock updates to SQL Server in a single transaction, so either everything is saved or nothing is.

- [x] Add `IUnitOfWork` to Application with `Task SaveChangesAsync(CancellationToken)`. The repositories only *stage* changes; the unit of work *commits* them.
- [x] **Red first:** change the handler tests. Add `IUnitOfWork` as a mock, and assert that `SaveChangesAsync` is received **once** on success and **never** when the stock is too low or a product is missing. Run them and watch them fail.
- [x] **Green:** make `PlaceOrderHandler` take `IUnitOfWork` and call it once, after the order is placed.
- [x] Decide what `IOrderRepository.AddAsync` means now (it adds to the context, it does not save) and say so in a comment.
- [x] Decide how a lost race reaches the API: a new `ConcurrencyException` in the Domain, thrown by the unit of work, that the API maps to **409** (Step 7). This keeps EF types out of the API layer. *(Decision made; the class itself is written test-first in Step 7.)*

### Step 3: `ShopDbContext` and the mapping

- [x] Add `ShopDbContext` in Infrastructure with `DbSet<Product>` and `DbSet<Order>`, and one `IEntityTypeConfiguration<T>` class per entity.
- [x] **Product:** key `Id`; `Price` as `decimal(18,2)`. `Id` has no setter, so it needs explicit configuration (read-only properties are not mapped by convention).
- [x] **Order:** key `Id`; `Subtotal`, `Total` and the `Lines` shortcut are computed, so they are **not** columns. Store `Discount` as `decimal(18,2)`. Store `Status` as a **string** (`HasConversion<string>()`) so the table is readable.
- [x] **Order lines:** map `Lines` as an owned collection stored in its own table, using the private `_lines` field (`UsePropertyAccessMode(PropertyAccessMode.Field)`). `UnitPrice` is `decimal(18,2)`.
- [x] EF needs a way to build an `Order` when reading from the database. Add a **private parameterless constructor** to `Order` (and any other class EF cannot build through its public constructor). This is the one place the Domain bends to EF, and your tests keep it honest.
- [x] Run `dotnet test` after each Domain change. All 48 tests must stay green.

### Step 4: Repositories and wiring

- [x] `EfProductRepository` and `EfOrderRepository` (Infrastructure). The `DbContext` also implements `IUnitOfWork`, or a small `UnitOfWork` class wraps it.
- [x] In `Program.cs`: `AddDbContext<ShopDbContext>(o => o.UseSqlServer(...))` (the lifetime is **scoped** by default; keep it), and register the repositories, the unit of work, `ThresholdDiscountPolicy` (as `IDiscountPolicy`) and `PlaceOrderHandler` as **scoped**. Remove the singleton `InMemoryProductRepository` registration.
- [x] Put the connection string in **user secrets**, not in git: `dotnet user-secrets init --project src/ShopLite.Api`, then `dotnet user-secrets set "ConnectionStrings:ShopDb" "<server=localhost,1433;Database=ShopLite;User Id=sa;Password=...;TrustServerCertificate=True>" --project src/ShopLite.Api`. `TrustServerCertificate=True` is for the local container's self-signed certificate only. (Azure Key Vault replaces this on Day 8.)
- [ ] Why a singleton repository holding a scoped `DbContext` would fail: be ready to explain it (question 1 below).

### Step 5: Migrations

- [x] `dotnet ef migrations add Initial --project src/ShopLite.Infrastructure --startup-project src/ShopLite.Api`.
- [x] **Read the generated migration.** Check the column types (`decimal(18,2)`, not `decimal(18,0)` or a warning), the foreign key from lines to orders, and `ON DELETE CASCADE`.
- [x] `dotnet ef database update` (same two project arguments).
- [ ] Open the tables in your SQL client and look at `Products`, `Orders`, the lines table and `__EFMigrationsHistory`.
- [x] In Development only, apply migrations at startup (`Database.MigrateAsync()`). In production they run as a pipeline step (Day 9), never from the app.
- [x] **Survival test:** create a product through the API, stop the API, start it again, and `GET /products`. The product must still be there.

### Step 6: Order endpoints

- [x] `POST /orders` takes a customer id and a list of (product id, quantity), calls the handler, and returns `201` with the order. The handler's `NotFoundException` and `DomainException` already map to 404 and 400.
- [x] `GET /orders/{id}`: read with `AsNoTracking()` and load the lines in the **same query** (`Include`), so it is not an N+1. Return `404` if missing. *(The lines are an owned collection, which EF always loads in the same query, so no `Include` is needed.)*
- [x] Check the **shape** of the request in the endpoint (as on Day 2) and leave business rules to the Domain.
- [x] Log with structured fields, for example `"Order {OrderId} placed for customer {CustomerId}, total {Total}"`.
- [x] Add examples to `ShopLite.Api.http`: create a product, place an order, get the order, order too much.
- [ ] The cancel endpoint comes on Day 6 (BDD): write its scenario first.

### Step 7: Concurrency and 409

- [x] Add a `rowversion` to `Product` **without** adding a property to the class: configure a shadow property, `builder.Property<byte[]>("RowVersion").IsRowVersion()`. Then add a migration and update the database.
- [x] In the unit of work, catch `DbUpdateConcurrencyException` and throw your `ConcurrencyException`.
- [x] Map `ConcurrencyException` to **409 Conflict** in `GlobalExceptionHandler`, with a `detail` that tells the client to retry.
- [x] **The test:** create a product with stock 1. Fire **two** `POST /orders` for it at the same time (for example two background jobs in PowerShell with `Start-Job`, or two `curl` commands run in parallel). Exactly one must return `201`; the other must return `409`. Run it a few times.
- [x] Check the stock afterwards: it must be `0`, never `-1`. And check that the loser left **no order row** behind (the transaction rolled back).

### Step 8: Health check

- [x] Add `AddDbContextCheck<ShopDbContext>()` to the health checks. `/health` is now a readiness check.
- [x] Test it: `docker compose stop`, then `GET /health` must return `503 Unhealthy`; start the container again and it must recover.

### Step 9: Look under the hood

- [x] Turn on EF command logging in Development: set `"Microsoft.EntityFrameworkCore.Database.Command": "Information"` in `appsettings.Development.json`.
- [x] Place an order and read the SQL EF sent. How many statements? Where is the transaction (`BEGIN`/`COMMIT`)? Find the `UPDATE` of the product with `WHERE ... AND [RowVersion] = @p`.
- [x] Call `GET /orders/{id}` and confirm it is **one** query with a join, not one query per line.
- [x] In your SQL client, turn on the **actual execution plan** and run that query. Is the lookup an index **seek** on the primary key? What would a scan mean?
- [x] Optional: query orders by customer id, look at the plan, add an index on `CustomerId`, and compare.

### Step 10: Wrap up

- [x] `dotnet build`: 0 warnings, 0 errors. `dotnet test`: all green.
- [x] Commit in small steps with Conventional Commits (`test:` before `feat:` for Step 2). *(Done, but each step's tests and code went into one `feat:` commit, so unlike Day 3 the history does not show the test first.)*
- [x] Make sure no password is in git: check `git status`, `.env`, and your appsettings files.
- [x] In the main plan, set Day 4 to **Done** and tick its build checklist.
- [ ] Post the daily update in the team channel.

---

## Check yourself

You've finished Day 4 when you can answer these without looking. Cover the answers below and test yourself.

### 1. Why must `DbContext` be scoped?

It is **not thread-safe**, and it **remembers** everything it loads and changes. Scoped gives each request its own.

A singleton would share one between all requests: concurrency errors, stale data, and one request saving another's unfinished changes.

### 2. What does `SaveChanges` do about transactions?

It saves all pending changes in **one transaction**: all or nothing.

You need your own transaction when one `SaveChanges` is not enough, for example two saves that must succeed together, or mixing it with raw SQL.

### 3. How does a `rowversion` stop two orders for the last item?

The row's version changes on every update, and EF checks it:

```sql
UPDATE Products SET Stock = @new WHERE Id = @id AND RowVersion = @versionIRead;
```

- Both requests read version 1.
- The first updates the row. It is now version 2.
- The second finds **0 rows**. Everything rolls back and the API returns **409**.

(If the second reads *after* the first saved, it gets 400 "Not enough stock".)

### 4. Clustered vs non-clustered index; seek vs scan

- **Clustered:** the table itself, sorted by the key. One per table.
- **Non-clustered:** a separate lookup list pointing to the rows. Many per table.
- **Seek:** jumps to the matching rows using an index.
- **Scan:** reads every row, so it gets slower as the table grows. On a tiny table that is fine.

### 5. Tracking vs `AsNoTracking`, and N+1

- **Tracking:** EF watches the entity and saves your changes. Use it to **modify**.
- **`AsNoTracking`:** no watching, lighter. Use it to **read**.
- **N+1:** 1 query for a list, then 1 more for each item. `GET /orders/{id}` avoids it by loading the lines in the same query.

Placing an order still runs one `SELECT` per product. That is fine for small orders.

### 6. Why set `decimal(18,2)` explicitly?

The column **rounds** to its scale without warning. Money precision should be your decision, visible in the code and the migration, not a default.

### 7. What can go wrong under `READ COMMITTED`?

It only stops you reading uncommitted data. Two requests can still both read stock 1 and both sell it: a **lost update**.

We fixed it with `rowversion` (question 3): no locks, same isolation level, and the loser retries.
