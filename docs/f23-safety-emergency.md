# F23 Safety and Emergency Information

## What the Domain already had, and what was added
Existing: `SafetyGuide` (title + steps), `EmbassyContact`, enum `EmergencyType`. None had persistence, Application or API code.
The UML (CLS-05, ERD-04) also says emergency contacts attach to a country, city or destination through (Scope, ScopeId), but
no such entity existed. Additive Domain changes (nothing existing was changed in behavior):
- New `EmergencyContact` (Type, Scope, Name, PhoneNumber, Notes). It reuses the `RuleScope` value object.
- `RuleScope.ForCountry(int)` / `ForCity(int)` (Country and City ids are int). Same two overloads as in F22, so merging both is clean.

## Mapping of the four tasks (assumption: change it if your split differs)
| Task | Meaning here | Admin route |
|---|---|---|
| F23-01 Safety Information CRUD | `SafetyGuide` | `api/v1/admin/safety-guides` |
| F23-02 Emergency Information CRUD | `EmbassyContact` | `api/v1/admin/embassies` |
| F23-03 Emergency Contacts Management | `EmergencyContact` | `api/v1/admin/emergency-contacts` |
| F23-04 Safety Information Retrieval | public, by destination | see below |

All admin routes (role Admin): `GET` list (paged from 1, max 100), `GET {id}`, `POST`, `PUT {id}`, `DELETE {id}` (soft delete).
Embassy update cannot change the two country codes; emergency contact update cannot change the scope (same rule as local rules).
Filters: embassies `hostCountryCode`, `nationalityCode`; emergency contacts `type`, `scopeType` + `scopeId`; guides `search`.
`scopeId` is an int for Country/City and a Guid for Destination, and the target must exist.

## Public retrieval (F23-04)
- `GET api/v1/destinations/{id}/safety?nationality=EG`: published destinations only (404 otherwise). Returns emergency numbers of the
  destination, its city and its country (destination first), the embassies located in the destination's country (optionally only those of
  `nationality`), and all safety guides. Cached 10 min under tags `safety-emergency` and `destinations`; every command invalidates the tag.
- `GET api/v1/safety-guides` (paged, `search`) and `GET api/v1/safety-guides/{id}`.
`SafetyGuide` has no place or language in the Domain, so guides are general, not per destination.

## Layering
Ports in `Application/SafetyEmergency/Ports.cs`: `ISafetyGuideRepository`, `IEmbassyContactRepository`, `IEmergencyContactRepository`,
`ISafetyScopeLookup`. Implementations in `Infrastructure/Persistence/Repositories/SafetyEmergency`, registered in
`InfrastructureServiceExtensions`. Three DbSets added to `VoyaraDbContext`.

## Migration readiness
Configurations in `Persistence/Configurations/LocalInfo` (the folder was empty): tables `safety_guides` (Steps stored as a JSON
`nvarchar(max)` with a value comparer), `embassy_contacts` (index on host country + nationality), `emergency_contacts`
(owned scope in `Scope`/`ScopeId` columns with an index). Soft delete query filters on all three. No geometry or provider-specific types.
The SQL Server script generated from this mapping is `docs/f23-sqlserver-script.sql`. Migration commands: `docs/identity-review-followup.md`.
Nothing is seeded.

## Tests
`tests/Voyara.Application.UnitTests/SafetyEmergency/SafetyEmergencyTests.cs` (handlers, validators, retrieval order and filtering).
`tests/F23.IsolatedHarness` (not in the sln) compiles only F23 files and adds SQLite round trips plus the SQL Server script check,
because the full solution does not build because of other code. Run: `dotnet test tests/F23.IsolatedHarness`.
