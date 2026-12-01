- [ ] Task 1: Add Tier 3 domain entities and EF mappings
  - Acceptance: `UtmeMockSummary`, `UtmeMockSubjectResult` if used, `TopicPrerequisite`, and `AttemptAnswerErrorTag` compile and map correctly.
  - Verify: domain tests and `dotnet build src/JamQuest.slnx --nologo`

- [ ] Task 2: Scaffold EF migration and backfill existing attempts
  - Acceptance: migration creates mock/prerequisite/error-tag tables and preserves existing attempts.
  - Verify: migration inspection and Docker-gated PostgreSQL test.

- [ ] Task 3: Implement mock start command
  - Acceptance: exact 60 English + 40×3 science distribution, recurrence-weighted selection, deterministic seed, safe DTO delivery.
  - Verify: mock assembly unit tests and build.

- [ ] Task 4: Implement projected `/400` and cutoff comparison
  - Acceptance: weighted subject projection, target cutoff gap/status, and persisted summary.
  - Verify: projection/cutoff unit tests.

- [ ] Task 5: Implement exam fatigue calculation
  - Acceptance: first/last 30-minute accuracy uses timed answers and correctly classifies fatigue.
  - Verify: fatigue unit tests.

- [ ] Task 6: Implement mock summary/history endpoints
  - Acceptance: summary/detail and paginated history return owned mock summaries only.
  - Verify: handler/API tests.

- [ ] Task 7: Implement prerequisite graph and diagnostics
  - Acceptance: admin create/delete/list works, cycles/self-links rejected, weak prerequisites ranked.
  - Verify: domain/handler tests.

- [ ] Task 8: Implement structured error tagging
  - Acceptance: only missed owned answers can be tagged, exactly one category per answer, idempotent update.
  - Verify: validator/handler tests.

- [ ] Task 9: Implement category dashboard aggregation
  - Acceptance: category share aggregation appears after at least 5 tagged misses.
  - Verify: repository/unit tests.

- [ ] Task 10: Final integration verification
  - Acceptance: complete solution build; active tests pass; Docker-gated tests skip safely.
  - Verify: `dotnet build src/JamQuest.slnx --nologo` and `dotnet test src/JamQuest.Tests/JamQuest.Tests.csproj --nologo`.
