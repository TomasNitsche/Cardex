---
name: cardex-write-test
description: Write or update the xUnit tests that cover a change in the CARDEX solution and run them with exact evidence - picks the right project (Application, Infrastructure, Api, Web tests), follows the existing test style (no mocking framework, in-memory fakes), checks every acceptance criterion and reports PASS/FAIL/BLOCKED. Use for the tester stage of /develop-feature and whenever the user says "cover this with tests" or "write tests" in CARDEX.
---

Follow `AI/Skills/write-test.md` exactly - it is the single, tool-agnostic source of this procedure (other AI tools read it too). Read it first, then apply it. In the develop-feature workflow you write files under `tests/` only and never change production code: a production bug is a FAIL for the developer.
