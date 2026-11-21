# ĐẶC TẢ KỸ THUẬT & LỘ TRÌNH PHÁT TRIỂN: HỆ THỐNG PHÊ DUYỆT TÀI LIỆU PHÂN TÁN (ĐỀ TÀI 12)

## 1. QUY TẮC BẮT BUỘC DÀNH CHO AI AGENT (ANTIGRAVITY RULES)
1. **Ngôn ngữ & Framework:** Bắt buộc sử dụng **C# (.NET 8)** với ASP.NET Core Web API. Không sử dụng ngôn ngữ backend khác.
2. **Kiến trúc phân tán:** Bắt buộc tách biệt thành các service độc lập giao tiếp bất đồng bộ qua **RabbitMQ** (sử dụng thư viện **MassTransit**).
3. **Kỷ luật tiến độ (Strict Weekly Scope):** Dự án chia làm 8 mốc phát triển (tương ứng Tuần 2 đến Tuần 9, tương ứng 8 commits trên GitHub). **TUYỆT ĐỐI KHÔNG** tự ý viết code của các tuần sau khi chưa được yêu cầu. Chỉ thực hiện đúng phạm vi của tuần được chỉ định.
4. **Cập nhật Checklist:** Sau khi hoàn thành xong mỗi tuần và kiểm tra không có lỗi build (`dotnet build`), phải cập nhật trạng thái `[ ]` thành `[x]` trong file này.

---

## 2. KIẾN TRÚC & CÔNG NGHỆ HỆ THỐNG
- **Luồng kiến trúc:** `Client -> DocumentService.API -> PostgreSQL/SQL Server -> RabbitMQ -> NotificationService -> SignalR -> Client`
- **Cấu trúc Solution (`DocumentApprovalSystem.sln`):**
  1. `Shared.Contracts`: Class Library chứa các DTO và Integration Events (`DocumentSubmittedEvent`, `DocumentApprovedEvent`, `DocumentRejectedEvent`).
  2. `DocumentService.API`: Web API quản lý tài liệu, luồng trạng thái, lưu lịch sử xử lý và phát sự kiện lên RabbitMQ.
  3. `NotificationService`: Web API / Background Consumer lắng nghe sự kiện từ RabbitMQ, lưu log thông báo và đẩy real-time qua SignalR Hub.
  4. `Client.Web`: Giao diện Web đơn giản (HTML/Vanilla JS + SignalR Client) phục vụ demo trực quan.
- **Hạ tầng (Docker Compose):** Chạy RabbitMQ (kèm Management UI port `15672`) và Database (PostgreSQL hoặc SQL Server).

---

## 3. THIẾT KẾ DỮ LIỆU & API TỐI THIỂU

### 3.1. Thực thể (Entities) trong `DocumentService`
- **`Document`**:
  - `Id` (Guid, PK)
  - `Title` (string, required)
  - `Content` (string, required)
  - `Status` (Enum: `Draft = 0`, `Submitted = 1`, `Approved = 2`, `Rejected = 3`)
  - `CreatedBy` (string - tên/mã người tạo)
  - `ApproverId` (string - tên/mã người phê duyệt)
  - `CreatedAt` (DateTime)
  - `UpdatedAt` (DateTime)
- **`ApprovalHistory`**:
  - `Id` (Guid, PK)
  - `DocumentId` (Guid, FK)
  - `Action` (string: `Created`, `Submitted`, `Approved`, `Rejected`)
  - `ActorId` (string - người thực hiện hành động)
  - `Comment` (string, nullable - ghi chú hoặc lý do từ chối)
  - `Timestamp` (DateTime)

### 3.2. Danh sách API chuẩn (`DocumentService.API`)
- `POST /api/documents`: Tạo tài liệu mới (mặc định `Status = Draft`, tự động ghi 1 dòng vào `ApprovalHistories`).
- `GET /api/documents`: Lấy danh sách tài liệu (hỗ trợ query filter `?status=...&approverId=...&createdBy=...`).
- `GET /api/documents/{id}`: Xem chi tiết 1 tài liệu kèm toàn bộ danh sách `ApprovalHistories`.
- `POST /api/documents/{id}/submit`: Chuyển từ `Draft` -> `Submitted`. Lưu lịch sử. Phát sự kiện `DocumentSubmittedEvent`.
- `POST /api/documents/{id}/approve`: Chuyển từ `Submitted` -> `Approved`. Lưu lịch sử. Phát sự kiện `DocumentApprovedEvent`.
- `POST /api/documents/{id}/reject`: Chuyển từ `Submitted` -> `Rejected` (kèm `Comment` lý do). Lưu lịch sử. Phát sự kiện `DocumentRejectedEvent`.

---

## 4. LỘ TRÌNH 8 TUẦN (8 GITHUB COMMITS)

