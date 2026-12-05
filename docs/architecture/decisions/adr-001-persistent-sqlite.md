# ADR-001: SQLite on a persistent Render disk

- **Status:** Proposed; instructor approval and deployment verification pending
- **Date:** 2026-12-04

## Context

CELD stores equipment, accounts, reservations, and lifecycle history in SQLite. An ephemeral application filesystem cannot satisfy the SRS restart-retention requirement. The deployment target must provide durable storage without changing the existing EF Core relational provider.

## Decision

Configure the Render service to mount a 1 GB persistent disk at `/var/data` and use `/var/data/celd.db` as the SQLite database. The selected Render service plan must support persistent disks. The deployment configuration exposes first-run passwords only as secret environment variables; the application source has no default account passwords.

## Consequences

- SQLite schema and filtered-index semantics remain consistent with local integration checks.
- The disk survives application restarts and redeployments, but this configuration has a service cost and is not yet demonstrated on a live deployment.
- The instructor must approve the deployment target and plan. Backups and recovery remain operational responsibilities.
- The app currently uses `EnsureCreated`; schema evolution and recovery from incompatible changes are not automated.
- Acceptance remains open until retained records are verified across an actual service restart and the release SHA is recorded.
