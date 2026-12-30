# Copilot instructions

## Architecture

- The backend is a .NET 9 Clean/Onion solution. Keep the dependency direction `WebApi -> Infrastructure -> Application -> Domain`; Domain stays dependency-free. Application services use `ITotsToTopsDbContext`, implemented by the EF Core context in Infrastructure.
- Web API controllers under `TotsToTops.WebApi/Controllers` expose `/api` endpoints and delegate to Application services. Application DTO records under `TotsToTops.Application/Dtos` are the HTTP contract; validators are registered in `TotsToTops.Application/DependencyInjection.cs`. `Program.cs` composes the layers, returns RFC 7807 Problem Details, and migrates/seeds the database at startup.
- Curriculum is persisted in SQL Server and initialized by `TotsToTopsDbInitializer`. The frontend must load curriculum through the API; do not replace it with hardcoded boards, classes, subjects, skills, sets, or questions.
- Admin API changes normally flow through DTO/validator, service interface and implementation, then controller. Keep lifecycle rules in the Application service: question sets and workflows use their `/publish` endpoints to transition Draft to Published.
- The frontend is a standalone Angular application. `app.config.ts` configures HTTP and routing; `app.routes.ts` lazy-loads feature areas. Use `OnPush`, signals for component state, typed reactive forms, and typed services matching the Application DTOs. The functional API error interceptor surfaces Problem Details.
- SurveyJS schemas/questions and workflow `nodes`/`edges` are JSON persisted by the API. Preserve the existing graph contract: `LearningJudgmentService` needs node and edge arrays plus a decision node (`data.kind: "decision"` or `thresholdPercent`). Score conditions use strings such as `score >= 80`; remediation routing recognizes Booster labels or nodes with `data.questionSetType: "Booster"`. Keep graph-editor serialization compatible with this evaluator.
- Bulk import is `POST /api/questions/bulk-import`: JSON uses `BulkImportRequest`; CSV is sent as `text/csv` with `questionSetId` in the query. Required CSV columns are `PromptText,SkillTagCode,Options,CorrectAnswer`; `Options` is a JSON array of `{ "value": "...", "text": "..." }`, and `CorrectAnswer` must be valid JSON.

## Build and test

Run backend commands from `backend/`:

```powershell
dotnet restore TotsToTops.sln
dotnet build TotsToTops.sln -c Release
dotnet run --project TotsToTops.WebApi
```

The backend `http` launch profile listens on `http://localhost:5094`; the Angular dev proxy targets this URL.

Run frontend commands from `frontend/`:

```powershell
npm ci
npm start
npm run build
npm test -- --watch=false
npm test -- --watch=false --include=src/app/app.spec.ts
```

Use the `--include` path to run one Angular spec file. The frontend package currently has no lint script, and the .NET solution currently has no test project.

## Conventions

- Keep frontend API contracts aligned with C# DTO names, nullability, and enum values. ASP.NET JSON uses camel-case property names; status, difficulty, and question-set type enums are numeric.
- Store domain behavior and persistence in backend layers. Client-side checks improve form UX, but API validators and Application service rules remain authoritative.
- `EntityStatus` is `Draft=0`, `Published=1`, `Archived=2`; `QuestionSetType` is `Main=0`, `Booster=1`. Keep these aligned across the backend, API payloads, and Angular models.
- The backend CSV parser accepts JSON values in the `Options` and `CorrectAnswer` CSV cells; quote/escape those cells as CSV fields rather than introducing a second options encoding.
