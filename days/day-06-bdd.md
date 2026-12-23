# Day 6: BDD

**Goal:** ShopLite's behaviour is described in feature files that a non-developer can read, and those files run as tests against the real API.

**Done when:** `dotnet test` runs unit and acceptance tests together, all green, without Docker, and a non-developer can read the feature files.

**Time:** about 1 hour of theory, then 3 hours of building.

---

## Part 1: Theory (about 1 hour)

Tick each topic when you can explain it in your own words. The links are from memory, so fix any that are broken.

- [ ] **What BDD is.** Shared understanding first, a test tool second. The three amigos; example mapping.
  - Read: [Introducing BDD](https://dannorth.net/introducing-bdd/)
- [ ] **Gherkin.** `Feature`, `Scenario`, `Given`/`When`/`Then`, `Background`, `Scenario Outline` with `Examples`, data tables.
  - Read: [Gherkin reference](https://cucumber.io/docs/gherkin/reference/)
- [ ] **Good scenarios.** Business words, not clicks or URLs; one behaviour each.
- [ ] **Reqnroll.** Bindings, hooks, context injection.
  - Read: [Reqnroll documentation](https://docs.reqnroll.net/)
- [ ] **In-process API testing.** `WebApplicationFactory`, replacing services for a test.
  - Read: [Integration tests in ASP.NET Core](https://learn.microsoft.com/aspnet/core/test/integration-tests)

---

## Part 2: Build (3 hours)

### Step 0: Setup

- [x] Add to `ShopLite.AcceptanceTests`: `Reqnroll.xUnit` 3.3.4, `Microsoft.AspNetCore.Mvc.Testing` 8.0.34, `Microsoft.EntityFrameworkCore.Sqlite` 8.0.34.

### Step 1: A test host without Docker

- [x] A `WebApplicationFactory<Program>` that uses SQLite in memory and an in-memory cache. Keep one SQLite connection open, or the database disappears.
- [x] Run it in a `Testing` environment, so the app does not apply SQL Server migrations; create the tables with `EnsureCreated`.
- [x] Each scenario gets its own database.
- [x] Note: SQLite does not fill `rowversion`, so these tests prove nothing about concurrency. Day 4's test on SQL Server does.

### Step 2: `PlaceOrder.feature`

- [x] Write three scenarios first: an order reduces stock; too large a quantity is rejected and stock is unchanged; the discount applies at 100 or more when the flag is on.
- [x] Add step definitions until they pass.

### Step 3: Discount threshold outline

- [x] A `Scenario Outline` with `Examples` for subtotals 99.99, 100 and 150.

### Step 4: `CancelOrder.feature`, written first

- [x] Scenarios: cancelling restores stock; cancelling twice fails. Run them and watch them fail.
- [x] Unit tests for a cancel handler, then the handler: tracked order, stock added back, one save, cache entries removed after it.
- [x] `POST /orders/{id}/cancel`: 200 on success, 404 unknown order, 400 already cancelled.

### Step 5: Wrap up

- [x] `dotnet build`: 0 warnings, 0 errors. `dotnet test`: unit and acceptance tests green with Docker **stopped**.
- [x] Read the feature files as a non-developer would. Remove technical words.
- [x] In the main plan, set Day 6 to **Done** and tick its build checklist.
- [ ] Post the daily update in the team channel.

---

## Check yourself

Cover the answers below and test yourself.

### 1. What problem does BDD solve that unit tests do not?

**Misunderstanding.** Unit tests show the code does what the developer meant. BDD makes business, dev and QA agree on examples first, written so all of them can read them.

### 2. What are the three amigos, and when do they meet?

Business (what is needed), developer (how to build it) and QA (what can go wrong). They meet **before** the work is built, to agree on examples.

### 3. When is a `Scenario Outline` better than separate scenarios?

When the **same behaviour** is checked with different values, like the discount at 99.99, 100 and 150. Use separate scenarios when the story differs.

### 4. Why "the customer orders 2 keyboards" and not "POST /orders"?

Non-developers can read it, and it survives a technical change: a new URL changes only the step code, not the scenario.

### 5. What can SQLite tests miss that SQL Server would catch?

`rowversion` conflicts (two orders at once), SQL Server migrations, and differences in types, `decimal` handling, collation and locking.

### 6. Acceptance tests or unit tests?

**Acceptance:** a few key behaviours the business cares about, through the whole API. **Unit:** all the edge cases and rules, because they are fast and point straight at the fault.
