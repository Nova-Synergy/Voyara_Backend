# F22 Culture, Customs and Local Rules

All three kinds are the existing `LocalRule` aggregate. The kind comes from `RuleType`, so the Domain model is unchanged
(except two additive `RuleScope.ForCountry(int)` / `ForCity(int)` overloads, because Country and City ids are `int`).

| Kind | Route segment | Rule types |
|---|---|---|
| Culture | `culture` | Religious, Behavior |
| Customs | `customs` | DressCode, Custom |
| Local rules | `local-rules` | LocalLaw, RestrictedArea, Photography, Safety |

This grouping is an assumption: change `RuleKinds` (Application/CultureRules/RuleKind.cs) if you want another one.

## Endpoints
Admin (role Admin), `api/v1/admin/{culture|customs|local-rules}`:
- `GET` list (filters scopeType, scopeId, type, isOfficial, page from 1, pageSize max 100)
- `GET {id}`, `POST`, `PUT {id}` (type, isOfficial, source), `DELETE {id}` (soft delete)
- `PUT {id}/translations/{languageCode}` add or replace, `DELETE {id}/translations/{languageCode}` (last one is protected)
- `POST {id}/review` sets LastReviewedAt

Public: `GET api/v1/destinations/{id}/culture-rules?language=&kind=` returns culture, customs and local rules that apply
to a published destination (destination, city and country rules; destination first). Language: exact, base (ar-EG to ar), en, first.
Cached under tag `culture-rules`; every command invalidates it.

ScopeId is an int for Country/City and a Guid for Destination; the target must exist.

## Migration
Tables `local_rules` and `local_rule_translations` (no geometry, no provider-specific types) are already in the model.
The SQL Server script generated from the mapping is in this commit's harness output (`dotnet test tests/F22.IsolatedHarness`
writes `f22-sqlserver-script.sql` to its bin folder). Migration commands: see docs/identity-review-followup.md.

## Tests
`tests/Voyara.Application.UnitTests/CultureRules/CultureRulesTests.cs` (handlers, validators, kinds).
`tests/F22.IsolatedHarness` compiles only F22 files plus SQLite/SQL Server EF checks, because the full solution does not build.
