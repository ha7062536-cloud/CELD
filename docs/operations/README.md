# Operations

## Database locations

- Local development: `src/server/celd.db` (ignored by Git).
- Render: `/var/data/celd.db`, on the service's mounted persistent disk. The Render blueprint requires a paid plan that supports persistent disks.

Render's `ConnectionStrings__CeldDatabase` setting selects the mounted database. Configure `CELD_SEED_STUDENT_PASSWORD`, `CELD_SEED_STUDENT2_PASSWORD`, and `CELD_SEED_STAFF_PASSWORD` as secret environment variables before initializing an empty database. The application does not contain default passwords.

Back up the persistent disk before deployment or recovery work. The current schema is initialized with `EnsureCreated`; schema evolution and recovery from incompatible schema changes require a planned migration procedure and are not automated yet.

## Verification limitations

The repository's local acceptance script covers sign-in, CSRF rejection, role enforcement, reservation transitions, duplicate and concurrent reservation attempts, and retained history. A successful local run does not establish that the deployed service uses the expected release SHA or retains data after a Render restart. Record those observations in the requirements traceability matrix after deployment.