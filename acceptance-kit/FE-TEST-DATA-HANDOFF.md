# Bàn giao Dữ liệu Kiểm thử FE — BE3 / WF-06 (Báo cáo Tháng)

> **Phạm vi tài liệu:** Hướng dẫn tái lập dữ liệu kiểm thử cục bộ cho FE tích hợp luồng BE3 / WF-06 (Báo cáo Tháng) bằng tài nguyên hiện có, không thêm tính năng hay migration mới.
>
> **Nguồn đối chiếu:** Registration FA26SE270 v1.4 · PR #19 (`51212c4`) · PR #23 (`3ab8b66`, `docs/be3/FE-INTEGRATION-HANDOFF.md`) · Branch `acceptance/p3-b03` (`bef8a70`, base `a8f4520`) · Chứng cứ cục bộ tại `D:\Capstone\MealTrace-evidence\P3-B03-Acceptance\`.

---

## 1. Tài nguyên dữ liệu hiện có và đường dẫn chính xác

| Tài nguyên | Đường dẫn chính xác | Ghi chú / Bằng chứng |
| --- | --- | --- |
| Fixture SQL tổng hợp (Golden seed) | `D:\Capstone\MealTrace-p3-acceptance\acceptance-kit\golden.sql` | SHA-256: `27AAE5B4F0CDC617230065AF3A4AC66E9F3EE363A16D1C249027D0583A507005` (`final-seed.log`). Dữ liệu tổng hợp xác định, không chứa trẻ thật, thông tin liên hệ, mật khẩu hay ảnh. |
| Golden DB Backup (PostgreSQL custom format) | `D:\Capstone\MealTrace-evidence\P3-B03-Acceptance\golden-final.dump` | SHA-256: `B28897DE8A093E40B48E347C2709B7E2A00D6911BEC25DE51FE5BA7E8BC542CC` (`final-backup.log`). Đã áp đủ 30 migrations + `golden.sql`, đã kiểm chứng restore lên `mealtrace_demo_laptop_1` (`final-restore-smoke.log`). |
| Script quản trị DB private cô lập | `D:\Capstone\MealTrace-p3-acceptance\acceptance-kit\demo-db.ps1` | Hỗ trợ `Init`, `Migrate`, `Seed`, `Backup`, `Restore`, `Smoke`, `Stop`. Chặn sẵn host ngoài `127.0.0.1`, port `5432`, DB ngoài allowlist `mealtrace_demo_(golden|laptop_[1-5])` và thư mục nằm trong repo. |
| SQL kiểm tra nhanh sau restore | `D:\Capstone\MealTrace-p3-acceptance\acceptance-kit\smoke.sql` | Xác nhận đủ 30 migrations, 2 `ServingVersions`, phân bổ nguồn 600+400 g, gap 400 g ở V1, 2 `IngredientVersions`, 2 `IngredientSourceEntryVersions` và `MonthlyReports = 0`. |
| Tài liệu acceptance kit & handoff gốc | `D:\Capstone\MealTrace-p3-acceptance\acceptance-kit\README.md`, `HANDOFF.md`, `BM04-matrix.csv` | Lưu ý: Toàn bộ 30 ca trong `BM04-matrix.csv` giữ nguyên trạng thái `NOT_RUN`. |
| Worktree API đích cho FE (PR #23) | `D:\Capstone\MealTrace-be3-fe-handoff` (nhánh `be3/fe-integration-readiness`, HEAD `3ab8b66`) | Chứa route `GET /api/admin/reports` (phân trang/tìm lại báo cáo) và bản sửa header `Location` cho recomputation (`5d1f237`). |
| Tài liệu contract API cho FE (PR #23) | `D:\Capstone\MealTrace-be3-fe-handoff\docs\be3\FE-INTEGRATION-HANDOFF.md` | Mô tả chi tiết endpoint, DTO, mã lỗi HTTP và thứ tự gọi FE. |
| Script tạo User Secrets (Development) | `D:\Capstone\MealTrace-be3-fe-handoff\be\scripts\setup-dev-secrets.ps1` | Tạo `Jwt:Key` (64 byte ngẫu nhiên Base64) và cấu hình khóa `Seed:Passwords:*` trong `.NET User Secrets` ngoài repo để `DevelopmentSeeder` tạo tài khoản cục bộ. |

---

## 2. Yêu cầu môi trường và hướng dẫn thiết lập an toàn

### 2.1. Yêu cầu môi trường
- **OS & Công cụ:** Windows, PostgreSQL 18 (`C:\Program Files\PostgreSQL\18\bin`), .NET 8 SDK.
- **Worktree chạy API:** Dùng `D:\Capstone\MealTrace-be3-fe-handoff` (`3ab8b66`) để có đủ `GET /api/admin/reports` và `Location` header đúng cho recomputation (không chạy API từ `acceptance/p3-b03` hay PR #19 thuần).
- **An toàn cơ sở dữ liệu:**
  - **TUYỆT ĐỐI KHÔNG** trỏ vào database shared, staging, production hoặc PostgreSQL cluster cá nhân ở port `5432`.
  - `PrivateRoot` bắt buộc nằm **ngoài** mọi thư mục Git repository.
  - Chỉ dùng tên DB thuộc allowlist `mealtrace_demo_laptop_1` đến `mealtrace_demo_laptop_5` khi restore.
  - Không sửa đổi hay ghi đè file `golden-final.dump`.

### 2.2. Các bước dựng môi trường dev cục bộ (từ Golden DB Backup)

1. **Khởi tạo cluster PostgreSQL private và restore từ `golden-final.dump`:**
   ```powershell
   # Nhập mật khẩu tạm cho cluster cục bộ trong phiên hiện tại (không commit, không lưu file)
   $env:MEALTRACE_DEMO_PASSWORD = Read-Host 'New private demo DB password' -AsSecureString | ForEach-Object { [Net.NetworkCredential]::new('', $_).Password }

   $kit    = 'D:\Capstone\MealTrace-p3-acceptance\acceptance-kit\demo-db.ps1'
   $root   = 'D:\Capstone\MealTrace-fe-dev\pg-cluster-1'   # Bắt buộc nằm ngoài mọi repo
   $backup = 'D:\Capstone\MealTrace-evidence\P3-B03-Acceptance\golden-final.dump'
   $port   = 55501                                          # Port cao bất kỳ != 5432

   & $kit Init    -PrivateRoot $root -Port $port
   & $kit Restore -PrivateRoot $root -Database mealtrace_demo_laptop_1 -BackupFile $backup
   & $kit Smoke   -PrivateRoot $root -Database mealtrace_demo_laptop_1
   ```
   Kết quả kỳ vọng: `SMOKE PASS database=mealtrace_demo_laptop_1 migrations=30`.

2. **Thiết lập `.NET User Secrets` cho API (tại worktree PR #23):**
   ```powershell
   & 'D:\Capstone\MealTrace-be3-fe-handoff\be\scripts\setup-dev-secrets.ps1'
   ```
   Script lưu `Jwt:Key` và mật khẩu seed vào `%APPDATA%\Microsoft\UserSecrets\<UserSecretsId>\secrets.json` (ngoài repo).

3. **Chạy API trong chế độ `Development` kết nối DB private vừa restore:**
   ```powershell
   $env:ASPNETCORE_ENVIRONMENT = 'Development'
   $env:ConnectionStrings__MealTrace = "Host=127.0.0.1;Port=$port;Database=mealtrace_demo_laptop_1;Username=mealtrace_demo_private;Password=$env:MEALTRACE_DEMO_PASSWORD;Pooling=false;SSL Mode=Disable"
   $env:Frontend__Origin = 'http://localhost:5173'

   # Mặc định theo launchSettings.json sẽ lắng nghe tại http://localhost:5184
   # (hoặc thêm --no-launch-profile và đặt $env:ASPNETCORE_URLS='http://127.0.0.1:<port>' nếu muốn chọn port riêng)
   dotnet run --project 'D:\Capstone\MealTrace-be3-fe-handoff\be\src\MealTrace.Api\MealTrace.Api.csproj'
   ```
   - Khi khởi động ở `Development` với `Seed:Enabled=true` (mặc định trong `Program.cs`), nếu DB mới restore chưa có tài khoản (`AspNetUsers = 0`), `DevelopmentSeeder.SeedAsync` sẽ tự tạo 4 role/tài khoản demo cơ bản (`ADMIN`, `TEACHER`, `KITCHEN_STAFF`, `PARENT`) và 1 lớp phụ `Lớp demo` (không ghi đè `Demo A`, `Demo B` hay dữ liệu serving của `golden.sql`). Nếu tài khoản đã tồn tại và đăng nhập được, không chạy lại seed hay reset mật khẩu.
   - OpenAPI/Swagger sẵn có tại `/swagger` và `/swagger/v1/swagger.json`.

---

## 3. Tài khoản kiểm thử và phân quyền (không lộ mật khẩu)

> **Lưu ý bảo mật:** Không lưu mật khẩu trong tài liệu hay mã nguồn. `golden.sql` và `golden-final.dump` **không chứa** tài khoản Identity nào.

| Vai trò | Nguồn tạo tài khoản | Định danh (Email tổng hợp) | Mục đích sử dụng trong WF-06 |
| --- | --- | --- | --- |
| `ADMIN` | `DevelopmentSeeder` (khi chạy API chế độ `Development` sau `setup-dev-secrets.ps1`) | `admin@demo.mealtrace.local` | Đăng nhập `POST /api/auth/login`, tạo/duyệt/từ chối/chỉnh sửa draft, đọc `as-approved`, chạy recomputation, export CSV/PDF, cấp/thu hồi scope cho Inspector. |
| `TEACHER`, `KITCHEN_STAFF`, `PARENT` | `DevelopmentSeeder` | `teacher@demo.mealtrace.local`, `kitchen@demo.mealtrace.local`, `parent@demo.mealtrace.local` | Kiểm tra chặn phân quyền (403 Forbidden) khi gọi route `/api/admin/reports*` hoặc route scoped không đúng quyền. |
| `Inspector` (không mang 4 staff role) | **CHƯA CÓ TRONG SEED** — ADMIN tự tạo qua `POST /api/admin/users` (hoặc cập nhật qua `PUT /api/admin/users/{id}`) với `inspectorAccessUntil` còn hạn | Do FE/dev tự chọn trong DB private (ví dụ email tổng hợp nội bộ) | Đọc báo cáo đã duyệt dạng redacted (`GET /api/reports/{id}`), đọc trace (`/trace`), so sánh recomputed (`?view=recomputed&artifactId=...`), export CSV/PDF theo phạm vi được cấp. |

- Xem mật khẩu seed cục bộ (chỉ trên máy dev của bạn, không chia sẻ/commit): đọc qua `.NET User Secrets` hoặc chạy `setup-dev-secrets.ps1` ở local.

---

## 4. Định danh mẫu đã xác minh trong `golden.sql`

Tất cả GUID và ngày dưới đây được trích trực tiếp từ `acceptance-kit/golden.sql` và đã xác minh bằng `smoke.sql`:

| Đối tượng | Giá trị đã xác minh | Ghi chú hành vi |
| --- | --- | --- |
| Lớp có dữ liệu phục vụ (`Demo A`) | `00000000-0000-0000-0000-000000000101` | Năm học `2026-2027`, có 1 bữa trưa đầy đủ serving + nguồn ở V2. |
| Lớp rỗng (`Demo B`) | `00000000-0000-0000-0000-000000000102` | Năm học `2026-2027`, không có bữa ăn → dùng test trạng thái `INCOMPLETE` / `NO_APPLICABLE_MEALS`. |
| Ngày ăn (`MealDay`) | `00000000-0000-0000-0000-000000000103` | `Date: 2026-11-19`, `MealType: Lunch`, `IsCancelled: false`. |
| Kỳ báo cáo khuyến nghị cho FE | `periodStart: "2026-11-01"`, `periodEnd: "2026-11-30"`, `mealTypes: ["Lunch"]` | Khớp giới hạn validator (tối đa 31 ngày, chênh lệch ≤ 30 ngày). |
| PortionSettlement (`Demo A`) | v1: `...0119` (18 suất) → v2: `...0120` (20 suất) | Bản mới nhất là 20 suất. |
| Serving & ServingVersions | Serving `...0121` · v1: `...0122` (thiếu 400 g nguồn) → v2: `...0123` (đủ 1000 g = 600 + 400 g) | Draft tạo từ Golden DB sẽ đọc bản mới nhất v2 (`...0123`). |
| Nguyên liệu & Nutrient Versions | Ingredient `...0108` (`Synthetic egg`, `g`) · v1: `...0109` (`100 kcal/100g`, `EffectiveFrom: 2026-11-01T00:00:00Z`) · v2: `...0110` (`110 kcal/100g`, `EffectiveFrom: 2026-11-20T00:00:00Z`, `RecordedAt: 2026-11-20T08:00:00Z`) | Serving v2 đang pin `...0109` → 1000 g = 1000 kcal (Protein 100 g, Fat 50 g, Carb 20 g). |
| Nhà cung cấp & Source Entries | Supplier A (`...0113`) / Entry v1 `...0117` (`SYN-A-18`, phân bổ 600 g) · Supplier B (`...0114`) / Entry v1 `...0118` → v2 `...0131` (`SYN-B-19-CORRECTED`, phân bổ 400 g) | Chứng minh split-source (2 NCC / 2 phiếu nhập) và lịch sử hiệu chỉnh append-only. |
| `MonthlyReport` ID | **Không có sẵn trong DB** (`count = 0` theo thiết kế của `smoke.sql`) | FE lấy `id`, `version`, `inputsHash`, `approvedHash`, `artifactId` động từ response khi gọi API. |

---

## 5. Các bước để FE kiểm thử luồng WF-06 hiện có

1. **Đăng nhập ADMIN:** `POST /api/auth/login` → lưu Bearer JWT, gắn vào header `Authorization: Bearer <token>`.
2. **Kiểm tra danh sách trống ban đầu (`GET /api/admin/reports`):**
   - Gọi `GET /api/admin/reports?page=1&pageSize=20` (hoặc `GET /api/admin/reports`) → trả `200`, `items: []`, `total: 0`.
   - *(Ghi nhận lịch sử: ở commit cũ `3ab8b66`, việc bỏ trống `periodStart`, `periodEnd` hoặc `classId` gây HTTP 500 `42P18` trên PostgreSQL; lỗi này đã được vá trên HEAD mới nhất của nhánh `be3/fe-integration-readiness`.)*
3. **Preview & Tạo Draft đầy đủ (`Demo A`):**
   - `POST /api/report-drafts/preview` với `periodStart: "2026-11-01"`, `periodEnd: "2026-11-30"`, `classIds: ["00000000-0000-0000-0000-000000000101"]`, `mealTypes: ["Lunch"]`.
   - `POST /api/admin/reports/drafts` với payload trên + `clientRequestId` (GUID mới). Lưu `id`, `version`, `inputsHash`, `payloadHash`.
   - Gọi lại cùng `clientRequestId` và cùng scope để kiểm tra idempotency; gọi cùng `clientRequestId` nhưng khác scope để kiểm tra `409 IDEMPOTENCY_SCOPE_CONFLICT`.
4. **Tạo Draft thiếu dữ liệu (`Demo B`):**
   - `POST /api/admin/reports/drafts` với `classIds: ["00000000-0000-0000-0000-000000000102"]`, `clientRequestId` mới → kiểm tra hiển thị `completenessStatus: "INCOMPLETE"` và issue `NO_APPLICABLE_MEALS`.
5. **Mở lại báo cáo sau phiên khác (Discovery):**
   - `GET /api/admin/reports?periodStart=2026-11-01&periodEnd=2026-11-30&classId=00000000-0000-0000-0000-000000000101&state=DRAFT` → lấy `items[].id` rồi gọi `GET /api/admin/reports/{id}`.
6. **Review (Reject → Revise → Approve — ĐÚNG TRẠNG THÁI BACKEND):**
   - **Không thể Approve trực tiếp bản đã Reject:** sau khi gọi `POST /api/admin/reports/{id}/reject` (200, `state: "REJECTED"`), nếu gọi `POST /api/admin/reports/{id}/approve` trên cùng version sẽ trả **`409 DRAFT_REJECTED`**.
   - **Bắt buộc thay đổi dữ liệu upstream trước khi Revise:** gọi `POST /api/admin/reports/{id}/revisions` khi dữ liệu đầu vào chưa đổi sẽ trả **`409 UNCHANGED_INPUTS`**. Muốn đi đủ chuỗi `Reject → Revise (v2, DRAFT) → Approve (v2)` trên cùng 1 báo cáo, phải cập nhật dữ liệu serving/source/settlement/nutrient của kỳ đó trong DB private rồi mới gọi `/revisions` và `/approve` với `expectedVersion: 2` + `inputsHash` mới.
   - **Cách kiểm thử nhanh trên Golden DB không cần sửa dữ liệu nguồn:** dùng draft `Demo B` (hoặc tạo một draft riêng khác) để test `POST .../reject` (200) + xác nhận `POST .../approve` bị `409 DRAFT_REJECTED`; còn trên draft `Demo A` (đang ở `DRAFT`), gọi thẳng `POST /api/admin/reports/{id}/approve` với `expectedVersion: 1`, `inputsHash`, `reason` → lưu `approvedHash`.
7. **Đọc bản đóng băng (`As-Approved`) và Truy xuất nguồn (`Trace`):**
   - `GET /api/admin/reports/{id}?view=as-approved` (ADMIN — đủ metadata đóng băng & payload).
   - `GET /api/reports/{id}/trace` (xem chuỗi serving → ingredient use → `...0117` (600 g, Supplier A) + `...0131` (400 g, Supplier B)).
8. **Tái tính & So sánh (`Recomputed / Comparison`):**
   - `POST /api/admin/reports/{id}/recomputations` với `expectedVersion`, `approvedHash`, `validAt`, `knownAt` (`validAt <= knownAt <= giờ server`), `reason`.
   - Lưu ý mốc dữ liệu `golden.sql`: bản nutrient v2 (`...0110`, 110 kcal/100g) có `EffectiveFrom = 2026-11-20T00:00:00Z`, `RecordedAt = 2026-11-20T08:00:00Z`. Nếu muốn thấy chênh lệch +100 kcal (1000 → 1100 kcal) mà không sửa DB, truyền `validAt` và `knownAt` từ sau `2026-11-20T08:00:00Z` (và ≤ giờ server hiện tại), hoặc tạo hiệu chỉnh nguồn/dinh dưỡng mới qua API sau khi approve.
   - Đọc kết quả so sánh qua `GET /api/reports/{id}?view=recomputed&artifactId={artifactId}` (hoặc theo header `Location` từ 201 trên PR #23).
9. **Xuất file CSV / PDF:**
   - As-Approved: `GET /api/reports/{id}/csv` và `GET /api/reports/{id}/pdf`.
   - Recomputed: thêm `?view=recomputed&artifactId={artifactId}`.
10. **Cấp quyền & Kiểm thử Inspector Scoped Access:**
    - ADMIN tạo tài khoản Inspector (không mang 4 staff role) kèm `inspectorAccessUntil` còn hạn qua `POST /api/admin/users`.
    - ADMIN cấp scope cho báo cáo đã duyệt qua `POST /api/admin/reports/{id}/inspector-scopes` với `userId`, `classId: "00000000-0000-0000-0000-000000000101"`, `fromDate: "2026-11-01"`, `throughDate: "2026-11-30"`.
    - Đăng nhập bằng tài khoản Inspector → gọi `GET /api/reports/{id}`, `/trace`, `/csv`, `/pdf` (kỳ vọng `200`, `redacted: true`, che thông tin liên hệ NCC).
    - ADMIN thu hồi scope qua `DELETE /api/admin/reports/{id}/inspector-scopes/{scopeId}` → Inspector gọi lại bị `403`.

---

## 6. Kết quả trả về và dấu hiệu hiển thị kỳ vọng

| Thao tác | HTTP Status | Dấu hiệu dữ liệu / UI kỳ vọng |
| --- | --- | --- |
| `POST /api/report-drafts/preview` (`Demo A`) | `200` | Projection có 1 bữa `2026-11-19 Lunch`, 20 suất, nutrition ở trạng thái `UNCALCULATED`. |
| `POST /api/admin/reports/drafts` (`Demo A`) | `201` | `state: "DRAFT"`, `version: 1`, `completenessStatus: "COMPLETE"`, tổng 1000 g = 600 g (`SYN-A-18`) + 400 g (`SYN-B-19-CORRECTED`), 1000 kcal, `referenceStatus: "UNAVAILABLE_NO_AGE_GROUP_IN_MONTHLY_SCOPE"`. |
| `POST /api/admin/reports/drafts` (`Demo B`) | `201` | `completenessStatus: "INCOMPLETE"`, `issues` chứa `NO_APPLICABLE_MEALS`. |
| `POST /api/admin/reports/{id}/approve` | `200` | `state: "APPROVED"`, trả `approvedHash`, `algorithmVersion`, `roundingVersion`, `approvedByUserId`, `approvedAt`, `reason`, frozen payload. |
| `GET /api/admin/reports/{id}?view=as-approved` | `200` | Payload và `approvedHash` bất biến kể cả khi có hiệu chỉnh về sau. |
| `POST /api/admin/reports/{id}/recomputations` | `201` | Trả `document.artifactId`, `comparison.nutrientDeltas` và `comparison.inputDifferences`; header `Location` trỏ `/api/reports/{id}?view=recomputed&artifactId=...` (trên PR #23). |
| `GET /api/reports/{id}/csv` · `/pdf` | `200` | CSV: `text/csv; charset=utf-8` có chống formula injection; PDF: `application/pdf` bắt đầu bằng `%PDF-`. Báo cáo chưa approve trả `404`. |
| Inspector đọc đúng scope / sau thu hồi / hết hạn | `200` / `403` / `401` | `200` trả `redacted: true` (ẩn contact NCC); thu hồi scope trả `403`; hết hạn grant/token trả `401`. |

---

## 7. Dữ liệu còn thiếu và các phụ thuộc chưa chốt

1. **Tài khoản Inspector & Report Scope:** Chưa có sẵn trong `golden.sql` lẫn `DevelopmentSeeder.cs` — FE phải tạo qua API ADMIN (`POST /api/admin/users` + `POST /api/admin/reports/{id}/inspector-scopes`).
2. **Báo cáo mẫu đã tạo / đã duyệt sẵn:** `MonthlyReports` cố ý bắt đầu rỗng (`0` dòng) để test trọn vẹn vòng đời qua API.
3. **Kịch bản `POST .../revisions` và `422 REPORT_SOURCE_INCOMPLETE`:** Trong `golden.sql`, `Demo A` đã có sẵn Serving v2 đủ nguồn nên không tự kích hoạt `422` khi approve; để test `revisions` cần thay đổi dữ liệu upstream qua API sau khi tạo draft.
4. **Dữ liệu đa tháng / đa lớp / 3 năm học:** `golden.sql` chỉ có 1 bữa trưa của 1 lớp (`Demo A`) — không dùng để đo hiệu năng 3 năm học (`W06-06`).
5. **Phụ thuộc nhánh mã nguồn & chính sách:**
   - FE bắt buộc chạy API từ PR #23 (`3ab8b66`) để có `GET /api/admin/reports` và sửa `Location` recomputation.
   - PR #19, PR #20 (hardening) và PR #23 chưa merge vào nhánh chính.
   - Các `POLICY_DECISION` đang chờ reviewer chốt: mã `422 REPORT_SOURCE_INCOMPLETE` khi approve, chính sách Inspector scoped read, nguồn age-group reference do trường duyệt, và sai khác `404` vs `409` khi export báo cáo chưa duyệt.
   - API hiện chưa có endpoint đọc lịch sử reject event (`NON_BLOCKING` cho thao tác FE, nhưng là release/audit gap).
   - Toàn bộ 30 ca trong `acceptance-kit/BM04-matrix.csv` giữ nguyên `NOT_RUN`.

---

## 8. Cách reset môi trường phát triển cô lập an toàn

`demo-db.ps1` **cố ý không có lệnh drop/reset** để bảo vệ dữ liệu. Để reset sạch môi trường FE dev cục bộ một cách an toàn:

- **Cách 1 (khuyến nghị — tạo database sạch kế tiếp trong cùng cluster private):**
  1. Dừng tiến trình `dotnet run` của API.
  2. Chạy `Restore` sang slot kế tiếp trong allowlist (`mealtrace_demo_laptop_2` … `_5`) từ cùng file `golden-final.dump`:
     ```powershell
     & $kit Restore -PrivateRoot $root -Database mealtrace_demo_laptop_2 -BackupFile $backup
     & $kit Smoke   -PrivateRoot $root -Database mealtrace_demo_laptop_2
     ```
  3. Cập nhật `Database=mealtrace_demo_laptop_2` trong biến môi trường `ConnectionStrings__MealTrace` rồi khởi động lại API.

- **Cách 2 (khi đã dùng hết 5 slot — dừng và tạo cluster private mới):**
  1. Dừng API, chạy `& $kit Stop -PrivateRoot $root`, và xóa biến môi trường `MEALTRACE_DEMO_PASSWORD` / `ConnectionStrings__MealTrace`.
  2. (Tùy chọn) Xóa thủ công thư mục `$root` cục bộ ngoài repo sau khi đã dừng PostgreSQL hoàn toàn.
  3. Khởi tạo lại tại một thư mục `$root` mới (và port cao mới != 5432) bằng `Init` → `Restore` → `Smoke`.

---

## 9. Tổng hợp trạng thái: READY / VERIFIED / FAILED / MISSING / UNVERIFIED

### 9.1. Kiểm kê năng lực dữ liệu & xác minh runtime trên PR #23 (sau bản vá `42P18`) + Golden DB restore

| Hạng mục | Trạng thái | Căn cứ thực tế |
| --- | --- | --- |
| Đăng nhập 4 tài khoản demo (`ADMIN`, `KITCHEN_STAFF`, `TEACHER`, `PARENT`) | **VERIFIED** (sau `DevelopmentSeeder`) | DB mới restore có `AspNetUsers = 0`; sau khi khởi chạy API `Development`, cả 4 role đều `POST /api/auth/login` 200 và `GET /api/auth/me` 200; ẩn danh `401`, `TEACHER` gọi `/api/admin/reports` bị `403`. |
| Lớp học, ngày ăn & dữ liệu serving | **READY** | `golden.sql` + `smoke.sql` xác minh 2 lớp (`Demo A`, `Demo B`), 1 `MealDay` (`2026-11-19 Lunch`), 2 `PortionSettlements`, 2 `ServingVersions` (v1 gap 400 g, v2 đủ 1000 g). |
| Sử dụng nguyên liệu & dinh dưỡng | **READY** | `golden.sql` có 1000 g `Synthetic egg`, 2 `IngredientVersions` (`100` và `110 kcal/100g`), `SourceRef` tách biệt phiếu nhập. |
| Truy xuất nguồn gốc nguyên liệu | **VERIFIED** | 2 NCC (`Synthetic Supplier A/B`), 2 source entries, hiệu chỉnh append-only (`SYN-B-19-CORRECTED`), split-source 600 + 400 g; `GET /api/reports/{id}/trace` 200. |
| Tạo monthly draft & Discovery (`GET /api/admin/reports`) | **VERIFIED** | Preview 200, Draft `Demo A` 201 (`COMPLETE`), Draft `Demo B` 201 (`INCOMPLETE`). Sau bản vá `CAST(... AS text)` trên `be3/fe-integration-readiness`: cả 2 ca PostgreSQL `MonthlyReportDiscoveryTests` và HTTP smoke đều **PASS** (`200`) cho không filter, bỏ từng filter, đủ filter, phân trang và kết quả rỗng. *(Lịch sử: ở `3ab8b66` trước bản vá, bỏ trống filter trả 500 `42P18`.)* |
| Reject → Revise → Approve & đọc `As-Approved` | **PARTIAL** | **VERIFIED:** Reject 200 (`REJECTED`), Approve sau Reject trả `409 DRAFT_REJECTED`, Revise chưa đổi nguồn trả `409 UNCHANGED_INPUTS`, Approve `Demo A` 200 + `As-Approved` 200 khớp `approvedHash`. **UNVERIFIED:** Luồng `Revise` tạo v2 sau khi cập nhật dữ liệu upstream. |
| Recomputed / Comparison + `Location` follow-up | **VERIFIED** (HTTP smoke) | `POST .../recomputations` (`validAt/knownAt = 2026-11-20T09:00:00Z`) trả **201**, `Location` trỏ `/api/reports/{id}?view=recomputed&artifactId=...`; `GET` theo `Location` trả **200** (`kcalApproved=1000`, `kcalRecomputed=1100`, `kcalDelta=+100`). *(Lưu ý: ca xUnit `MonthlySlice3_RecomputeFrozenExportsAndInspectorScope` không chạy lại trong lượt vá này.)* |
| Xuất CSV / PDF (As-Approved & Recomputed) | **VERIFIED** | Cả 4 route export đều trả **200** (`text/csv; charset=utf-8` và `application/pdf` bắt đầu bằng `%PDF-`) trên bản restore Golden DB. |
| Inspector scoped access | **MISSING** (trong seed) / **UNVERIFIED** (runtime PR #23) | Không có tài khoản Inspector/scope trong `golden.sql`/`DevelopmentSeeder`; không tạo Inspector trong lượt smoke này (cần cấp động qua API ADMIN nếu test). |

### 9.2. Tương thích schema & kết quả chạy thực tế (Task 2)

- **Tương thích schema 30 migrations với PR #19 (`51212c4`) và PR #23 (`be3/fe-integration-readiness`):** **VERIFIED** — 0 thay đổi migration/schema so với `a8f4520`; PR #23 API khởi chạy trên `golden-final.dump` xác nhận `No migrations were applied. The database is already up to date`.
- **Kết quả kiểm thử lịch sử ở `3ab8b66` (trước bản vá):** Auth 4 role, Draft/Reject/Approve/As-Approved/Trace/Recompute+`Location`/CSV/PDF đều **PASS**, nhưng `GET /api/admin/reports` thiếu filter **FAIL (HTTP 500 `42P18`)**.
- **Kết quả kiểm thử hiện tại trên `be3/fe-integration-readiness` (sau bản vá `42P18`):** 10/10 ca `MonthlyReportDiscoveryTests` + `ApiContractTests` **PASS** trên SQLite & PostgreSQL private; HTTP smoke trên bản restore `golden-final.dump` **PASS** toàn bộ luồng discovery (không filter, bỏ từng filter, phân trang, rỗng), RBAC `401`/`403`, Approve và Recompute + `Location` follow-up (`+100 kcal`). Các phần chưa chạy trong lượt này: `Revise` v2 sau sửa dữ liệu upstream, `Inspector` scoped access, và ca xUnit `MonthlySlice3_RecomputeFrozenExportsAndInspectorScope`.
- **Trạng thái BM04:** Toàn bộ 30 ca trong `acceptance-kit/BM04-matrix.csv` giữ nguyên **NOT_RUN**; chưa phải release pass.
