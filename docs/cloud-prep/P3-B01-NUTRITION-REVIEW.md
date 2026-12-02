# P3-B01 actual-use nutrition: anti review checklist

Scope: review the 25 hand-calculated vectors in [P3-B01-NUTRITION-FIXTURES.md](P3-B01-NUTRITION-FIXTURES.md) against the frozen actual-use and report contracts. This fork is at `e1a01e614ffec5ab8a5ab433b4f327918b90fbc6`; local B1 code was not inspected, and monthly report totals are not implemented here.

## Numerical checks

- [ ] Normalize an actual use's **whole dish quantity** once (`kg→g`, `l→ml`, then explicit `gramsPerMl`). Pin the density version; never assume `1 ml = 1 g`. Define whether actual-use `kg/l` are accepted before asserting their API results (F03–04, F06–07, F09, F11, F24–25).
- [ ] Apply edible fraction once to **gross** only. Nutrient values are per 100 g edible. Check edible inputs with a non-100% version do not lose weight again (F05–07, F10–11).
- [ ] Count each IngredientUse once. Source allocations and gap amounts reconcile/prove provenance; they do not add calories. A 1000 g use split 600/400 stays 1000 g. A 600/400 allocation/gap still describes a 1000 g food use, with incomplete source evidence (F17–18).
- [ ] Select the actual serving version, actual recipe version, and pinned nutrient version by ID. Keep supplier/source-entry revision distinct from nutrient `SourceRef`. Verify a correction leaves As-Approved IDs, values and hash untouched and gives a separate recomputation/delta (F16–18).
- [ ] Resolve multi-dish denominators explicitly: two dishes with 20 portions each are one session of 20 served portions, not 40 children. Select latest settlement **per class and meal**; never sum settlement history or infer actual use from planned recipe amounts (F15; P2-B02/P3-B01).
- [ ] Keep decimal contributions unrounded until the agreed aggregation boundary. Compare F12's precise `19.99998` protein and `5.333328` fat before any display rounding; assert report precision, midpoint mode, order of rounding and delta method only after BE1/B01 records them. Current recipe rounding is a recipe contract, not a monthly report rule.
- [ ] Preserve unknown fat/carb as `null`, even when other contributing uses have known values. Decide whether the report retains partial known sums, marks the whole total unknown, or blocks creation; never coerce missing macro to zero (F19–21).
- [ ] Missing effective nutrient version, missing density, invalid unit or legacy conversion metadata must not silently produce numeric zeros or assume conversion. Distinguish recipe's current 400/422 behavior from the future actual-use/report policy (F22–25).
- [ ] Freeze source gaps and numerical completeness separately. P3-B01 approval with a source gap is still pending reviewer choice: reject 422 or approve only with explicit disclosure/reason/incomplete flag. Neither path may claim complete evidence (F18).
- [ ] Keep age-group comparison separate: use only an approved group, basis, source and version; no range or `within` result follows from these synthetic food values. P3-H02 calls for a 422 when the appropriate reference is missing.

## Unresolved contracts to record before executable B01 expectations

1. **BE1/actual-use unit grammar:** are `kg` and `l` accepted and normalized at capture, or rejected like current recipe lines? Define density precision, quantity precision, and validation point for legacy `ml` without verified density.
2. **BE1/B01 rounding and aggregation:** exact grouping keys, whether use, dish, session, class and monthly totals carry unrounded values, where and how rounding occurs, and whether a displayed delta is calculated from exact or displayed totals. Do not transplant `NutritionService`'s recipe rule without an explicit decision.
3. **BE1/B01 incomplete nutrients:** behavior for null fat/carb, missing nutrient version, and missing conversion in a draft, approval, and recomputation; required completeness flags and machine-readable errors.
4. **B01 denominator and selection:** which dish portions form per-serving nutrition with multiple dishes; how session served portions and latest per-class settlements are reported; snapshot timing and correction selection for monthly drafts.
5. **B01 source-gap approval:** reviewer policy A (reject) or B (approved with disclosure). Draft and trace must show the gap in either case.

The P2/P3 v1.4 assignments call proposed report and serving routes **“CONFIRM WITH OPENAPI”**. Treat this checklist as review input, not an endpoint acceptance result.
