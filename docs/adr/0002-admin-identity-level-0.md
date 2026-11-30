# ADR-0002: ASP.NET Core Identity for internal admins only (Level 0)

- **Status:** Accepted — 2026-11-30
- **Context:** Level 0 has no public user accounts — only the SEGMA team needs to log in to read the waitlist. Level 1 brings students, professors, companies and faculty account managers, with organization-scoped permissions and possibly SSO with universities.
- **Decision:** Level 0 uses ASP.NET Core Identity (`MapIdentityApi`, bearer tokens) for team accounts, with 2FA required by policy (`amr=mfa`) outside Development. Self-registration is disabled; the first SuperAdmin is seeded from secrets.
- **Alternatives:** Keycloak/OpenIddict now (more moving parts before there is a single external user).
- **Consequences:** Before Level 1 a new ADR decides the external identity provider. Admin accounts can be migrated or kept separate.
