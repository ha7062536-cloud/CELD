# CELD Review Findings Log

This log records significant findings from code review, instructor feedback, CI verification, and deployment validation.

| ID | Finding | Action taken | Status | Remaining evidence |
|---|---|---|---|---|
| RF-01 | `Program.cs` contains application configuration and request-pipeline composition that could be easier to maintain if responsibilities are further organized. | The application already separates API endpoints, data operations, and infrastructure concerns into dedicated files and classes. | Partially addressed | Review whether additional startup configuration should be extracted into extension methods without changing application behavior. |
| RF-02 | The user interface needed improvements to usability and responsive presentation. | UI and responsive-design improvements were integrated into the main branch. | Partially addressed | Complete manual keyboard, screen-reader, loading, empty-state, and failure-state review. |
| RF-03 | The deployed Free Render service does not retain reservation records after a service restart. | The limitation was reproduced and documented. The proposed persistent-disk configuration remains subject to instructor approval. | Open | Obtain approval, configure persistent storage if authorized, and repeat deployed restart-retention verification. |
| RF-04 | The API acceptance workflow initially failed in GitHub Actions because the PowerShell smoke script did not provide sufficient startup diagnostics and was subsequently affected by an incomplete file update. | The smoke script was corrected and the complete workflow passed in GitHub Actions run #21. | Closed | Retain the successful workflow run and verified commit as evidence. |
| RF-05 | Release documentation did not initially reflect the final CI and deployment evidence. | The requirements traceability matrix, quality report, and architecture documentation were updated with verified release information, CI results, and remaining limitations. | Addressed | Keep the documentation revision and deployed application revision clearly distinguished in the final submission. |

## Review conclusion

The project has improved separation between API, data, and infrastructure responsibilities, integrated UI and responsive-design improvements, automated verification, and a successfully deployed application.

The principal outstanding concerns are deployed database persistence, completion of manual accessibility and UI-state checks, and further maintainability review of application startup composition.

The latest documentation updates are verified by GitHub Actions run #41. The last team-confirmed deployed application revision remains `1e879e4abe1df865b3002c4029c149232dcb7b0f`; subsequent documentation-only commits must not be presented as deployed application revisions.

No open finding is considered resolved without supporting verification evidence.
