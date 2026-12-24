# Purchase Management API

Backend Web API quản lý quy trình mua nguyên vật liệu: **báo giá → đơn mua hàng → phê duyệt → nhận hàng → kiểm tra chất lượng (QC) → cập nhật tồn kho**.

`C#` · `.NET 8` · `ASP.NET Core Web API` · `EF Core` · `SQL Server` · `JWT` · `Docker`

---

## Giới thiệu

Xuất phát từ nghiệp vụ quản lý thu mua nguyên vật liệu trong doanh nghiệp sản xuất, PurchaseManagement mô phỏng quy trình từ quản lý báo giá, lựa chọn nhà cung cấp, lập và phê duyệt đơn đặt hàng đến tiếp nhận hàng hóa, kiểm tra chất lượng và cập nhật tồn kho.

Dự án tập trung số hóa quy trình nghiệp vụ, kiểm soát trạng thái chứng từ, phân quyền theo vai trò và đảm bảo tính nhất quán dữ liệu giữa các bộ phận. Đặc biệt, tồn kho chỉ được cập nhật đối với hàng hóa đã hoàn tất QC và đạt yêu cầu.


## Quy trình mua hàng

```mermaid
sequenceDiagram
    autonumber
    actor B as Buyer
    actor M as PurchaseManager
    actor W as Warehouse
    participant S as Hệ thống

    B->>S: Tạo báo giá (RFQ) rồi chuyển Sent và QuoteReceived
    M->>S: Duyệt báo giá (Approved)
    M->>S: Convert sang PO (chỉ báo giá VND)
    S-->>B: PO ở trạng thái Draft
    B->>S: Submit PO
    M->>S: Duyệt PO hoặc trả về Draft kèm lý do
    B->>S: Đặt hàng (Ordered)
    W->>S: Tạo phiếu nhận hàng GRN (Pending)
    W->>S: Nhập kết quả QC
    alt QC đạt
        W->>S: Cập nhật tồn kho
        Note over W,S: Tồn kho tăng, PO thành PartialReceived hoặc FullyReceived
    else QC không đạt
        Note over W,S: GRN thành QCFailed, ghi nhận RejectedQty, không tăng tồn kho
    end
    M->>S: Đóng PO (Closed)
```

## Chức năng chính

| Module | Endpoint | Mô tả |
|---|---|---|
| Xác thực | `/api/auth` | Đăng nhập, refresh token (có rotation), đăng xuất, tạo user (Admin) |
| Nhà cung cấp | `/api/suppliers`, `/api/supplier-kpis` | CRUD (xóa mềm), vật tư theo NCC, lịch sử PO, KPI theo tháng |
| Vật tư | `/api/materials`, `/api/material-categories` | CRUD (xóa mềm), lọc, cảnh báo tồn kho thấp |
| Báo giá | `/api/quotations` | Tạo, đổi trạng thái, convert sang PO |
| Đơn mua hàng | `/api/purchase-orders` | Tạo, đổi trạng thái, hủy, chờ duyệt, tiến độ giao hàng |
| Nhận hàng và QC | `/api/goods-receipts` | Tạo phiếu nhận, chờ QC, nhập QC, cập nhật tồn kho |
| Báo cáo | `/api/reports` | 9 báo cáo: chi tiêu, top NCC/vật tư, thời gian xử lý PO, tồn kho thấp, hàng chờ giao... |

## Business Rules tiêu biểu

**Máy trạng thái Purchase Order** (mỗi bước kiểm tra role ngay trong service):

```mermaid
stateDiagram-v2
    [*] --> Draft
    Draft --> Submitted: Buyer trở lên
    Submitted --> Approved: PurchaseManager trở lên
    Submitted --> Draft: Trả về, bắt buộc có lý do
    Approved --> Ordered: Buyer trở lên
    Ordered --> PartialReceived: Cập nhật tồn kho, còn thiếu hàng
    Ordered --> FullyReceived: Cập nhật tồn kho, nhận đủ
    PartialReceived --> FullyReceived: Nhận đủ
    PartialReceived --> Closed: Đóng thiếu, bắt buộc có lý do
    FullyReceived --> PartialReceived: Đảo phiếu nhập
    FullyReceived --> Ordered: Đảo phiếu nhập duy nhất
    PartialReceived --> Ordered: Đảo phiếu nhập duy nhất
    FullyReceived --> Closed: PurchaseManager trở lên
    Draft --> Cancelled
    Submitted --> Cancelled
    Approved --> Cancelled
    Ordered --> Cancelled
```

