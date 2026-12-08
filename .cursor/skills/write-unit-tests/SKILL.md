---
name: write-unit-tests
description: Analyse the `Krakenar.Core` layer and generate xUnit unit tests for success, error, and boundary cases. Use this when the user asks to add unit test coverage for the Core layer and when the agent should reuse existing test conventions (Moq, Bogus, Builders) while only modifying `backend/tests/`.
disable-model-invocation: true
---

# Write Unit Tests (Core Layer)

## Goal
Create strong unit tests for the existing `Krakenar.Core` implementation (success paths, failure paths, and boundary/limit cases). The tests should codify the intended behaviour inferred from the code contracts and domain invariants. If the production code is wrong or incomplete, the resulting test suite is allowed to show failures (not “ALL GREEN”).

## Hard Rules
- Never modify production code under `backend/src/`.
- Only add/update files under `backend/tests/`.
- Reuse the repo’s existing unit-test style: `xUnit`, `Moq`, `Bogus`, and the existing Builders/utilities already present in `backend/tests/`.
- Prefer small, focused tests over mega-tests.
- Prefer deterministic assertions (avoid time-local assumptions unless the code explicitly uses local time).
- When a dependency must be mocked, use `Moq`.

## What to Analyse (Core)
When invoked, the agent should:
1. Enumerate the public surface area in `backend/src/Krakenar.Core/` that has observable behaviour:
   - Domain entities / aggregates (methods that change state or record events)
   - Value objects and their validators
   - Service-layer classes (classes that implement Core contracts, not Web/API)
   - Command/query handlers (observable outputs, thrown exceptions, and state transitions)
2. For each relevant method/behaviour, determine:
   - Success cases (what must happen)
   - Error cases (exceptions thrown, guards, validation failures, null/empty handling)
   - Boundary/limit cases (length boundaries, empty vs null, kind/format boundaries, off-by-one behaviours, optional-present vs optional-absent)
3. Cross-check against existing unit tests to reuse naming conventions and data builders.

## Test Design Heuristics
- Keep each test’s intent in the `DisplayName`.
- Use the existing Builders pattern found in `backend/tests/` (or `Krakenar.Builders` referenced by tests).
- Use Bogus to generate realistic but valid input data; for boundary tests, use explicit literal values.
- Assert both:
  - Output value/state (DTO fields, entity properties, flags)
  - Side effects (recorded changes/events, updated audit fields, correct version increments)
- For exception tests:
  - Assert the exception type
  - Assert key message parts only if they are stable, otherwise assert key fields on the exception object (if available)

## Implementation Steps (in-order)
1. Inspect existing test projects under `backend/tests/` to learn:
   - test folder structure
   - the Builders and helpers used
   - common Moq setup patterns
2. Select one Core area to cover comprehensively (start with the most central ones if the request is broad).
3. Create a minimal set of new tests that covers:
   - at least one success case
   - at least two distinct error cases
   - at least two boundary cases
4. Run the unit tests mentally first (by reading existing patterns) and then ensure the code compiles:
   - Use the same namespaces referenced by existing unit tests
   - Add any missing `using` statements
5. If test compilation fails, fix only `backend/tests/` until tests build.

## Examples
### Example: AggregateRoot audit fields
- Success: calling `Record`/`Raise` with a provided occurrence time should set UTC audit fields.
- Error: calling with invalid/unsupported input should throw or fail validation.
- Boundary: use `DateTimeKind.Unspecified` and `DateTimeKind.Local` inputs to validate conversion behaviour.

### Example: Validators
- Success: valid input passes validation and returns expected value objects/DTOs.
- Error: invalid input throws `FluentValidation.ValidationException` (or returns error codes), and error codes match expected validator names.
- Boundary: validate exact maximum length and just-over-maximum length.

## Notes for the Agent
When you are unsure what the “correct” behaviour should be, infer it from:
- guard clauses and validations in the Core code
- domain-specific invariants (e.g., unique name constraints, realm mismatch rules)
- how the DTOs/entities are shaped in tests elsewhere in the repository

