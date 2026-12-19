# Day 2: ASP.NET Core in depth

**Goal:** ShopLite returns proper errors, reads settings from config, reports its health and writes structured logs.

**Done when:** a bad request returns a ProblemDetails JSON body, and the logs show structured fields.

**Time:** about 1 hour of theory, then 2–3 hours of building.

---

## Part 1: Theory (about 1 hour)

Tick each topic when you can explain it in your own words.

- [x] **Request pipeline and middleware order.** Each middleware can run code before and after the next one. Why does exception handling come first and endpoints come last?
  - Read: [ASP.NET Core middleware](https://learn.microsoft.com/aspnet/core/fundamentals/middleware/)
- [x] **Minimal APIs vs controllers.** Know both styles and when each fits.
  - Read: [Choose between controller-based APIs and minimal APIs](https://learn.microsoft.com/aspnet/core/fundamentals/apis)
- [x] **Configuration sources and their order.** `appsettings.json`, then `appsettings.{Environment}.json`, user secrets, environment variables, command line. Later sources win.
  - Read: [Configuration in ASP.NET Core](https://learn.microsoft.com/aspnet/core/fundamentals/configuration/)
- [x] **Options pattern.** `IOptions<T>` (read once), `IOptionsSnapshot<T>` (re-read per request, scoped), `IOptionsMonitor<T>` (singleton, change notifications). Validating options at startup with `ValidateOnStart()`.
  - Read: [Options pattern](https://learn.microsoft.com/aspnet/core/fundamentals/configuration/options)
- [x] **Environments.** `ASPNETCORE_ENVIRONMENT`; `Development` vs `Production`; why Swagger only runs in Development.
- [x] **Logging.** `ILogger<T>`, log levels, message templates (`"Created {ProductId}"`, not string interpolation), log scopes.
  - Read: [Logging in .NET](https://learn.microsoft.com/dotnet/core/extensions/logging)
- [x] **Error handling.** `UseExceptionHandler`, `IExceptionHandler` (new in .NET 8), `AddProblemDetails()`, ProblemDetails fields (`type`, `title`, `status`, `detail`, `instance`) from RFC 9457.
  - Read: [Handle errors in ASP.NET Core APIs](https://learn.microsoft.com/aspnet/core/fundamentals/error-handling-api)
- [x] **Health checks.** Liveness vs readiness; how SQL Server and Redis checks get added on Days 4 and 5.
  - Read: [Health checks](https://learn.microsoft.com/aspnet/core/host-and-deploy/health-checks)
- [x] **`HttpClientFactory`** (concept only, ShopLite doesn't call other APIs yet). Why `new HttpClient()` per request is a problem.

---

## Part 2: Build (2–3 hours)

Run the API after each step and test it from Swagger or `ShopLite.Api.http`. Commit after each step that works.

### Step 1: Errors as ProblemDetails

- [x] In `ShopLite.Domain`, add `DomainException` (a broken business rule) and `NotFoundException` (a missing resource).
- [x] In `ShopLite.Api`, add a `GlobalExceptionHandler : IExceptionHandler` that maps:
  - `DomainException` → **400 Bad Request**
  - `NotFoundException` → **404 Not Found**
  - anything else → **500**, with no exception details in Production
- [x] In `Program.cs`, register `AddProblemDetails()` and `AddExceptionHandler<GlobalExceptionHandler>()`, and put `app.UseExceptionHandler()` **first** in the pipeline.
- [x] Add `app.UseStatusCodePages()` so a bare 404 also gets a ProblemDetails body.
- [x] Test: throw a `DomainException` on purpose and check the 400 response body. Then remove the test code.

### Step 2: Input validation for `POST /products`

.NET 8 minimal APIs do not validate request bodies by themselves (.NET 10 does). Pick one approach:

- [x] **Option A (recommended for today):** check the request in the endpoint and return `TypedResults.ValidationProblem(errors)`:
  - `Name` is required and at most 100 characters
  - `Price` is above 0
  - `Stock` is 0 or more
- [ ] **Option B (skipped, alternative to A):** FluentValidation with an endpoint filter.
- [x] Test: `POST /products` with `{"name":"","price":0,"stock":-1}` returns **400** with all 3 errors in the `errors` field.

### Step 3: `DiscountOptions` from configuration

- [x] Add a `DiscountOptions` class with `Enabled` (bool), `Threshold` (decimal) and `Percent` (decimal), plus `const string SectionName = "Discount"`.
- [x] Add the section to `appsettings.json`:
  ```json
  "Discount": { "Enabled": false, "Threshold": 100, "Percent": 10 }
  ```
- [x] Bind it with `builder.Services.AddOptions<DiscountOptions>().BindConfiguration("Discount").ValidateDataAnnotations().ValidateOnStart()`.
- [x] Add rules: `Threshold` > 0, `Percent` between 0 and 100.
- [x] Test: set `Percent` to 150 in `appsettings.Development.json`. The app must **fail at startup**. Then set it back.
- [x] Test: override a value with an environment variable (`Discount__Enabled=true`) and check that it wins.

### Step 4: Health checks

- [x] Add `builder.Services.AddHealthChecks()` and `app.MapHealthChecks("/health")`.
- [x] Test: `GET /health` returns `200 Healthy`.
- [x] Note for later: SQL Server is added on Day 4 and Redis on Day 5.

### Step 5: Structured logging

- [ ] Inject `ILogger` into the product endpoints and log with message templates:
  - `"Product {ProductId} created with price {Price}"`
  - `"Product {ProductId} not found"` (Warning level)
- [ ] Log each request (method, path, status code, duration). Use `app.UseHttpLogging()` with `AddHttpLogging(...)`, or write a small middleware of your own (good practice for the pipeline topic).
- [ ] Turn on the JSON console logger in Development (`builder.Logging.AddJsonConsole()`) and check that `ProductId` appears as its own field.
- [ ] Set log levels in `appsettings.json` (e.g. `Microsoft.AspNetCore` at `Warning` to cut noise).

### Step 6: Wrap up

- [ ] `dotnet build`: 0 warnings, 0 errors.
- [ ] Update `ShopLite.Api.http` with a bad request, a 404 request and `/health`.
- [ ] Commit with a Conventional Commit message, e.g. `feat: ProblemDetails errors, options, health checks and structured logging`.
- [ ] In the plan, set Day 2 to **Done** and tick its build checklist.
- [ ] Post the daily update in the team channel.

---

## Check yourself

You've finished Day 2 when you can answer these without looking:

1. What happens if `UseExceptionHandler()` is placed after `MapProductEndpoints()`?
2. What is the difference between `IOptions<T>`, `IOptionsSnapshot<T>` and `IOptionsMonitor<T>`? Which one can a singleton use?
3. Config has `Discount:Enabled = false` in `appsettings.json` and `Discount__Enabled=true` as an environment variable. Which wins, and why?
4. Why write `logger.LogInformation("Created {ProductId}", id)` instead of `$"Created {id}"`?
5. What fields does a ProblemDetails body have, and which one should never leak details in Production?
6. Why validate options at startup instead of when they're first used?
7. What is the difference between a liveness check and a readiness check?
