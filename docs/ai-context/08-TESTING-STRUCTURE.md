# Testing Structure Documentation

## 1. Test Projects & Frameworks

| Test Project | Target Framework | Testing Framework & Packages | Project References |
| :--- | :--- | :--- | :--- |
| `tests/Voyara.Application.UnitTests` | `net8.0` | `Microsoft.NET.Test.Sdk` `17.12.0`, `xunit` `2.9.2`, `xunit.runner.visualstudio` `2.8.2` | `Voyara.Application` |
| `tests/Voyara.ArchitectureTests` | `net8.0` | `Microsoft.NET.Test.Sdk` `17.12.0`, `NetArchTest.Rules` `1.3.2`, `xunit` `2.9.2`, `xunit.runner.visualstudio` `2.8.2` | All 6 `src/` projects (`SharedKernel`, `Domain`, `Application`, `Infrastructure`, `Api`, `Worker`) |

---

## 2. Test Organization & Coverage Inventory

### `Voyara.Application.UnitTests`
Uses xUnit `[Fact]` tests with in-file private fake repositories/unit-of-work implementations (no mocking library).

1. **`Catalog/DestinationsHandlersTests.cs`** (`DestinationsHandlersTests`)
   - **Covers:** `CreateDestinationCommandHandler`, `UpdateDestinationCommandHandler`, `Destination`, `GeoPoint`, `DestinationStatus`.
   - **Doubles:** Private `FakeDestinationRepository`, `FakeUnitOfWork`.
   - **Tests (4):** Draft creation, missing destination (`NotFound`), archived destination (`Conflict`), and field updates.

2. **`Domain/CityAndCountryIdentityTests.cs`** (`CityAndCountryIdentityTests`)
   - **Covers:** `RuleScope`, `Country`, `City`, `GuideProfile`, `CityTransport`, `Journey`, `JourneyItem`.
   - **Tests (8):** `Guid` identity equality on `City` / `BaseEntity` and `Guid` `CityId`/`CountryId` validation across domain entities and value objects.

3. **`Geography/CitiesHandlersTests.cs`** (`CitiesHandlersTests`)
   - **Covers:** `CreateCityCommandHandler`, `UpdateCityCommandHandler`, `DeactivateCityCommandHandler`, `ActivateCityCommandHandler`, `Country`, `City`.
   - **Doubles:** Private `FakeCountryRepository`, `FakeUnitOfWork`.
   - **Tests (4):** Missing country (`NotFound`), city creation on country, city relocation, and active/inactive toggling.

4. **`Geography/CountriesHandlersTests.cs`** (`CountriesHandlersTests`)
   - **Covers:** `CreateCountryCommandHandler`, `UpdateCountryCommandHandler`, `DeactivateCountryCommandHandler`, `ActivateCountryCommandHandler`, `CreateCountryCommandValidator`, `UpdateCountryCommandValidator`.
   - **Doubles:** Private `FakeCountryRepository`, `FakeUnitOfWork`.
   - **Tests (6):** Country creation, duplicate ISO code (`Conflict`), missing country (`NotFound`), currency/timezone update, active/inactive toggling, and validator input rejection.

### `Voyara.ArchitectureTests`
- Currently contains only `Voyara.ArchitectureTests.csproj` with `NetArchTest.Rules` referenced; **no `.cs` test files exist yet**.
