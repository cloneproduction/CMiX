---
name: cmix-mockup
description: The rules to draw a design mockup of the CMiX UI in HTML. Read it before the first line of a mockup and before you change one.
---

# A mockup of CMiX

## 1. The parts check
- Read `docs/parts.md` and `.claude/rules/ui.md` first.
- Start with a table in the answer: one row for each visible piece, with the nearest part and one answer: use it, extend it, or new, with the reason.
- A piece with the answer "use it" has the look of the part. A piece with the answer "new" is a question for the owner.

## 2. Draw
- A mockup is HTML, never code of CMiX: one file in `docs/ui-kit/mockups/`. No C#, no AXAML, no sandbox window, no build and no test.
- It links `tokens.css`, `cmix.css`, `cmix.js` and `icons.js` and copies nothing of them.
- Read only the entries that it shows. Show only the new part.
- The main agent writes it, with no subagent. Change it with small edits, not with a rewrite.

## 3. After
- Code in CMiX starts when the owner says go for the mockup.
