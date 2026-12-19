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

- [x] Inject `ILogger` into the product endpoints and log with message templates:
  - `"Product {ProductId} created with price {Price}"`
  - `"Product {ProductId} not found"` (Warning level)
- [x] Log each request (method, path, status code, duration). Use `app.UseHttpLogging()` with `AddHttpLogging(...)`, or write a small middleware of your own (good practice for the pipeline topic).
- [x] Turn on the JSON console logger in Development (`builder.Logging.AddJsonConsole()`) and check that `ProductId` appears as its own field.
- [x] Set log levels in `appsettings.json` (e.g. `Microsoft.AspNetCore` at `Warning` to cut noise).

### Step 6: Wrap up

- [x] `dotnet build`: 0 warnings, 0 errors.
- [x] Update `ShopLite.Api.http` with a bad request, a 404 request and `/health`.
- [x] Commit with a Conventional Commit message, e.g. `feat: ProblemDetails errors, options, health checks and structured logging`.
- [x] In the plan, set Day 2 to **Done** and tick its build checklist.
- [ ] Post the daily update in the team channel.

---

## Check yourself

You've finished Day 2 when you can answer these without looking. Cover the answers below and test yourself.

### 1. What happens if `UseExceptionHandler()` is placed after other middleware?

The handler only catches exceptions thrown by middleware registered **after** it. Everything before it is unprotected. That is why it sits near the top of the pipeline, with only `RequestLoggingMiddleware` before it.

Note: in minimal APIs the order of `Map*` calls against `Use*` calls does not matter, because ASP.NET Core adds the endpoint middleware at the end of the pipeline automatically. So moving the handler below `MapProductEndpoints()` would not break it. Moving it below `UseSwagger()` or a custom middleware would.

### 2. `IOptions<T>`, `IOptionsSnapshot<T>` and `IOptionsMonitor<T>`

| | Lifetime | When the value is read | Can a singleton use it? |
| --- | --- | --- | --- |
| `IOptions<T>` | Singleton | Once, at startup. It never changes. | Yes |
| `IOptionsSnapshot<T>` | Scoped | Again on each request, so it sees config changes | **No**, a singleton cannot depend on a scoped service |
| `IOptionsMonitor<T>` | Singleton | Always current (`CurrentValue`), with an `OnChange` callback | Yes |

For a live-changing value inside a singleton, use `IOptionsMonitor<T>`.

### 3. `Discount:Enabled` in the JSON file vs the environment variable

The **environment variable wins**. Config providers load in order and later ones override earlier ones: `appsettings.json`, then `appsettings.{Environment}.json`, then user secrets, then environment variables, then the command line. The `__` in `Discount__Enabled` becomes the `:` section separator. Tested on Day 2: `Discount__Enabled=true` gave `enabled: true`, while `threshold` still came from the file.

### 4. `LogInformation("Created {ProductId}", id)` vs `$"Created {id}"`

The template keeps `ProductId` as its own **named field**. The JSON log output showed `"ProductId": "d270961e-..."`, and Application Insights can query by that field on Day 10. An interpolated string is only text: you cannot filter by id, and the message is no longer constant, so identical events cannot be grouped. Interpolation also builds the string even when the log level is off, while a template defers the work.

### 5. ProblemDetails fields

`type`, `title`, `status`, `detail` and `instance`, plus extension fields such as `errors` (validation) or `traceId`. The risky one is **`detail`**: an exception message or stack trace could leak SQL, paths or connection names. That is why `GlobalExceptionHandler` sets `detail` to `null` for a 500 in Production.

### 6. Validating options at startup

**Fail fast.** Without `ValidateOnStart()`, a bad value like `Percent: 150` stays hidden until the first request that reads it, possibly hours after deploying. With it, the app refuses to start and the error names the setting, so a deployment with bad config never takes traffic.

### 7. Liveness vs readiness

- **Liveness:** is the process alive and not frozen? If it fails, restart it. It should not check dependencies, or a database outage would restart every instance for no reason.
- **Readiness:** can it do real work right now, with SQL Server and Redis reachable? If it fails, stop sending it traffic, but do not restart it.

Today `/health` has no checks, so it is effectively liveness. Once the SQL Server and Redis checks are added (Days 4 and 5) it becomes readiness. A real setup often uses two endpoints, for example `/health/live` and `/health/ready`.