- **Báo giá:** hạn hiệu lực phải sau hôm nay, quá hạn tự chuyển `Expired`; không tạo cho nhà cung cấp ngừng hoạt động hoặc `Blacklisted`.
- **Convert báo giá → PO:** chỉ báo giá `Approved`, do PurchaseManager/Admin thực hiện. Mọi dòng phải có đơn giá, số ngày giao > 0, cùng loại tiền (hiện chỉ VND). Ngày giao dự kiến = ngày đặt + số ngày giao lớn nhất; việc tạo PO và đổi báo giá sang `Converted` nằm trong một transaction.
- **Purchase Order:** không tạo PO cho nhà cung cấp `Blacklisted`; hủy hoặc trả về Draft bắt buộc nhập lý do 10–500 ký tự; không hủy khi còn GRN `Pending`, `QCInProgress` hoặc `QCPassed`. Hỗ trợ ngoại tệ (lưu tỷ giá và `TotalAmountVnd`).
- **Nhận hàng (GRN):** chỉ cho PO `Ordered`/`PartialReceived`; ngày nhận không ở tương lai và không trước ngày đặt; **không nhận vượt số lượng còn lại** (đã tính cả các phiếu đang chờ QC hoặc chờ cập nhật kho); `IsOnTime` tự tính.
- **QC:** nhập đủ mọi dòng của phiếu; `PassedQty + FailedQty = SampleQty`; có hàng lỗi phải ghi lý do; `ConditionalPass` cần Warehouse quyết định chấp nhận hay không. Kết quả tính theo từng dòng; phiếu chỉ thành `QCFailed` khi mọi dòng bị loại.
- **Tồn kho:** `CurrentStock` không sửa được qua API vật tư; với GRN `QCPassed`, tồn kho và `ReceivedQty` của PO item tăng theo `ReceivedQty - FailedQty`, trong một transaction. Chỉ PO `Ordered` hoặc `PartialReceived` mới được QC/cập nhật tồn kho.
- **Đồng thời:** Materials, PurchaseOrders, PurchaseOrderItems và GoodsReceipts dùng `ROWVERSION`; xung đột cập nhật trả HTTP 409 (`CONCURRENCY_CONFLICT`).
- **Xóa mềm** nhà cung cấp/vật tư bị chặn khi còn PO đang hoạt động.
- **KPI nhà cung cấp:** `Score = OnTimeRate × 0.40 + QCPassRate × 0.35 + QuantityAccuracy × 0.25`; dưới 60 cảnh báo vàng, dưới 40 cảnh báo đỏ kèm gợi ý blacklist.

## Phân quyền

| Role | Quyền chính |
|---|---|
| `Admin` | Quản trị, tạo user, xóa mềm nhà cung cấp/vật tư, và các quyền của PurchaseManager. **Không** thực hiện được QC và cập nhật tồn kho |
| `PurchaseManager` | Duyệt báo giá/PO, convert, hủy/đóng PO, quản lý nhà cung cấp và vật tư, tính KPI |
| `Buyer` | Tạo và gửi báo giá, tạo/submit PO, đánh dấu đã đặt hàng, tạo GRN |
| `Warehouse` | Tạo GRN, nhập QC, cập nhật tồn kho (**chỉ role này** được QC và cập nhật kho) |
| `Viewer` | Chỉ đọc PO, GRN, nhà cung cấp, vật tư, báo cáo (không xem được báo giá) |

Phân quyền theo policy ở Controller, và kiểm tra thêm theo từng bước chuyển trạng thái ở Service.

## Kiến trúc và Database

```text
PurchaseManagement.API              Controllers, Middleware, cấu hình JWT / Swagger / DI
PurchaseManagement.Core             Entities, Interfaces (Repository, Service), FluentValidation validators
PurchaseManagement.Infrastructure   DbContext (EF Core), Repositories, UnitOfWork, Services (nghiệp vụ)
PurchaseManagement.Shared           DTOs, ApiResponse, Exceptions, JwtSettings
```

Luồng xử lý: `Controller → Service → Repository / UnitOfWork → EF Core → SQL Server`; thao tác ghi nhiều bảng chạy trong transaction. Schema và seed dùng `ROWVERSION` để EF Core phát hiện cập nhật đồng thời; không dùng EF Migrations.

- **Xử lý lỗi tập trung:** `GlobalExceptionMiddleware` chuyển exception nghiệp vụ thành HTTP status (400, 401, 403, 404, 409) kèm `errorCode` ổn định; validation bằng FluentValidation.
- **Logging:** Serilog, mỗi request có `X-Correlation-ID` và `UserId`; thay đổi trạng thái PO được ghi log.
- **Database-first:** schema và seed nằm trong `database/init/` (không dùng EF Migrations), entity scaffold bằng EF Core Power Tools. 22 bảng, có `CHECK` constraint cho trạng thái, số lượng, tiền tệ.

```mermaid
erDiagram
    Suppliers ||--o{ Quotations : "báo giá"
    Quotations ||--|{ QuotationItems : ""
    Quotations |o--o| PurchaseOrders : "convert"
    Suppliers ||--o{ PurchaseOrders : "đặt hàng"
    PurchaseOrders ||--|{ PurchaseOrderItems : ""
    PurchaseOrders ||--o{ GoodsReceipts : "nhận hàng"
    GoodsReceipts ||--|{ GoodsReceiptItems : ""
    PurchaseOrderItems ||--o{ GoodsReceiptItems : ""
    GoodsReceiptItems ||--o| QCResults : "QC"
    Materials ||--o{ PurchaseOrderItems : ""
    Materials ||--o{ GoodsReceiptItems : ""
    Suppliers ||--o{ SupplierKPIs : "đánh giá"
```

