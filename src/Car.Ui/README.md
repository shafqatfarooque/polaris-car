# CAR Angular frontend

Angular frontend served by the single Car.Api backend. No independent production frontend deployment is required.

- src/app/layout: existing root UI component/template/styles.
- src/app/core/http/api.ts: same-origin API calls and memory-only bearer token.
- src/app/core/models/car.models.ts: API data interfaces.
- src/app/app.config.ts and app.routes.ts: providers and routing configuration.
- public/assets: local brand assets. No external font or image network dependency.

From repository root: `npm --prefix src/Car.Ui ci` then `npm --prefix src/Car.Ui run build`. Output goes to Car.Api/wwwroot, which is ignored by Git. Start the backend and open https://localhost:7443 . The root README documents local SQL, secrets and named accounts.

The root component remains stateful; this structural refactor preserves its behavior rather than inventing a new routing/state framework. Future feature-component extraction should retain form validation, server allowed actions, upload progress, account permissions and browser regression coverage.
