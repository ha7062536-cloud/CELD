# ADR-001: SQLite and persistent deployment storage

- **Status:** Proposed; instructor approval and deployment verification pending
- **Date:** 2026-12-04

## Context

CELD stores equipment, accounts, reservations, and lifecycle history in SQLite. The application requires reservation and history records to remain available after service restarts. An ephemeral application filesystem does not satisfy this requirement.

The current Render service runs on the Free plan without a persistent disk. During manual verification, reservation records were lost after restarting the service.

## Decision

Keep SQLite and EF Core as the application's relational data provider. The proposed production deployment configuration is a 1 GB persistent Render disk mounted at `/var/data`, with the database stored at `/var/data/celd.db`.

This deployment configuration requires a Render service plan that supports persistent disks and instructor approval before implementation. First-run account passwords must remain secret environment variables and must never be committed to source control.

## Consequences

- SQLite schema and filtered-index semantics remain consistent with local integration checks.
- Local file-backed database restart persistence has passed the automated acceptance check.
- The current Render Free deployment does not provide durable reservation storage across service restarts.
- A persistent disk introduces hosting cost and requires instructor approval.
- Backups and recovery remain operational responsibilities.
- The application currently uses `EnsureCreated`; schema evolution and recovery from incompatible changes are not automated.
- Acceptance remains open until the deployment target is approved, persistent storage is configured, and records are verified after an actual service restart.