## Technology Stack

| Thành phần | Công nghệ |
|---|---|
| Ngôn ngữ / Framework | C#, .NET 8, ASP.NET Core Web API |
| ORM / Database | Entity Framework Core 8, SQL Server 2022 |
| Xác thực | JWT Bearer, BCrypt (work factor 12), refresh token lưu dạng hash SHA-256 |
| Validation | FluentValidation |
| Logging | Serilog |
| API docs | Swagger (Swashbuckle) |
| Triển khai | Docker, Docker Compose (multi-stage build, chạy non-root) |

## Chạy bằng Docker

**Yêu cầu:** Docker Desktop (hoặc Docker Engine + Compose v2), cổng `8080` còn trống và khoảng 2 GB RAM trống cho SQL Server.

**Bước 1: Clone project**

```bash
git clone https://github.com/MinhDuyN/PurchaseManagement.git
cd PurchaseManagement
```

**Bước 2: Khởi chạy hệ thống**

```bash
docker compose up -d --build
```

Docker Compose tự động điều phối quá trình khởi chạy các service theo cấu hình dependency: SQL Server → khởi tạo database và dữ liệu mẫu → API.

Lần chạy đầu tiên có thể mất vài phút để tải image, build và khởi tạo database.

**Bước 3: Truy cập API**

Sau khi các service khởi chạy hoàn tất, mở Swagger:

**http://localhost:8080/swagger**

👉 **[Xem hướng dẫn kiểm thử API chi tiết – Hướng dẫn chạy thử từng nghiệp vụ trên Swagger, kèm request mẫu, kết quả mong đợi và các kịch bản kiểm tra phân quyền](docs/TESTING_GUIDE.md)**

## Tài khoản demo

**Mật khẩu chung:** `Admin@123456`

| Role | Email |
|---|---|
| Admin | `admin@erp.vn` |
| PurchaseManager | `purchase.mgr@erp.vn` |
| Buyer | `buyer01@erp.vn`, `buyer02@erp.vn` |
| Warehouse | `warehouse01@erp.vn`, `warehouse02@erp.vn` |
| Viewer | `viewer@erp.vn` |

**Đăng nhập Swagger:**
1. Gọi `POST /api/auth/login` với email và mật khẩu ở trên.
2. Copy giá trị `data.accessToken` trong response.
3. Bấm **Authorize** (góc trên bên phải), dán token (không cần gõ `Bearer`) rồi **Authorize**.

Token hết hạn sau 30 phút theo cấu hình mặc định; khi gặp `401` chỉ cần đăng nhập lại. Muốn đổi role, bấm **Authorize → Logout** rồi đăng nhập tài khoản khác.

## Kiểm thử nhanh

Luồng đầy đủ, mỗi bước dùng đúng role:

1. `buyer01` tạo báo giá, chuyển `Sent`, nhập giá phản hồi (nếu chưa có) rồi chuyển `QuoteReceived`.
2. `purchase.mgr` duyệt báo giá và convert sang PO; `buyer01` submit; `purchase.mgr` duyệt; `buyer01` đặt hàng.
3. `warehouse01` tạo phiếu nhận hàng (GRN), nhập QC, rồi cập nhật tồn kho.
4. Kiểm tra `GET /api/materials/{id}` thấy tồn kho tăng và PO chuyển `FullyReceived`.

> Báo giá có sẵn trong seed đã quá hạn (tự chuyển `Expired`), hãy **tạo báo giá mới**.


## Kiểm thử tự động

Cần .NET SDK 8 trở lên và Docker đang chạy:

```bash
dotnet test PurchaseManagement.sln
```

Test khởi động API thật và một SQL Server riêng trong container, nên không đụng tới database của Docker Compose. Chi tiết từng nhóm test ở [mục 11 của hướng dẫn kiểm thử](docs/TESTING_GUIDE.md#11-kiểm-thử-tự-động).

## Hướng phát triển

Dự án được xây dựng theo hướng có thể mở rộng thêm các nghiệp vụ quản lý mua hàng và vận hành kho trong doanh nghiệp sản xuất.

Một số định hướng trong tương lai bao gồm:

- Mở rộng các nghiệp vụ liên quan đến hóa đơn, thanh toán và quản lý công nợ.
- Nâng cao khả năng báo cáo, phân tích và đánh giá hiệu quả nhà cung cấp.
- Tăng cường kiểm soát dữ liệu, khả năng xử lý đồng thời và độ tin cậy của hệ thống.
- Hoàn thiện kiểm thử tự động và quy trình triển khai.

## Tuyên bố độc lập

Đây là **dự án cá nhân do tôi phát triển độc lập** nhằm học tập và làm portfolio. Dự án **không sử dụng mã nguồn, dữ liệu, tài liệu hay quy trình nội bộ của bất kỳ doanh nghiệp nào**. Toàn bộ dữ liệu mẫu (nhà cung cấp, vật tư, tài khoản, đơn hàng) là dữ liệu giả lập do tôi tự tạo cho mục đích demo.

---

**Tác giả:** Nguyễn Minh Duy · [github.com/MinhDuyN](https://github.com/MinhDuyN)
