# SEGMA — Project Profile (Level 0)

| Item | Value |
|---|---|
| Project / client | SEGMA (سيجما) — own product |
| Business goal | Collect verified interest (students, academics, experts, companies, faculties) to prove demand to the investor and seed Level 1 |
| Phases | Level 0 now: landing page + waitlist. **Out of scope:** public accounts, profiles, verification, magazine CMS, podcast pages, search, AI, payments |
| Frontend | Next.js (App Router) — public page, SEO critical (standards §2.1) |
| Database / hosting | PostgreSQL 17 (ADR-0001); containers, provider-agnostic |
| Modules now | Directory (Person), Engagement (Waitlist, Consent, Outbox) — ADR-0004 |
| Languages | Arabic (primary, default route `/ar`), English (`/en`) |
| Currency / display timezone | None yet / Africa/Cairo (stored UTC) |
| Roles | SuperAdmin, Editor (internal team, 2FA) — ADR-0002 |
| Users now / in a year | ~1–3k waitlist sign-ups / Level 1 target: thousands of profiles, tens of faculties |
| Performance | Standards §10 defaults |
| External services | SMTP (transactional email), Cloudflare Turnstile |
| Legal / privacy | Egypt PDPL 151/2020 — consent records with text version; privacy page is a DRAFT pending legal review |
| Exceptions to standards | PostgreSQL (ADR-0001); separate web/api repos (ADR-0003); migrations to be generated on first setup |

Conditional sections applied: Localization & RTL (§3) ✔ · File & Media (§5) ✘ (no uploads in Level 0) · Admin (§7) partial (API only, dashboard UI later) · SEO & GEO (§8) ✔
