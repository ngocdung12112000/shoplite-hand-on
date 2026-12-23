# Day 5: Redis

**Goal:** ShopLite reads products through a Redis cache, removes cache entries when data changes, and keeps working when Redis is down.

**Done when:** the second `GET /products/{id}` is served from Redis (check with `redis-cli MONITOR`), and stock is never stale after an order.

**Time:** about 1 hour of theory, then 2–3 hours of building.

---

## Part 1: Theory (about 1 hour)

Tick each topic when you can explain it in your own words. The links are from memory, so fix any that are broken.

- [ ] **What Redis is.** An in-memory key-value store: why it is fast, and what you can lose on a restart.
  - Read: [Redis documentation](https://redis.io/docs/latest/)
- [ ] **Data types.** String, hash, list, set, sorted set, and one use for each.
  - Read: [Data types](https://redis.io/docs/latest/develop/data-types/)
- [ ] **TTL and eviction.** `EXPIRE`, `TTL`, and what happens when memory is full.
  - Read: [Key eviction](https://redis.io/docs/latest/develop/reference/eviction/)
- [ ] **Caching patterns.** Cache-aside vs write-through; invalidation; why cached data can be stale.
  - Read: [Cache-Aside pattern](https://learn.microsoft.com/azure/architecture/patterns/cache-aside)
- [ ] **Cache stampede.** What it is and two ways to avoid it.
- [ ] **Other uses.** Distributed lock and rate limiter (know the idea).
- [ ] **.NET APIs.** `IDistributedCache` vs `IConnectionMultiplexer`; `HybridCache` in .NET 9.
  - Read: [Distributed caching in ASP.NET Core](https://learn.microsoft.com/aspnet/core/performance/caching/distributed)

---

## Part 2: Build (2–3 hours)

### Design rule for today

**Cache what you read, never what you change.** `PlaceOrderHandler` must keep loading products from SQL Server: it needs a tracked entity with a current `RowVersion`. Only the two `GET` endpoints use the cache, and they cache a small DTO, not the `Product` entity.

### Step 0: Setup

- [x] Start Docker Desktop and run `docker compose up -d`.
- [x] Add packages: `Microsoft.Extensions.Caching.StackExchangeRedis` 8.0.34 (Infrastructure) and `AspNetCore.HealthChecks.Redis` 8.0.1 (API, a community package).

### Step 1: Redis in Docker

- [x] Add a `redis` service to `docker-compose.yml`: image `redis:7-alpine`, port `6379:6379`, healthcheck `redis-cli ping`.
- [x] `docker compose up -d`, then `docker exec -it shoplite-redis redis-cli`.
- [ ] Try `SET`, `GET`, `EXPIRE`, `TTL`, `HSET`, `HGETALL`, `DEL`.

### Step 2: `ICacheService` (test-first)

- [x] Add `ICacheService` to Application: get, set with a lifetime, remove.
- [x] Implement it in Infrastructure over `IDistributedCache`, with JSON serialization.
- [x] A Redis error must not break the request: log a warning and treat it as a cache miss. Test this with a fake cache that throws.

### Step 3: Cached reads (test-first)

- [x] Move the two product reads into an Application class that uses `ICacheService` and `IProductRepository`.
- [x] `GET /products/{id}` cached for 5 minutes, `GET /products` for 1 minute. Do not cache "not found". *(The class is done; the endpoints switch to it in Step 5, after invalidation exists, so they are never stale.)*
- [x] Test: a cache hit does **not** call the repository. Test: a miss reads once and stores the result.

### Step 4: Invalidation (test-first)

- [x] After a product is created, remove the list entry.
- [x] After an order is saved, remove the list entry and each ordered product's entry.
- [x] Remove **after** `SaveChangesAsync`, never before. Test the order of the calls, and that a failed order removes nothing.

### Step 5: Wiring, health and Redis down

- [x] Register `AddStackExchangeRedisCache` with the connection string `ConnectionStrings:Redis` and short timeouts.
- [x] Add a Redis check to `/health`. Decide: should Redis being down report `Degraded` (still 200) or `Unhealthy` (503)? The API still works without it. *(Decided: `Degraded`, still HTTP 200.)*
- [x] `docker compose stop redis`: the endpoints must still answer, only slower. Start it again.

### Step 6: Prove it

- [ ] Run `redis-cli MONITOR` and call `GET /products/{id}` twice: the second call reads from Redis and sends no SQL.
- [ ] Place an order, then `GET` the product: the stock is the new value.

### Step 7: Wrap up

- [ ] `dotnet build`: 0 warnings, 0 errors. `dotnet test`: all green.
- [ ] Commit in small steps, `test:` before `feat:`.
- [ ] In the main plan, set Day 5 to **Done** and tick its build checklist.
- [ ] Post the daily update in the team channel.

---

## Check yourself

You've finished Day 5 when you can answer these without looking:

1. What is cache-aside? How is it different from write-through?
2. Why remove a cache entry after a change instead of updating it?
3. Can a reader still cache stale data even with invalidation? How? What limits the damage?
4. What happens if Redis is down at the moment you need to remove an entry?
5. What is a cache stampede and how would you prevent it?
6. Why must the place-order flow not read products from the cache?
7. `IDistributedCache` or `IConnectionMultiplexer`: when do you need the second one?
