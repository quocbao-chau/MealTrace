# P3-B03 acceptance kit (PR #19 base a8f4520)

This local branch is `acceptance/p3-b03`. It contains only synthetic BE3 demo support. Source: signed BM04 `docs/review-2/SEP490_FA26SE270_BM04_Review2_Commitment_1.docx` §§3–9, and the provisional W-ID ledger in `docs/backend-task-assignment-phase3-v1.4.md` §7. BM04 §6 per-workflow counts disagree with §8 (for example WF-03/04 are 5/5 in §6 but 4/4 in §8); reviewer reconciliation is pending. The CSV preserves §8's 30/24 target and does not turn proposed tests into passes.

## Files and prerequisites

- `BM04-matrix.csv`: one row per case, requirement, expected result, unique primary test if found, status, owner and evidence. `UNMAPPED` and `NOT_RUN` are deliberate.
- `golden.sql`: fixed IDs and dates; no real children, contacts, credentials or photos. Two classes, one lunch, two settlement versions, two serving versions, two suppliers/receipts with an append-only physical source correction, a 400 g gap on V1 and 600+400 g complete allocation on V2. Nutrient pins are 100 and 110 kcal/100 g; V2 pins the first version. The nutrient source reference is separate from physical receipts.
- `demo-db.ps1`: PostgreSQL 18 on Windows, .NET 8 and `dotnet ef` required. Run from this worktree. Supply a strong password via `MEALTRACE_DEMO_PASSWORD` in the current process; it is never placed in scripts or the repo. Keep the private root outside all repositories. Use a fresh high port and a different private root on each laptop.
- `smoke.sql`: asserts 30 migrations, two serving versions, source balance, gap and nutrient versions. It deliberately expects zero reports before the API lifecycle run.

```powershell
$env:MEALTRACE_DEMO_PASSWORD = Read-Host 'New private demo DB password' -AsSecureString | ForEach-Object { [Net.NetworkCredential]::new('', $_).Password }
$kit = 'D:\Capstone\MealTrace-p3-acceptance\acceptance-kit\demo-db.ps1'
$root = 'D:\Capstone\MealTrace-evidence\P3-B03-Acceptance\my-private-cluster'
& $kit Init -PrivateRoot $root -Port 55492
& $kit Migrate -PrivateRoot $root
& $kit Seed -PrivateRoot $root
& $kit Smoke -PrivateRoot $root
& $kit Backup -PrivateRoot $root -BackupFile 'D:\Capstone\MealTrace-evidence\P3-B03-Acceptance\my-golden.dump'
& $kit Restore -PrivateRoot $root -Database mealtrace_demo_laptop_1 -BackupFile 'D:\Capstone\MealTrace-evidence\P3-B03-Acceptance\my-golden.dump'
& $kit Smoke -PrivateRoot $root -Database mealtrace_demo_laptop_1
& $kit Stop -PrivateRoot $root
Remove-Item Env:MEALTRACE_DEMO_PASSWORD
```

On each of five laptops, create a *new* private root/port, apply `Init`, and restore the same hashed backup to its corresponding `mealtrace_demo_laptop_1` through `_5` database. `Init` makes an unused golden DB in each new cluster; `Restore` refuses existing target DBs. The script validates loopback host, nondefault port, private data directory, PostgreSQL user, target database and a cluster token before every existing-cluster action. Never point it at a shared or personal PostgreSQL cluster. No reset/drop command exists.

## Demo and users

The SQL fixture contains no login accounts. Provision disposable Admin, Kitchen, Teacher, Parent and Inspector accounts through the app's normal Identity flow with passwords provided outside the repo. Do not use a real phone/provider or real child/photo. `ReportDraftMigratedPostgresTests` creates temporary synthetic roles/users in a private test DB and exercises HTTP states; its credentials are generated in memory.

- WF-01 Đạt: parent registration/link and wrong OTP or rejected link; FE staging and roster scope still need evidence.
- WF-02 Hùng: menu publish/nutrition/source estimate and missing density/reject; school-approved age references still need evidence.
- WF-03 Nam: cutoff/worker and late/cancelled exception; staging clock and restart still need evidence.
- WF-04 Nam: amendment/ack and stale/concurrent exception; latest-only count and PG race still need evidence.
- WF-05 Cường: actual split serving/offline photo and retry/guardian denial; Android restart and private object evidence still need evidence.
- WF-06 Bảo: Admin Draft→Reject→Revise→Approval→frozen AS_APPROVED, source trace, RECOMPUTED comparison, CSV/PDF, Inspector scope grant→revoke/expiry. The three targeted PostgreSQL tests cover these API behaviors locally, while an owner-presented staging demo remains pending. The SQL seed alone is not a ready-made approved report.

Expected SQL results: V1 source gap 400 g, V2 1000 g = 600+400, nutrient V1 1000 kcal for 1000 g and V2 1100 kcal if a correction is applied with the proper valid/known time. An approved report's payload and hash must stay unchanged; a supplier-only correction yields numeric delta 0 with a source difference. CSV is UTF-8 with formula escaping and PDF starts `%PDF-`. Inspector access requires both a live grant and report/class scope; after revocation it is 403 and after expiry it is 401. These HTTP outcomes were exercised by the targeted test, not by `smoke.sql`.

## Evidence and release gate

Local evidence: `D:\Capstone\MealTrace-evidence\P3-B03-Acceptance\` (migration, seed, backup, restore, smoke, refusal logs and `targeted-postgres.trx`). The backup SHA-256 and fixture SHA-256 are in `final-backup.log` and `final-seed.log`. `final-targeted-postgres.log` shows 3 passed, 0 failed, 0 skipped. The initial `--no-restore` attempt failed only because this new worktree lacked NuGet assets; the subsequent targeted run restored and passed. No full 477-test rerun occurred.

`BM04-matrix.csv` remains NOT_RUN at full case level: 16 unique primary test identities found, 14 unmapped, and no verified PR #19 CI provenance or 12 staging demo artifacts. The existing `be/scripts/bm04-evidence/validate.mjs` requires a same-SHA manifest, exact test results and provenance, reviewer observations and defect disposition. See `HANDOFF.md` for minimum GO/NO-GO actions.
