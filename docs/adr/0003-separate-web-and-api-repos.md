# ADR-0003: segma-web and segma-api as separate projects

- **Status:** Accepted — 2026-11-30
- **Context:** The team works on the frontend (Next.js) and the backend (.NET) independently and deploys them independently.
- **Decision:** Two folders/repositories under `Segma/`: `segma-web` and `segma-api`. The contract between them is the OpenAPI document of segma-api; segma-web generates its types from it (`npm run gen:api`).
- **Consequences:** CORS must list the web origins. Contract changes are additive; breaking changes go to `/api/v2`.