### Tuần 2 (Commit 1): Khởi tạo Solution & Hạ tầng Docker
- [x] Tạo Solution `DocumentApprovalSystem.sln` và 3 projects: `Shared.Contracts`, `DocumentService.API`, `NotificationService`.
- [x] Cấu hình tham chiếu (Project References) chuẩn giữa các project.
- [x] Tạo file `docker-compose.yml` chạy RabbitMQ (`rabbitmq:3-management`) và PostgreSQL (hoặc SQL Server).
- [x] Tạo file `.gitignore` chuẩn cho .NET / C#.
- **Commit message chuẩn:** `chore(week-2): init solution architecture and docker-compose for rabbitmq & database`

### Tuần 3 (Commit 2): Thiết kế Database & Entity Framework Core
- [ ] Cài đặt NuGet packages cho EF Core trong `DocumentService.API`.
- [ ] Tạo Models `Document`, `ApprovalHistory` và Enum `DocumentStatus` (`Draft`, `Submitted`, `Approved`, `Rejected`).
- [ ] Cấu hình `AppDbContext` và chuỗi kết nối trong `appsettings.json`.
- [ ] Tạo và chạy EF Core Migration khởi tạo bảng trong Database.
- **Commit message chuẩn:** `feat(week-3): setup ef core dbcontext, entities, and initial database migration`

### Tuần 4 (Commit 3): API Tạo & Tra cứu tài liệu
- [ ] Tạo các DTOs (Request/Response) cho việc tạo và xem tài liệu.
- [ ] Xây dựng `DocumentsController` với 3 API đầu tiên: `POST /api/documents`, `GET /api/documents` (có lọc theo `status` và `approverId`), `GET /api/documents/{id}` (kèm `ApprovalHistories`).
- [ ] Tự động ghi nhận lịch sử `Created` khi tạo mới tài liệu.
- **Commit message chuẩn:** `feat(week-4): implement document creation and query endpoints with history tracking`

### Tuần 5 (Commit 4): Xử lý luồng phê duyệt (State Machine)
- [ ] Xây dựng 3 API chuyển trạng thái: `POST /api/documents/{id}/submit`, `POST /api/documents/{id}/approve`, `POST /api/documents/{id}/reject`.
- [ ] Kiểm tra chặt chẽ điều kiện chuyển trạng thái (State Validation): chỉ `Draft` mới được `Submit`; chỉ `Submitted` mới được `Approve`/`Reject`. Sai luồng trả về `400 Bad Request`.
- [ ] Cập nhật bảng `ApprovalHistories` tương ứng cho mỗi bước.
- **Commit message chuẩn:** `feat(week-5): implement state transitions for submit, approve, and reject workflows`

### Tuần 6 (Commit 5): Tích hợp RabbitMQ Publisher (Event-Driven)
- [ ] Định nghĩa các Event records/classes trong `Shared.Contracts`: `DocumentSubmittedEvent`, `DocumentApprovedEvent`, `DocumentRejectedEvent`.
- [ ] Cài đặt và cấu hình `MassTransit.RabbitMQ` trong `DocumentService.API`.
- [ ] Publish sự kiện tương ứng lên RabbitMQ ngay sau khi lưu thay đổi trạng thái vào Database thành công.
- **Commit message chuẩn:** `feat(week-6): integrate rabbitmq publisher to emit events on document status change`

### Tuần 7 (Commit 6): Xây dựng Notification Service (RabbitMQ Consumer)
- [ ] Cài đặt và cấu hình `MassTransit.RabbitMQ` trong `NotificationService`.
- [ ] Viết các Consumer lắng nghe 3 sự kiện từ RabbitMQ (`DocumentSubmittedConsumer`, `DocumentApprovedConsumer`, `DocumentRejectedConsumer`).
- [ ] Xử lý logic định tuyến thông báo (ví dụ: `Submitted` gửi thông báo đến `ApproverId`; `Approved`/`Rejected` gửi đến `CreatedBy`) và ghi log chi tiết ra Console/Database.
- **Commit message chuẩn:** `feat(week-7): implement rabbitmq consumers in notification service for event processing`

### Tuần 8 (Commit 7): Giao diện Client & Thông báo Real-time (SignalR)
- [ ] Tích hợp `SignalR` Hub (`NotificationHub`) vào `NotificationService` để đẩy thông báo real-time tới đúng user (`CreatedBy` hoặc `ApproverId`).
- [ ] Cấu hình CORS cho cả `DocumentService.API` và `NotificationService`.
- [ ] Tạo giao diện web đơn giản (`Client.Web` bằng HTML/JS) cho phép: tạo tài liệu, gửi duyệt, phê duyệt/từ chối, xem lịch sử và nhận pop-up thông báo real-time.
- **Commit message chuẩn:** `feat(week-8): add signalr real-time notification and client web interface`

### Tuần 9 (Commit 8): Hoàn thiện, Xử lý lỗi & Tài liệu hóa
- [ ] Bổ sung Global Exception Handling Middleware cho các API.
- [ ] Cấu hình Swagger UI đầy đủ mô tả cho các endpoint.
- [ ] Viết file `README.md` chi tiết hướng dẫn cài đặt, chạy `docker-compose`, chạy các service và kịch bản demo luồng phân tán.
- **Commit message chuẩn:** `docs(week-9): add error handling, swagger documentation, and complete readme guide`