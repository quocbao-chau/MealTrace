# Acceptance handoff — 2026-12-05 (UTC+7)

## Verified local scope

Source baseline `a8f4520dda2c35a5eeba0ee5d46e43563617af25`; 30 migrations applied in a newly initialized PostgreSQL 18 cluster at 127.0.0.1:55493 under the evidence directory. Deterministic fixture SHA-256 `27AAE5B4F0CDC617230065AF3A4AC66E9F3EE363A16D1C249027D0583A507005`. Custom-format backup SHA-256 `B28897DE8A093E40B48E347C2709B7E2A00D6911BEC25DE51FE5BA7E8BC542CC`. One fresh `mealtrace_demo_laptop_1` restore and SQL smoke passed. Three targeted migrated PostgreSQL report tests passed on that restore, covering reject/revise, approval/freeze, recomputation, exports and Inspector scope. Wrong-name, existing-target and wrong-port actions were rejected; the port guard was corrected after the negative check exposed a bug. This is local BE3 evidence, not a staging/CI release pass.

## Open work by owner

| Owner | Open evidence or decision |
| --- | --- |
| Bảo / BE3 | Reconcile signed BM04 §6 versus §8 case counts with reviewers. Complete unique 30-case mapping and 24 same-SHA CI case results; the current matrix has 16 unique candidate identities, 14 unmapped and no full case verdict. P2-B03 audit adapters for acknowledgement, ingredient and recipe are present in `DependencyInjection.cs`; source/serving/photo/report event coverage and redaction still need review. P3-B03 staging BE3 demo, private restore on remaining four laptops, 3-year report timing, Fix-04 closure and reviewer defect disposition remain. |
| Hùng / BE1 | WF-02 menu/source/estimate CI case and staged demo evidence; school-approved age reference/basis; Fix-01 and nutrition BM02 High closure. |
| Nam / BE2 | WF-03/04 cutoff, worker restart, amendment race and ack PG/staging evidence; Fix-03 and state/flow BM02 High closure. |
| Đạt / FE | WF-01 responsive Vietnamese UAT, FE CI mapping and staging evidence; Fix-02/overview, SRS and FE acceptance mapping closure. |
| Cường / Flutter | WF-05 device airplane/kill/relaunch/sync, retry and private photo access evidence; SR-07 offline E2E and device CI mapping. |
| All owners / reviewers | Six main plus six exception owner-presented staging demos; 13 BM02 High findings need individual evidence or reviewer disposition. No observed CI, stage, device or 3-year performance result is inferred from source or local unit tests. |

## Minimum next actions for GO/NO-GO

1. Reviewer resolves BM04 §6/§8 count discrepancy, Inspector/source-gap policy, age reference and outstanding BM02 High disposition; owners confirm the W-ID ledger.
2. Owners supply unique tests and actual release-SHA CI provenance for at least 24 designated cases, then run the evidence validator; record all 30 case outcomes, 100% mandatory paths and ≥95% overall pass.
3. Rehearse the hashed backup on four remaining independent private laptop clusters; owners present 6/6 main and 6/6 exception staging demos, with FE/Flutter device, security and restore artifacts.
4. Measure register ≤5 s and monthly report ≤10 s on a documented 3-year dataset; record zero open Critical/High runtime defects and BM02 closure/reviewer disposition. Until these are supplied: NO-GO for BM04 acceptance.
