# ĐẶC TẢ KỸ THUẬT & LỘ TRÌNH PHÁT TRIỂN: HỆ THỐNG PHÊ DUYỆT TÀI LIỆU PHÂN TÁN (ĐỀ TÀI 12)

## 1. QUY TẮC BẮT BUỘC DÀNH CHO AI AGENT (ANTIGRAVITY RULES & HƯỚNG DẪN CHUNG)
1. **Ngôn ngữ & Nền tảng:** Bắt buộc sử dụng **C# (.NET 10)** (`net10.0`) với **ASP.NET Core Minimal API** (tổ chức bằng Extension Methods, ví dụ `MapDocumentEndpoints()`, **tuyệt đối không** sử dụng MVC Controller).
2. **Kiến trúc phân tán:** Bắt buộc tách biệt thành các service độc lập giao tiếp bất đồng bộ qua **RabbitMQ** (sử dụng thư viện **MassTransit**).
3. **Container hóa & Mạng Docker:** Mỗi service .NET bắt buộc có `Dockerfile` riêng. Toàn bộ hệ thống (`Database`, `RabbitMQ`, `DocumentService.API`, `NotificationService`, `Client.Web`) phải chạy được qua `docker-compose.yml`, các container giao tiếp với nhau qua **Docker network** và **service name** (**không hardcode `localhost`** trong mã nguồn hay cấu hình Docker).
4. **Tách cấu hình môi trường:** Mọi cấu hình phụ thuộc môi trường (Connection String, RabbitMQ host/user/pass, Service URLs, Ports) phải được tách khỏi mã nguồn thông qua `appsettings*.json` và biến môi trường (`environment` trong Docker Compose).
5. **Logging & Khả năng phục hồi (Resilience):** Phải có logging (`ILogger`) xuyên suốt luồng xử lý qua các thành phần chính (kèm `DocumentId` và trạng thái); có cơ chế phục hồi / chịu lỗi (**EF Core `EnableRetryOnFailure()`** cho Database và **RabbitMQ Durable Queue + Message Retry**) khi một thành phần tạm thời dừng hoạt động.
6. **Kỷ luật tiến độ (Strict Weekly Scope):** Dự án chia làm 8 mốc phát triển (tương ứng Tuần 2 đến Tuần 9). **TUYỆT ĐỐI KHÔNG** tự ý viết code của các tuần sau khi chưa được yêu cầu. Chỉ thực hiện đúng phạm vi của tuần được chỉ định.
7. **Cập nhật Checklist:** Sau khi hoàn thành xong mỗi tuần và kiểm tra không có lỗi build (`dotnet build`), phải cập nhật trạng thái `[ ]` thành `[x]` trong file này.

---

## 2. KIẾN TRÚC & CÔNG NGHỆ HỆ THỐNG
- **Luồng kiến trúc:** `Client.Web -> DocumentService.API (Minimal API) -> PostgreSQL -> RabbitMQ (Durable Queue + Retry) -> NotificationService (Minimal API + Consumer) -> SignalR -> Client.Web`
- **Cấu trúc Solution (`DocumentApprovalSystem.sln` - `.NET 10`):**
  1. `Shared.Contracts`: Class Library chứa các Integration Events (`DocumentSubmittedEvent`, `DocumentApprovedEvent`, `DocumentRejectedEvent`).
  2. `DocumentService.API`: Minimal API quản lý tài liệu, luồng trạng thái, lưu lịch sử xử lý, ghi log và phát sự kiện lên RabbitMQ.
  3. `NotificationService`: Minimal API / Background Consumer lắng nghe sự kiện từ RabbitMQ (hỗ trợ Retry & Durable Queue), ghi log thông báo và đẩy real-time qua SignalR Hub.
  4. `Client.Web`: Giao diện Web (HTML/Vanilla JS + SignalR Client) phục vụ demo trực quan.
- **Hạ tầng & Đóng gói (`Dockerfile` + `docker-compose.yml`):** Chạy RabbitMQ (kèm Management UI port `15672`), PostgreSQL, `DocumentService.API`, `NotificationService` và `Client.Web` trên cùng Docker network.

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

