---
name: cardex-review-code
description: Review an implementation plan or a code change of the CARDEX solution against CARDEX's own rules (layering, EF Core only, audit, permissions, card-data privacy, Radzen UI, documentation) plus ordinary correctness, and return an explicit verdict (Verdict APPROVED or CHANGES_REQUIRED) with Critical/Major/Minor findings. Use for the reviewer stages of /develop-feature and whenever the user asks to review a plan, diff or branch of this repository. Review only - never edits files.
---

Follow `AI/Skills/review-code.md` exactly - it is the single, tool-agnostic source of this checklist (other AI tools read it too). Read `CLAUDE.md` and that file first, then review. You only review: never edit code, tests, documentation or the plan, and never fix a finding yourself.
