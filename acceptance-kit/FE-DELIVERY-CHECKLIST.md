# Checklist Bàn giao Dữ liệu Kiểm thử FE — BE3 / WF-06

## 1. Bộ tài liệu bàn giao
- [x] Contract API & DTO WF-06 (PR #23 `3ab8b66`): `docs/be3/FE-INTEGRATION-HANDOFF.md` (worktree `D:\Capstone\MealTrace-be3-fe-handoff`).
- [x] Hướng dẫn dữ liệu kiểm thử & bước gọi WF-06: `acceptance-kit/FE-TEST-DATA-HANDOFF.md` (nhánh `acceptance/p3-b03`).
- [x] Script DB cô lập & kiểm tra nhanh: `acceptance-kit/demo-db.ps1`, `acceptance-kit/smoke.sql`, `acceptance-kit/golden.sql`.
- [x] `acceptance-kit/BM04-matrix.csv`: giữ nguyên toàn bộ 30 ca ở trạng thái `NOT_RUN`.

## 2. Chuyển giao Golden DB Backup an toàn (ngoài Git)
- [ ] Gửi file `golden-final.dump` (từ `D:\Capstone\MealTrace-evidence\P3-B03-Acceptance\golden-final.dump`) qua kênh nội bộ riêng (Drive/USB/nội bộ nhóm) — **TUYỆT ĐỐI KHÔNG** commit file `.dump` vào Git.
- [ ] FE đối chiếu SHA-256 trước khi restore:
  `B28897DE8A093E40B48E347C2709B7E2A00D6911BEC25DE51FE5BA7E8BC542CC` (`Get-FileHash golden-final.dump -Algorithm SHA256`).
- [ ] Không chia sẻ hay lưu mật khẩu DB, JWT key, hoặc connection string vào repo/chat công khai.

## 3. Thiết lập môi trường cục bộ cho FE
- [ ] Máy FE có Windows + PostgreSQL 18 (`C:\Program Files\PostgreSQL\18\bin`) + .NET 8 SDK.
- [ ] Chạy `demo-db.ps1 Init` → `Restore` (`mealtrace_demo_laptop_1..5`) → `Smoke` với `PrivateRoot` ngoài mọi repo và port cao `!= 5432` (kỳ vọng `SMOKE PASS ... migrations=30`).
- [ ] Chạy `be/scripts/setup-dev-secrets.ps1` trên worktree PR #23 (`3ab8b66`) để tạo `.NET User Secrets` cục bộ.
- [ ] Chạy API từ PR #23 (`3ab8b66`) ở chế độ `Development` với `ConnectionStrings__MealTrace` trỏ đúng DB private (mặc định lắng nghe `http://localhost:5184`, hoặc thêm `--no-launch-profile` + `ASPNETCORE_URLS`).

## 4. Tài khoản kiểm thử (không ghi mật khẩu)
- [x] `ADMIN` (`admin@demo.mealtrace.local`) — **VERIFIED** (tự tạo bởi `DevelopmentSeeder` khi DB mới restore có `AspNetUsers = 0`).
- [x] `KITCHEN_STAFF` (`kitchen@demo.mealtrace.local`) — **VERIFIED**.
- [x] `TEACHER` (`teacher@demo.mealtrace.local`) — **VERIFIED** (bị `403` trên `/api/admin/reports`).
- [x] `PARENT` (`parent@demo.mealtrace.local`) — **VERIFIED**.
- [ ] `Inspector` — **CHƯA CÓ TRONG SEED**; chỉ tạo qua `POST /api/admin/users` + `POST /api/admin/reports/{id}/inspector-scopes` khi FE cần test màn hình Inspector.
- [ ] Mật khẩu dev dùng chung được chủ dự án cấp riêng ngoài repo / lưu trong `.NET User Secrets` máy cục bộ; nếu tài khoản đã đăng nhập được thì không chạy lại seed hay reset mật khẩu.

## 5. Trạng thái luồng WF-06 trên PR #23 (`be3/fe-integration-readiness`, sau bản vá `42P18`) + Golden DB
- **VERIFIED (PASS):** Đăng nhập 4 role; RBAC `401`/`403`; Preview (`Demo A`); Create Draft `COMPLETE` (`Demo A`) & `INCOMPLETE` (`Demo B`); Reject (`200`), Approve sau Reject (`409 DRAFT_REJECTED`), Revise chưa đổi nguồn (`409 UNCHANGED_INPUTS`); Discovery `GET /api/admin/reports` (**không filter, bỏ từng filter, đủ filter, kết quả rỗng, phân trang** — `200`) & Reopen (`200`); Approve (`200`); As-Approved (`200`); Trace (`200`); Recompute (`201`) + theo header `Location` (`200`, `+100 kcal` khi `validAt/knownAt = 2026-11-20T09:00:00Z`); Export CSV & PDF (As-Approved & Recomputed, `200`).
- **LỊCH SỬ ĐÃ KHẮC PHỤC:** Ở commit `3ab8b66` trước bản vá, `GET /api/admin/reports` thiếu filter trả HTTP 500 (`42P18`) trên PostgreSQL — đã vá bằng ép kiểu tường minh `CAST(... AS text)` và xác minh bằng 10/10 test (`MonthlyReportDiscoveryTests` + `ApiContractTests`) và HTTP smoke.
- **UNVERIFIED:** Luồng `Revise` tạo v2 sau khi cập nhật dữ liệu upstream; luồng `Inspector` scoped access trên PR #23; ca xUnit `MonthlySlice3_RecomputeFrozenExportsAndInspectorScope` chưa chạy lại ở HEAD mới; 30 ca BM04 (`NOT_RUN`).
