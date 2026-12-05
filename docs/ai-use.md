
# AI-Assisted Software Engineering

## Purpose and scope

The team used AI assistance during development and project preparation to support understanding, implementation, debugging, documentation, and review. AI was used as a development aid; the team remained responsible for engineering decisions, code changes, testing, and verification.

## Areas where AI assistance was used

- **Requirements and planning:** Helped interpret project requirements, organize implementation tasks, and connect acceptance criteria with code and verification evidence.
- **Architecture and code understanding:** Helped explain the responsibilities of API endpoints, data-access classes, middleware, authentication, CSRF protection, and reservation lifecycle operations.
- **Implementation support:** Assisted with reasoning about code organization, application behavior, and maintainability improvements.
- **Debugging and CI:** Helped investigate GitHub Actions failures in the PowerShell API acceptance script, identify incomplete or malformed edits, and guide corrections.
- **Documentation:** Assisted in preparing and reviewing the requirements traceability matrix, quality report, architecture decision records, operations notes, and review findings.
- **Deployment troubleshooting:** Helped interpret Render configuration and troubleshoot forwarded HTTPS handling, authentication cookies, and deployment limitations.

## Human review and verification

AI-generated suggestions were not treated as proof that a feature worked. Team members reviewed and applied changes, committed them to GitHub, and used automated and manual checks to evaluate the results.

Verification evidence includes:

- GitHub Actions workflow checks.
- Automated server tests and API acceptance checks.
- Manual Student and Staff sign-in and reservation lifecycle checks.
- Deployment inspection and comparison of the deployed revision with the repository revision.

## Limitations and accountability

AI assistance can produce incomplete, incorrect, or outdated suggestions. The team is responsible for validating all submitted code and documentation.

Known limitations, including the lack of persistent storage on the current Render Free deployment and remaining manual verification work, are documented separately. AI assistance does not replace instructor approval, acceptance testing, or engineering judgment.
