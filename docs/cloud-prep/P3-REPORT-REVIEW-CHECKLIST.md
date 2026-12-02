# P3-B01/B02 report review checklist

**Review basis:** `main@e1a01e614ffec5ab8a5ab433b4f327918b90fbc6`, P2/P3 assignments v1.4 and lead decisions v1.4, plus the newer leader policy in this task. Use [the acceptance matrix](P3-B01-B02-TEST-MATRIX.md) as the scenario index. This checklist records review gates, not executed results. Local BE3 `ec168e5` and B1 `64c790b9` were unavailable for direct inspection: PostgreSQL Preview and the unrounded calculator are **UNVERIFIED** descriptions; persisted monthly reports remain **PLANNED**. Base legacy per-meal lineage/`ReportSnapshot` and Admin-only report role are **IMPLEMENTED** capabilities, not proof of these gates.

## Review record

| Field | Reviewer entry |
| --- | --- |
| Implementation/release SHA, OpenAPI SHA, migration IDs and PostgreSQL version | Pending |
| Approval policy record and Anti reviewer/date | Pending; current leader policy blocks required-source and mandatory-nutrition gaps |
| 36 scenario results with test name, pass/fail/skip, fixture and artifact links | Pending |
| WF-06 ledger W06-01…06 evidence (five CI, one non-CI), no duplicate count | Pending |
| Decision and unresolved Critical/High defects | Pending |

## Contract and behavior gates

- [ ] **Monthly draft/revision:** generated from persisted actual serving/use and latest settlement per class; settled, served and nutrition metrics remain distinct. Draft exposes required-source and nutrition gaps, selected version IDs, completeness, input hash and historical revisions. R01–R09.
- [ ] **Approval:** Admin only; expected version/hash rechecked atomically. Missing required physical source returns `422 REPORT_SOURCE_INCOMPLETE`; mandatory nutrition gap returns agreed stable 422 code. Stale input/state returns 409. No partial approval or audit rows. R10–R15, R29.
- [ ] **Frozen As-Approved:** pin input quantities, recipe/nutrient/reference/source/supplier revisions, labels, rule/rounding version, totals, actor/time and hash. Reads/exports never recalculate from current master. Approved row and children resist ORM/SQL update/delete and FK cascade. R16–R18, R25.
- [ ] **Recomputed comparison:** separate immutable artifact using explicit temporal selection/reason; nutrient 100→110 on 1000g gives +100kcal under the signed fixture rule. Supplier-only correction yields numeric delta zero and source diff; serving correction identifies old/new use and allocations. R19–R22.
- [ ] **Physical provenance:** actual dish→ingredient use→600g/400g dated source-entry versions→supplier revisions, with responsible actor/class/session. Missing/legacy lineage stays visibly incomplete; nutrient `SourceRef` is never treated as delivery evidence. R23–R24.
- [ ] **Exports:** both CSV and PDF from approved version; stable identifiers/hash/units/labels and private/no-store delivery. CSV roundtrips Unicode, delimiter/quote/newline and inert formulas; PDF renders Vietnamese and complete pages. No contact, credentials, raw child data, fee/cost module or source URL fetch. R25–R28.
- [ ] **Authorization:** Admin workflow; Inspector granted report reads only within resource/class/date and expiry, revocation effective at read/export/trace; Kitchen/Teacher/Parent denied raw reports, anonymous denied. Inspector gets no Admin write, audit or photo permission. R29–R31.

## Database, restore and evidence gates

- [ ] BE3 owns the single next additive migration after **25** and EF model snapshot. Review generated SQL, restrictive historical FKs, unique version/approval keys, legacy `ReportSnapshot` adapter/flag and immutable-row guard. Do not edit migration 25. R16, R32–R33.
- [ ] Rehearse fresh install and v25→next upgrade on isolated PostgreSQL; capture before/after counts, constraints, migration log and unchanged legacy hashes. R32–R33.
- [ ] Back up v25 before upgrade; restore into a **separate** isolated DB, compare counts/checksums, and record rollback-app/forward-fix sequence. Do not use destructive Down on approved records. R34.
- [ ] Race two approvers and a source correction against approval; require one winner or a consistent selected input set, loser 409 and no partial children. Force transaction failure and inspect orphan count. R14–R15, R35.
- [ ] Save request/response/problem-code captures, PG SQL evidence, CSV/PDF files, reviewer visual result, test command/SHA and pass/fail/skip. Run the three-year dataset with a published manifest and actual timing; no baseline skip counts as passed. R36.

## Questions for Anti review

1. Define **required physical source** precisely: which missing quantity, invalid dated entry, absent supplier revision or legacy evidence blocks approval? Confirm `REPORT_SOURCE_INCOMPLETE` response detail without exposing contacts.
2. Freeze mandatory nutrition fields, unit/basis, precision, rounding stage/mode and hash canonicalization. B1 `64c790b9` is described only as an *unrounded* calculator; exact approved totals need a signed rule.
3. Freeze source-correction and bitemporal selection contracts: `validAt`/`knownAt`, supplier-name-only versus allocation correction, changed-input/source-diff shape, and stale correction conflict code.
4. Confirm Inspector grant resource/class/date/expiry checks and the 401 versus 403 policy after expiry; confirm whether reads of drafts, recomputations and source trace are allowed within a grant.
5. Confirm the next migration ID after 25, immutability enforcement depth (application plus DB), legacy classification and backup/restore evidence expected for sign-off.
6. Reconcile the signed BM04 §6/§7/§8 discrepancy while retaining the provisional **30 unique / 24 CI** ledger and WF-06 **6 / 5** allocation. Map execution evidence to W06-01…06 once each; these 36 engineering scenarios are not 36 BM04 credits.

**Review outcome:** `PLANNED / UNVERIFIED` until implementation SHA, migrated PostgreSQL results, exported artifacts and Anti's contract decisions are attached. Any failed required gate or open Critical/High defect remains a no-go for this scope.
