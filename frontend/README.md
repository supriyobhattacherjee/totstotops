# TotsToTops Web

Standalone Angular learning portal and curriculum administration console for the TotsToTops API.

## Run locally

```powershell
npm install
npm start
```

The Angular dev server listens on `http://localhost:4200` and proxies `/api` and `/health` to the backend at `http://localhost:5094` (the Web API's `http` launch profile). Start the backend separately. Production requests use same-origin `/api` URLs.

## Checks

```powershell
npm run build
npm test -- --watch=false
```

## Application areas

- `/admin`: curriculum overview, typed CRUD for boards, classes, subjects, skill tags, question sets and questions, JSON/CSV question import, SurveyJS preview, and `ngx-vflow` workflow authoring.
- `/student`: published practice-set catalog from the API.
- `/parent-dashboard`: student analytics lookup by student GUID.

All API contracts are defined in `src/app/core/models/application-dtos.ts` to mirror the Application DTO records.
