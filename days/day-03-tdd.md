# Day 3: TDD

**Goal:** the ShopLite business rules (product, order, discount, place order) live in the Domain and Application layers, and every rule exists because a failing test asked for it.

**Done when:** 15+ unit tests pass, Domain coverage is 80% or more, and each git commit shows the test before the code.

**Time:** about 1 hour of theory, then 2–3 hours of building.

**The one habit that matters today:** never write production code without a failing test that asks for it. Red, green, refactor, in tiny steps.

---

## Part 1: Theory (about 1 hour)

Tick each topic when you can explain it in your own words.

- [x] **Red, green, refactor.** Write a failing test (red), write the simplest code that passes (green), clean up while the tests stay green (refactor). Why must you *see* the test fail first?
  - Read: Kent Beck, *Test-Driven Development: By Example*, chapters 1–17 (your main resource), or the summary in [Unit testing best practices](https://learn.microsoft.com/dotnet/core/testing/unit-testing-best-practices)
- [x] **The test pyramid.** Many fast unit tests, fewer integration tests, few acceptance tests. Where do ShopLite's Day 3, Day 4 and Day 6 tests sit?
  - Read: [The Test Pyramid](https://martinfowler.com/bliki/TestPyramid.html)
- [x] **Arrange-Act-Assert** and **one reason to fail per test**. A test with 3 asserts about 3 different things is 3 tests.
- [x] **Test naming.** `Method_WhenCondition_ExpectedResult`, for example `PlaceOrder_WhenStockIsTooLow_Throws`. A failing test name should tell you what broke without opening the test.
- [x] **xUnit basics.** `[Fact]` (one case) vs `[Theory]` with `[InlineData]` (many cases, one test); `Assert.Throws<T>`; a new class instance per test, so tests cannot share state by accident.
  - Read: [Getting started with xUnit.net](https://xunit.net/docs/getting-started/netcore/cmdline)
- [x] **Test doubles.** Dummy, stub (returns canned answers), fake (a simple working version, e.g. an in-memory repository), mock (checks that a call happened), spy. Stubs and fakes check **state**; mocks check **behaviour**.
  - Read: [Test Double](https://martinfowler.com/bliki/TestDouble.html) and, if you have time, [Mocks Aren't Stubs](https://martinfowler.com/articles/mocksArentStubs.html)
- [x] **NSubstitute** (or Moq): `Substitute.For<T>()`, `.Returns(...)`, `.Received(1)`. Know the idea of both; use NSubstitute today.
  - Read: [NSubstitute: Getting started](https://nsubstitute.github.io/help/getting-started/)
- [x] **Code coverage with `coverlet`.** What line and branch coverage measure, and why 100% coverage does not mean "no bugs".
  - Read: [Use code coverage for unit testing](https://learn.microsoft.com/dotnet/core/testing/unit-testing-code-coverage)

---

## Part 2: Build (2–3 hours)

### How every step works

For each test in the list:

1. **Red.** Write the test. Add the *minimal stub* so the code compiles, for example a method that does nothing or throws `NotImplementedException`. Run `dotnet test` and check that the test fails **for the right reason** ("expected an exception, got none"), not because of a typo or a compile error.
2. **Green.** Write the simplest code that passes. Do not add anything the tests don't ask for.
3. **Refactor.** Remove duplication, improve names. Run the tests again.
4. **Commit** red and green separately if you can: `test: product rejects a price of 0` then `feat: product rejects a price of 0`. This is how "each git commit shows the test before the code" becomes visible. A red commit leaves the test run failing, which is fine today because you work alone on `main`. From Day 7, with branch policies, you would push test and code together in one small PR.

Tip: warnings are errors in this solution, so an unused variable in a test breaks the build.

### Step 0: Setup

- [x] Add NSubstitute to the unit test project: `dotnet add tests/ShopLite.UnitTests package NSubstitute`.
- [x] Create folders in `tests/ShopLite.UnitTests`: `Domain/` and `Application/`.
- [x] Write one throwaway test (`Assert.True(true)`) and check `dotnet test` runs it. Delete it when the first real test exists.

### Step 1: `Product` rules (Domain)

Today `Product` accepts anything. Business rule 1: a price above 0, a stock of 0 or more.

| # | Test | Notes |
| --- | --- | --- |
| 1 | `Create_WhenPriceIsZeroOrNegative_Throws` | `[Theory]` with 0 and -1; expect `DomainException` |
| 2 | `Create_WhenStockIsNegative_Throws` | |
| 3 | `Create_WithValidData_SetsProperties` | |
| 4 | `RemoveStock_ReducesStock` | |
| 5 | `RemoveStock_WhenQuantityAboveStock_Throws` | stock 5, remove 6 |
| 6 | `RemoveStock_WhenQuantityEqualsStock_LeavesZero` | the boundary |
| 7 | `RemoveStock_WhenQuantityIsZeroOrNegative_Throws` | |
| 8 | `AddStock_IncreasesStock` | needed to put stock back on cancel |

- [x] Write the tests one at a time, red then green.
- [x] Refactor: `Product` currently uses a primary constructor, which makes validation awkward. Decide whether to switch to a normal constructor or a static factory (`Product.Create`) once the first validation test is green.

### Step 2: `Order` and `OrderLine` (Domain)

Business rules 2 and 5. Suggested shape (you decide the details):

- `OrderLine`: product id, quantity (above 0), unit price at order time, `LineTotal`.
- `Order`: customer id, lines (read-only from outside), `Subtotal`, `Discount`, `Total`, `Status` (new, placed, cancelled).
- `Place(...)` and `Cancel()` change the status. Placing is where the discount is applied.
- Keep `Order` free of framework types, so it stays easy to test.

| # | Test | Notes |
| --- | --- | --- |
| 1 | `Create_WithNoLines_Throws` | rule: at least 1 line |
| 2 | `OrderLine_WhenQuantityIsZeroOrNegative_Throws` | |
| 3 | `Subtotal_SumsAllLineTotals` | e.g. 2 x 10.00 + 1 x 5.50 = 25.50 |
| 4 | `Place_SetsStatusToPlaced` | |
| 5 | `Place_WhenAlreadyPlaced_Throws` | rule: cannot be placed twice |
| 6 | `Place_WithDiscount_ReducesTotal` | `Total = Subtotal - Discount` |
| 7 | `Cancel_WhenPlaced_SetsStatusToCancelled` | |
| 8 | `Cancel_WhenAlreadyCancelled_Throws` | rule: cancel works once |
| 9 | `Cancel_WhenNotPlaced_Throws` | |

- [x] Write the tests one at a time, red then green.
- [x] Decide how the discount reaches the order. A clean option: an `IDiscountPolicy` interface in Domain with `decimal Calculate(decimal subtotal)`, and `Order.Place(IDiscountPolicy policy)`. In the order tests use a fake or an NSubstitute stub for the policy.

### Step 3: `ThresholdDiscountPolicy` (Application)

Business rule 4. It uses the `DiscountOptions` you bound on Day 2 (`Enabled`, `Threshold`, `Percent`). In tests, create options without a host: `Options.Create(new DiscountOptions { Enabled = true, Threshold = 100, Percent = 10 })`.

| # | Test | Notes |
| --- | --- | --- |
| 1 | `Calculate_WhenDisabled_ReturnsZero` | even for a huge subtotal |
| 2 | `Calculate_WhenBelowThreshold_ReturnsZero` | 99.99 |
| 3 | `Calculate_WhenAtThreshold_ReturnsPercent` | 100 gives 10.00 (the boundary is inclusive) |
| 4 | `Calculate_WhenAboveThreshold_ReturnsPercent` | 150 gives 15.00 |
| 5 | `Calculate_UsesConfiguredPercent` | 25% of 200 gives 50.00 |
| 6 | `Calculate_RoundsToTwoDecimals` | pick an input that needs rounding, and decide the rounding rule |

- [x] Put cases 2, 3 and 4 in one `[Theory]` with `[InlineData]`. They still count as separate cases.
- [x] Think about money: use `decimal`, never `double`.

### Step 4: `PlaceOrderHandler` with fakes (Application)

Business rule 3 (the transaction comes on Day 4). The handler takes a customer id and a list of (product id, quantity), then:

1. loads each product, or throws `NotFoundException` if it does not exist (the API already maps it to 404);
2. builds the order, with the unit price taken from the product at that moment;
3. checks stock and reduces it (`Product.RemoveStock` throws `DomainException`);
4. places the order through the discount policy and saves it once.

You need a new `IOrderRepository` (for example `AddAsync(Order)`) in Application. `IProductRepository` already exists.

| # | Test | Notes |
| --- | --- | --- |
| 1 | `Handle_WhenProductDoesNotExist_ThrowsNotFound` | |
| 2 | `Handle_WhenStockIsTooLow_ThrowsDomainException` | and **nothing is saved** |
| 3 | `Handle_OnSuccess_SavesOrderOnce` | mock: `orders.Received(1).AddAsync(...)` |
| 4 | `Handle_OnSuccess_ReducesProductStock` | state check on the fake product repository |
| 5 | `Handle_UsesUnitPriceFromProduct` | |
| 6 | `Handle_WhenSubtotalReachesThreshold_AppliesDiscount` | |

- [x] Write a **hand-made fake** `FakeProductRepository` in the test project (a dictionary), and use **NSubstitute** for `IOrderRepository`. Notice when each one feels right: state vs behaviour.
- [x] Write the tests one at a time, red then green.

### Step 5: Coverage

- [x] Run `dotnet test --collect:"XPlat Code Coverage"`. The raw report is a `coverage.cobertura.xml` file under `TestResults/`.
- [x] Install a report tool to read it: `dotnet tool install -g dotnet-reportgenerator-globaltool`.
- [x] Generate a summary: `reportgenerator -reports:"tests/ShopLite.UnitTests/TestResults/**/coverage.cobertura.xml" -targetdir:coverage -reporttypes:TextSummary;Html -assemblyfilters:+ShopLite.Domain`.
- [x] Open the summary or `coverage/index.html`. Domain should be at **80% or more**. Look at the red lines in the HTML report: are they missing tests or code you do not need?
- [x] Make sure `TestResults/` and `coverage/` are not committed (check `.gitignore` and `git status`).

### Step 6: Wrap up

- [x] `dotnet build`: 0 warnings, 0 errors. `dotnet test`: all green, 15 or more tests.
- [x] `git log --oneline` shows tests before the code for each rule.
- [x] In the main plan, set Day 3 to **Done** and tick its build checklist.
- [ ] Post the daily update in the team channel.

---

## Check yourself

You've finished Day 3 when you can answer these without looking. Cover the answers below and test yourself.

### 1. Why must you watch a new test fail before writing the code?

A test that has never failed may not test anything: it could pass for the wrong reason or never be able to fail at all. Seeing it fail proves two things: it can detect the missing behaviour, and it fails for the **right reason** ("No exception was thrown"), not because of a typo or a compile error. On Day 3 some tests were green the moment they were written (`Create_WithValidData_SetsProperties`, the `AddStock` guard). For those we broke the code on purpose (a mutation check) to see them fail before trusting them.

### 2. Stub, fake and mock

- **Stub:** returns canned answers. `Substitute.For<IDiscountPolicy>()` returning 0 (or 5.00 for one subtotal) in the order tests.
- **Fake:** a simple, working implementation. `FakeProductRepository` is a dictionary that really stores and returns products.
- **Mock:** a double you use to check that a call happened. `_orders.Received(1).AddAsync(...)`.

`IProductRepository` used a **fake**, because the tests need to read the *state* afterwards (the stock went from 10 to 7, and stayed untouched when the order failed). `IOrderRepository` used a **mock**, because there is nothing to read back: all we care about is the *behaviour*, that the handler saved once, or never.

### 3. `Assert.Throws<DomainException>(...)` vs `try/catch`

`Assert.Throws` fails the test if nothing is thrown, or if the wrong type is thrown, and it returns the exception so you can check the message. A `try/catch` test passes silently when no exception happens unless you remember to add a failing line after the call. It is also longer and hides the intent. (`Assert.Throws` needs the exact type; `Assert.ThrowsAny` also accepts subclasses.)

### 4. "One reason to fail per test"

A test checks one behaviour, so when it fails you know what broke. A test that breaks the rule: place an order, then assert the status, the discount, the total, the stock and that it was saved. Five reasons to fail, and the name cannot say which one. Several asserts are fine when they describe **one** behaviour: `Place_WithNoDiscount_TotalEqualsSubtotal` checks `Discount` and `Total`, which are the same outcome.

### 5. `[Theory]` vs several `[Fact]`s

Use a `[Theory]` when the **same behaviour** is checked with different inputs: price 0 and -1, quantity 0 and -1, the discount threshold at 99.99, 100 and 150. Each case is reported separately (`price: 0`). Use separate `[Fact]`s when the setup or the expected behaviour differs.

### 6. 100% coverage but a bug

Coverage tells you which lines **ran**, not whether the tests check the right things. The early `RemoveStock` had `if(stock < quantity)` using the constructor parameter instead of the `Stock` property. Test 4 executed that line, so it was covered, but it was wrong: it compared against the original stock. Only a test with two removals in a row exposed it. Coverage also cannot see missing inputs or boundaries, tests with weak asserts, wrong requirements, or bugs that only appear when the pieces run together (concurrency, the database).

### 7. `IOptions<DiscountOptions>` instead of reading `appsettings.json`

The policy depends on an abstraction, not on a file. In a test, `Options.Create(new DiscountOptions { Enabled = true, Threshold = 100, Percent = 10 })` builds the configuration in one line: no host, no files, no disk, and every combination of enabled, threshold and percent is easy to test. In production the same class gets the values from `appsettings.json`, environment variables or Key Vault, validated at startup (Day 2), without changing a line of the policy.