### 3.2. Danh sách Minimal API chuẩn (`DocumentService.API`)
- `POST /api/documents`: Tạo tài liệu mới (mặc định `Status = Draft`, tự động ghi 1 dòng `Created` vào `ApprovalHistories`).
- `GET /api/documents`: Lấy danh sách tài liệu (hỗ trợ query filter `?status=...&approverId=...&createdBy=...`).
- `GET /api/documents/{id}`: Xem chi tiết 1 tài liệu kèm toàn bộ danh sách `ApprovalHistories`.
- `POST /api/documents/{id}/submit`: Chuyển từ `Draft` -> `Submitted`. Lưu lịch sử. Phát sự kiện `DocumentSubmittedEvent`.
- `POST /api/documents/{id}/approve`: Chuyển từ `Submitted` -> `Approved`. Lưu lịch sử. Phát sự kiện `DocumentApprovedEvent`.
- `POST /api/documents/{id}/reject`: Chuyển từ `Submitted` -> `Rejected` (kèm `Comment` lý do). Lưu lịch sử. Phát sự kiện `DocumentRejectedEvent`.

---

## 4. LỘ TRÌNH 8 TUẦN (GITHUB COMMITS)

### Tuần 2 (Commit 1): Khởi tạo Solution & Hạ tầng Docker
- [x] Tạo Solution `DocumentApprovalSystem.sln` và 3 projects: `Shared.Contracts`, `DocumentService.API`, `NotificationService`.
- [x] Cấu hình tham chiếu (Project References) chuẩn giữa các project.
- [x] Tạo file `docker-compose.yml` chạy RabbitMQ (`rabbitmq:3-management`) và PostgreSQL.
- [x] Tạo file `.gitignore` chuẩn cho .NET / C#.
- **Commit message chuẩn:** `chore(week-2): init solution architecture and docker-compose for rabbitmq & database`

### Tuần 3 (Commit 2): Thiết kế Database & Entity Framework Core
- [x] Cài đặt NuGet packages cho EF Core trong `DocumentService.API`.
- [x] Tạo Models `Document`, `ApprovalHistory` và Enum `DocumentStatus` (`Draft`, `Submitted`, `Approved`, `Rejected`).
- [x] Cấu hình `AppDbContext` và chuỗi kết nối trong `appsettings.json`.
- [x] Tạo và chạy EF Core Migration khởi tạo bảng trong Database.
- **Commit message chuẩn:** `feat(week-3): setup ef core dbcontext, entities, and initial database migration`

### Tuần 4 (Commit 3 + Chuẩn hóa Minimal API & .NET 10): API Tạo & Tra cứu tài liệu
- [x] Nâng cấp toàn bộ project trong Solution lên `.NET 10` (`net10.0`).
- [x] Tạo các DTOs (Request/Response) cho việc tạo và xem tài liệu (`CreateDocumentRequest`, `DocumentResponse`, `DocumentDetailResponse`, `ApprovalHistoryResponse`).
- [x] Xây dựng Minimal API (`MapDocumentEndpoints()`) với 3 API đầu tiên: `POST /api/documents`, `GET /api/documents` (lọc theo `status`, `approverId`, `createdBy`), `GET /api/documents/{id}` (kèm `ApprovalHistories`), loại bỏ hoàn toàn MVC Controllers trong Solution.
- [x] Tự động ghi nhận lịch sử `Created` khi tạo mới tài liệu, bật `EnableRetryOnFailure()` cho EF Core DbContext và bổ sung `ILogger` ghi log (kèm `DocumentId` và trạng thái) luồng tạo & tra cứu tài liệu.
- **Commit message chuẩn:** `feat(week-4): implement document creation and query endpoints with history tracking`
- **Commit chuẩn hóa:** `refactor(week-4): upgrade to .net 10, migrate to minimal api and align with general guidelines`

### Tuần 5 (Commit 4): Xử lý luồng phê duyệt (State Machine - Minimal API)
- [x] Bổ sung 3 endpoint chuyển trạng thái bằng **Minimal API** (trong `MapDocumentEndpoints()`): `POST /api/documents/{id}/submit`, `POST /api/documents/{id}/approve`, `POST /api/documents/{id}/reject`.
- [x] Kiểm tra chặt chẽ điều kiện chuyển trạng thái (State Validation): chỉ `Draft` mới được `Submit`; chỉ `Submitted` mới được `Approve`/`Reject`. Sai luồng trả về `400 Bad Request`.
- [x] Cập nhật bảng `ApprovalHistories` tương ứng và ghi `ILogger` chi tiết (kèm `DocumentId`, trạng thái cũ/mới) cho từng bước chuyển trạng thái.
- **Commit message chuẩn:** `feat(week-5): implement state transitions for submit, approve, and reject workflows`

