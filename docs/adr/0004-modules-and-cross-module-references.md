# ADR-0004: Modules for Level 0 and how they reference each other

- **Status:** Accepted — 2026-11-30
- **Decision:** Two modules in Level 0:
  - **Directory** — `Person` (the same human across every future level). Public contract: `IPeopleDirectory`.
  - **Engagement** — `WaitlistEntry`, `ConsentRecord`, `OutboxMessage`.
  Engagement stores `PersonId` (no navigation, no cross-schema FK) and talks to Directory only through its contract. Enforced by `Segma.ArchitectureTests`.
- **Why Person is separate from the waitlist:** in Level 1 the same Person gets Memberships (student at a faculty, expert at a company), profiles and verifications. Waitlist sign-ups become real accounts with no data migration.
- **Trade-off:** a sign-up writes Person then the entry in two transactions. A failure between them leaves a Lead without an entry — harmless and retried on the next submit.
- **Level 1 (additive):** `directory.organizations`, `directory.memberships`, nullable `organization_id` on waitlist entries, verification records.
