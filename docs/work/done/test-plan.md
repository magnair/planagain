# Backend Test Plan

## Overview
Two xUnit test projects (`backend.UnitTests` and `backend.IntegrationTests`) covering all services and controllers. Unit tests mock dependencies with NSubstitute (controllers) or use EF Core InMemoryDatabase (services). Integration tests use `WebApplicationFactory` with InMemoryDatabase for full HTTP pipeline. All tests follow `// Arrange`, `// Act`, `// Assert`.

## Test Results
- **Unit tests**: 99 passed
- **Integration tests**: 16 passed
- **Total**: 115 tests, all green

## Project Structure

```
backend.Tests/
├── backend.UnitTests/
│   ├── backend.UnitTests.csproj
│   ├── GlobalUsings.cs
│   ├── Helpers/
│   │   ├── DbContextFactory.cs         (InMemoryDatabase factory, unique DB per test)
│   │   └── ControllerTestHelper.cs     (sets up ClaimsPrincipal on controllers)
│   ├── Services/
│   │   ├── AuthServiceTests.cs         (5 tests)
│   │   ├── BoardServiceTests.cs        (17 tests)
│   │   ├── BoardInviteServiceTests.cs  (9 tests)
│   │   ├── ColumnServiceTests.cs       (9 tests)
│   │   └── CardServiceTests.cs         (15 tests)
│   └── Controllers/
│       ├── AuthControllerTests.cs      (2 tests)
│       ├── BoardsControllerTests.cs    (10 tests)
│       ├── CardsControllerTests.cs     (16 tests)
│       ├── ColumnsControllerTests.cs   (8 tests)
│       └── InvitesControllerTests.cs   (8 tests)
└── backend.IntegrationTests/
    ├── backend.IntegrationTests.csproj
    ├── GlobalUsings.cs
    ├── CustomWebApplicationFactory.cs  (replaces Npgsql + Google OAuth)
    ├── BoardsApiTests.cs               (4 tests)
    ├── ColumnsApiTests.cs              (3 tests)
    ├── CardsApiTests.cs                (5 tests)
    └── InvitesApiTests.cs              (4 tests)
```

## Tech Stack

| Package | Purpose |
|---------|---------|
| xunit 2.9 | Test framework |
| NSubstitute 5.3 | Mocking (controllers, IConfiguration) |
| Microsoft.EntityFrameworkCore.InMemory 9.0.4 | Database for service tests |
| FluentAssertions 7.2 | Readable assertions |
| Microsoft.AspNetCore.Mvc.Testing 9.0.4 | WebApplicationFactory for integration tests |

## Test Patterns

### Service Tests (InMemoryDatabase)
- Each test gets a fresh `KanbanDbContext` with a unique in-memory DB name
- Services are constructed with real DbContext (not mocked)
- Seed data via helper methods (`SeedBoardWithOwner`, `SeedBoardWithColumn`)
- AuthService uses NSubstitute for `IConfiguration` (JWT settings)

### Controller Tests (NSubstitute)
- Mock all injected services (`IBoardService`, `ICardService`, etc.)
- Mock `IHubContext<KanbanHub>` → `IHubClients` → `IClientProxy` for SignalR assertions
- Use `ControllerTestHelper.SetupUser()` to set `ClaimsPrincipal` with UserId
- Verify HTTP response types and SignalR broadcasts

### Integration Tests (WebApplicationFactory)
- `CustomWebApplicationFactory` replaces PostgreSQL with InMemory, Google OAuth with `TestAuthHandler`
- `TestAuthHandler` reads user identity from custom HTTP headers (`X-Test-UserId`, etc.)
- `CreateAuthenticatedClient()` helper returns pre-configured `HttpClient`
- `SeedDatabase()` helper for test data setup
- `ReadJsonAsync<T>()` extension handles `JsonStringEnumConverter` for deserialization

## Test Coverage by Service

### AuthService (5 tests)
- Google callback: new user, existing GoogleId, existing email (linking)
- GetCurrentUser: valid ID, invalid ID

### BoardService (17 tests)
- CRUD: create with auto-membership, get with access check, update as owner/viewer, delete as owner/non-owner
- Members: add (owner/non-owner/already-member/not-found), update role (owner/self), remove (owner/self/owner-self-block)

### ColumnService (9 tests)
- CRUD: list ordered, create with auto-order, update name, delete
- Access: viewer rejected, no-access empty list
- Reorder: valid, count mismatch, invalid ID

### CardService (15 tests)
- CRUD: list with relations, create with auto-order, update fields, delete
- Move: same board, cross-board rejection
- Labels: create, add (new/idempotent), remove (found/not-found)
- Assignees: add (new/idempotent), remove

### BoardInviteService (9 tests)
- Create: owner/non-owner, code generation
- List: owner/non-owner
- Revoke: owner/non-owner
- Redeem: valid code, already member, invalid code, case-insensitive

## Running Tests

```bash
# All tests
dotnet test

# Unit tests only
dotnet test backend.Tests/backend.UnitTests/

# Integration tests only
dotnet test backend.Tests/backend.IntegrationTests/

# With coverage
dotnet test --collect:"XPlat Code Coverage"
```

## Design Decisions

- **InMemoryDatabase for services**: Services only depend on `KanbanDbContext`, so InMemoryDatabase provides real EF behavior without mocking. Each test uses a unique DB name for isolation.
- **NSubstitute for controllers**: Controllers depend on service interfaces + IHubContext, best mocked to isolate controller logic.
- **FluentAssertions**: Included for readable assertions (`result.Should().BeNull()`).
- **Test naming**: `MethodName_Scenario_ExpectedBehavior` convention.
- **No Moq**: NSubstitute chosen per project preference.

## Known Limitations

1. **EF Core InMemory doesn't enforce FK/unique constraints** — constraint violation tests would need SQLite in-memory mode.
2. **CardsController.GetBoardIdForColumn** creates its own DI scope — covered by integration tests, not unit tests.
3. **AuthTests not implemented** — Google OAuth flow can't be meaningfully tested via integration tests without significant mocking. Auth is covered by unit tests on `AuthService`.