### Tuần 6 (Commit 5): Tích hợp RabbitMQ Publisher & Durable/Retry Config
- [x] Định nghĩa các Event records/classes trong `Shared.Contracts`: `DocumentSubmittedEvent`, `DocumentApprovedEvent`, `DocumentRejectedEvent`.
- [x] Cài đặt và cấu hình `MassTransit.RabbitMQ` trong `DocumentService.API`; tách cấu hình RabbitMQ (Host, VirtualHost, Username, Password) qua biến môi trường / `appsettings.json` (không hardcode `localhost`).
- [x] Cấu hình Message Persistence / Durable Queue và Publish sự kiện lên RabbitMQ kèm `ILogger` ngay sau khi lưu thay đổi trạng thái vào Database thành công.
- **Commit message chuẩn:** `feat(week-6): integrate rabbitmq publisher to emit events on document status change`

### Tuần 7 (Commit 6): Xây dựng Notification Service (Minimal API + RabbitMQ Consumer + Retry)
- [ ] Cài đặt và cấu hình `MassTransit.RabbitMQ` trong `NotificationService` (Minimal API, tách cấu hình qua biến môi trường), cấu hình **Durable Queue** và **Retry Policy** (`UseMessageRetry`) để tự phục hồi khi gặp lỗi tạm thời hoặc khi service khởi động lại.
- [ ] Viết các Consumer lắng nghe 3 sự kiện từ RabbitMQ (`DocumentSubmittedConsumer`, `DocumentApprovedConsumer`, `DocumentRejectedConsumer`).
- [ ] Xử lý logic định tuyến thông báo (`Submitted` -> `ApproverId`; `Approved`/`Rejected` -> `CreatedBy`) và ghi `ILogger` chi tiết luồng nhận & xử lý sự kiện.
- **Commit message chuẩn:** `feat(week-7): implement rabbitmq consumers in notification service for event processing`

### Tuần 8 (Commit 7): Giao diện Client, SignalR Real-time & Dockerfile từng service
- [ ] Tích hợp `SignalR` Hub (`NotificationHub`) vào `NotificationService` qua Minimal API (`MapHub`) để đẩy thông báo real-time tới đúng user (`CreatedBy` hoặc `ApproverId`) kèm `ILogger`.
- [ ] Cấu hình CORS và tách URL/Port của các service qua biến môi trường / cấu hình ngoài mã nguồn.
- [ ] Tạo giao diện web (`Client.Web` bằng HTML/JS) cho phép: tạo tài liệu, gửi duyệt, phê duyệt/từ chối, xem lịch sử và nhận pop-up thông báo real-time.
- [ ] Tạo `Dockerfile` riêng cho từng service .NET (`DocumentService.API/Dockerfile`, `NotificationService/Dockerfile`).
- **Commit message chuẩn:** `feat(week-8): add signalr real-time notification and client web interface`

### Tuần 9 (Commit 8): Hoàn thiện Docker Compose trọn bộ, Xử lý lỗi & Tài liệu hóa
- [ ] Hoàn thiện `docker-compose.yml` chạy toàn bộ hệ thống (`postgres`, `rabbitmq`, `documentservice`, `notificationservice`, `client-web`) trên cùng Docker network, giao tiếp qua service name (không hardcode `localhost`) và cấu hình qua biến môi trường.
- [ ] Bổ sung Global Exception Handling (Minimal API) và Health Check (`/health`) cho các service.
- [ ] Cấu hình Swagger UI đầy đủ mô tả cho các Minimal API endpoint.
- [ ] Viết file `README.md` chi tiết hướng dẫn cài đặt, build, chạy `docker-compose up --build` và kịch bản demo luồng phân tán (bao gồm kịch bản tạm dừng `NotificationService` và kiểm chứng cơ chế phục hồi nhận lại message từ RabbitMQ).
- **Commit message chuẩn:** `docs(week-9): add error handling, swagger documentation, and complete readme guide`
