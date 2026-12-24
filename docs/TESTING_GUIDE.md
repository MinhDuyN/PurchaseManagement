# Hướng dẫn kiểm thử

Tài liệu này giúp bạn chạy dự án và đi hết luồng **Quotation → PO → Approval → Goods Receipt → QC → Update Stock** bằng Swagger trong khoảng 15 phút.

Request body được lấy từ DTO và validator trong source; kết quả mong đợi được đối chiếu với logic của các Service. Các ID, mã chứng từ và ngày tháng trong ví dụ chỉ mang tính minh họa, hãy luôn dùng giá trị thật từ response của bước trước.

**Mục lục:** [1. Chuẩn bị](#1-chuẩn-bị) · [2. Đăng nhập và dùng JWT](#2-đăng-nhập-swagger-và-dùng-jwt) · [3. Smoke test](#3-smoke-test) · [4. Kịch bản A: luồng đầy đủ](#4-kịch-bản-a-luồng-đầy-đủ) · [5. Kịch bản B: nhận hàng từng phần và QC lỗi](#5-kịch-bản-b-nhận-hàng-từng-phần-và-qc-không-đạt) · [6. Kiểm tra phân quyền](#6-kiểm-tra-phân-quyền) · [7. KPI nhà cung cấp](#7-tùy-chọn-kpi-nhà-cung-cấp) · [8. Xử lý sự cố](#8-xử-lý-sự-cố) · [9. Kiểm thử các sửa lỗi nghiệp vụ](#9-kiểm-thử-các-sửa-lỗi-nghiệp-vụ)

---

## 1. Chuẩn bị

### Chạy ứng dụng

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

### Tài khoản demo

Mật khẩu chung: `Admin@123456`

| Role | Email | Dùng trong hướng dẫn này để |
|---|---|---|
| Buyer | `buyer01@erp.vn` | Tạo/gửi báo giá, tạo/submit PO, đặt hàng |
| PurchaseManager | `purchase.mgr@erp.vn` | Duyệt báo giá, convert, duyệt/đóng PO, tính KPI |
| Warehouse | `warehouse01@erp.vn` | Tạo GRN, QC, cập nhật tồn kho |
| Admin | `admin@erp.vn` | Kiểm tra phân quyền |
| Viewer | `viewer@erp.vn` | Kiểm tra phân quyền |

Ngoài ra còn `buyer02@erp.vn` và `warehouse02@erp.vn`.

### Hai lưu ý trước khi bắt đầu

1. **Không dùng báo giá có sẵn trong seed.** Toàn bộ báo giá seed có hạn hiệu lực đến 31/12/2025, nên khi bạn truy vấn hoặc đổi trạng thái, hệ thống sẽ tự chuyển chúng sang `Expired`. Hãy **tạo báo giá mới** như bên dưới.
2. **Ngày tháng tính theo giờ của container (thường là UTC).** Một số rule so sánh với "hôm nay" ở phía server, ví dụ ngày nhận hàng không được ở tương lai. Nếu bạn ở UTC+7 và đang trong khoảng 00:00–07:00, ngày trên máy bạn đã sang ngày mới so với server; hãy dùng ngày UTC.

---

## 2. Đăng nhập Swagger và dùng JWT

**Bước 1.** Mở `POST /api/auth/login` → **Try it out**, nhập:

```json
{
  "email": "buyer01@erp.vn",
  "password": "Admin@123456"
}
```

**Bước 2.** Response `200` có dạng (rút gọn):

```json
{
  "success": true,
  "data": {
    "accessToken": "eyJhbGciOi...",
    "refreshToken": "...",
    "expiredAt": "...",
    "user": { "id": 3, "fullName": "Lê Thị Hương", "email": "buyer01@erp.vn", "role": "Buyer" }
  }
}
```

**Bước 3.** Copy giá trị `data.accessToken`. Bấm nút **Authorize** ở góc trên bên phải trang Swagger, dán token (không cần gõ chữ `Bearer`), bấm **Authorize** rồi **Close**.

**Bước 4.** Kiểm tra bằng `GET /api/auth/me`: kết quả mong đợi `200`, trả về đúng user và role vừa đăng nhập.

**Đổi sang tài khoản khác:** bấm **Authorize → Logout**, gọi lại `login` bằng tài khoản mới, dán token mới. Trong luồng bên dưới, mỗi bước ghi rõ cần dùng tài khoản nào.

**Về mã lỗi:**
- `401`: chưa Authorize hoặc token hết hạn (mặc định 30 phút) → đăng nhập lại.
- `403`: đã đăng nhập nhưng role không được phép thực hiện thao tác đó.
- Lỗi nghiệp vụ và validation trả về JSON có `success: false`, `message` và `errorCode`; dùng `errorCode` để đối chiếu với các bảng bên dưới. Riêng `401` và `403` do cơ chế phân quyền của ASP.NET trả về thường không có body.

---

## 3. Smoke test

Với bất kỳ tài khoản nào đã đăng nhập, gọi thử:

| Request | Kết quả mong đợi |
|---|---|
| `GET /api/suppliers` | `200`, danh sách nhà cung cấp (seed gồm 10 nhà cung cấp) |
| `GET /api/materials` | `200`, danh sách vật tư có phân trang (seed gồm 20 vật tư) |
| `GET /api/material-categories` | `200`, 5 nhóm vật tư |
| `GET /api/purchase-orders` | `200`, danh sách PO (seed gồm 6 PO ở các trạng thái khác nhau) |

Dữ liệu dùng cho các kịch bản bên dưới (từ seed):

| Đối tượng | ID | Thông tin |
|---|---|---|
| Nhà cung cấp | `1` | Công ty TNHH Nguyên liệu Miền Nam: VND, đang hoạt động |
| Vật tư | `1` | Vải canvas 600D, đơn vị mét, tồn kho ban đầu **750**, mức tối thiểu 500 |
| Vật tư | `2` | Vải lưới thoáng khí, đơn vị mét, tồn kho ban đầu **120**, mức tối thiểu 300 |

---

## 4. Kịch bản A: luồng đầy đủ

Mục tiêu: đi hết **Quotation → PO → Approval → GRN → QC → Update Stock** với 100 mét vải canvas.

```mermaid
flowchart LR
    A["1-4. Báo giá<br/>Draft → Sent → QuoteReceived → Approved"] --> B["5. Convert<br/>PO Draft"]
    B --> C["6-8. PO<br/>Submitted → Approved → Ordered"]
    C --> D["9. GRN<br/>Pending"]
    D --> E["10. QC<br/>QCPassed"]
    E --> F["11. Cập nhật kho<br/>StockUpdated"]
    F --> G["12-13. Kiểm tra và đóng PO<br/>FullyReceived → Closed"]
```

### Bước 1. Tạo báo giá

**Tài khoản:** `buyer01@erp.vn` · **Request:** `POST /api/quotations`

```json
{
  "supplierId": 1,
  "validUntilDate": "2030-12-31",
  "notes": "Test luồng end-to-end",
  "items": [
    {
      "materialId": 1,
      "requestedQty": 100,
      "unitPrice": 45000,
      "currency": "VND",
      "deliveryDays": 5
    }
  ]
}
```

**Mong đợi:** `201 Created`; `status` là `Draft`; `quotationNumber` theo dạng `RFQ-yyyy-MM-NNNNNN`. Ghi lại `id` của báo giá (gọi là `{quotationId}`).

> Cần nhập `unitPrice` và `deliveryDays` ngay lúc tạo, vì bước convert sau này yêu cầu mọi dòng đều có đơn giá và số ngày giao lớn hơn 0.

### Bước 2. Gửi báo giá cho nhà cung cấp

**Tài khoản:** `buyer01@erp.vn` · **Request:** `PUT /api/quotations/{quotationId}/status`

```json
{ "status": "Sent" }
```

**Mong đợi:** `200`; `status` là `Sent`.

### Bước 3. Ghi nhận đã nhận báo giá

**Tài khoản:** `buyer01@erp.vn` · **Request:** `PUT /api/quotations/{quotationId}/status`

```json
{ "status": "QuoteReceived" }
```

**Mong đợi:** `200`; `status` là `QuoteReceived`.

**Thử thêm (kiểm tra phân quyền nghiệp vụ):** vẫn bằng `buyer01`, gửi `{ "status": "Approved" }`.
**Mong đợi:** `403`, `errorCode` = `FORBIDDEN_STATUS_TRANSITION`. Buyer gọi được endpoint nhưng nghiệp vụ chỉ cho PurchaseManager/Admin duyệt báo giá.

### Bước 4. Duyệt báo giá

**Đăng nhập lại bằng:** `purchase.mgr@erp.vn` · **Request:** `PUT /api/quotations/{quotationId}/status`

```json
{ "status": "Approved" }
```

**Mong đợi:** `200`; `status` là `Approved`.

### Bước 5. Convert báo giá thành Purchase Order

**Tài khoản:** `purchase.mgr@erp.vn` · **Request:** `POST /api/quotations/{quotationId}/convert-to-purchase-order` (không có body)

**Mong đợi:** `200`, response dạng `{ "purchaseOrderId": 7 }`. Ghi lại giá trị này (gọi là `{poId}`).

Kiểm tra thêm:
- `GET /api/quotations/{quotationId}` → `status` là `Converted`.
- `GET /api/purchase-orders/{poId}` → `status` là `Draft`, `currency` là `VND`, `totalAmount` = `4500000` (100 × 45.000), `quotationId` khớp báo giá. `expectedDeliveryDate` = ngày hôm nay + 5 ngày (số ngày giao lớn nhất của báo giá). Ghi lại `items[0].id` (gọi là `{poItemId}`).

**Thử thêm:**
- Với PO đang `Draft`, gửi `PUT /api/purchase-orders/{poId}/status` với `{ "newStatus": "Approved" }` → `400`, `errorCode` = `INVALID_STATUS_TRANSITION` (không được nhảy cóc trạng thái).
- Tạo GRN cho PO đang `Draft` (body như Bước 9) → `400`, `errorCode` = `INVALID_PO_STATUS_FOR_GRN`.

### Bước 6. Submit PO

**Đăng nhập lại bằng:** `buyer01@erp.vn` · **Request:** `PUT /api/purchase-orders/{poId}/status`

```json
{ "newStatus": "Submitted" }
```

**Mong đợi:** `200`, `{ "message": "Purchase Order status updated successfully." }`.

### Bước 7. Duyệt PO

**Tài khoản:** `purchase.mgr@erp.vn`

1. `GET /api/purchase-orders/pending-approval` → danh sách có PO vừa submit.
2. `PUT /api/purchase-orders/{poId}/status`:

```json
{ "newStatus": "Approved" }
```

**Mong đợi:** `200`. Nếu muốn thử nhánh từ chối, thay vì duyệt hãy gửi `{ "newStatus": "Draft", "returnReason": "Cần bổ sung báo giá đối chiếu" }` → `200` và PO trở về `Draft`. Nếu `returnReason` ngắn hơn 10 ký tự → `400`, `errorCode` = `INVALID_RETURN_REASON`.

### Bước 8. Đánh dấu đã đặt hàng

**Tài khoản:** `buyer01@erp.vn` · **Request:** `PUT /api/purchase-orders/{poId}/status`

```json
{ "newStatus": "Ordered" }
```

**Mong đợi:** `200`. Từ đây PO đủ điều kiện để nhận hàng.

### Bước 9. Tạo phiếu nhận hàng (GRN)

**Đăng nhập lại bằng:** `warehouse01@erp.vn` · **Request:** `POST /api/goods-receipts`

**Thử trước (nhận vượt số lượng):**

```json
{
  "purchaseOrderId": 7,
  "receiptDate": "YYYY-MM-DD",
  "deliveryNote": "DN-TEST-001",
  "items": [ { "purchaseOrderItemId": 12, "receivedQty": 101 } ]
}
```

**Mong đợi:** `400`, `errorCode` = `GRN_EXCEEDS_REMAINING_QTY`, thông báo nêu số lượng còn lại là 100.

**Sau đó gửi đúng:**

```json
{
  "purchaseOrderId": 7,
  "receiptDate": "YYYY-MM-DD",
  "deliveryNote": "DN-TEST-001",
  "notes": "Nhận đủ 100 mét",
  "items": [ { "purchaseOrderItemId": 12, "receivedQty": 100 } ]
}
```

Thay `purchaseOrderId` bằng `{poId}`, `purchaseOrderItemId` bằng `{poItemId}`, và `receiptDate` bằng **ngày hôm nay** (định dạng `YYYY-MM-DD`, theo giờ UTC). Với PO tạo từ bước convert, ngày đặt hàng chính là hôm nay nên ngày nhận hàng cũng phải là hôm nay; nếu gặp `INVALID_GRN_RECEIPT_DATE`, hãy kiểm tra lại ngày theo UTC.

**Mong đợi:** `201`, response dạng `{ "goodsReceiptId": 4 }`. Ghi lại giá trị này (gọi là `{grnId}`).

Kiểm tra thêm:
- `GET /api/goods-receipts/{grnId}` → `status` là `Pending`, `isOnTime` là `true`, mỗi dòng có `qcResult` là `null`. Ghi lại `items[0].id` (gọi là `{grnItemId}`).
- `GET /api/goods-receipts/pending-qc` → có phiếu vừa tạo.

**Thử thêm:** gọi `PUT /api/goods-receipts/{grnId}/update-stock` ngay lúc này (chưa QC) → `409`, `errorCode` = `GRN_INVALID_STATUS_FOR_STOCK_UPDATE`. Tồn kho không thể tăng khi chưa qua QC.

### Bước 10. Nhập kết quả QC

**Tài khoản:** `warehouse01@erp.vn` · **Request:** `PUT /api/goods-receipts/{grnId}/qc`

```json
{
  "items": [
    {
      "goodsReceiptItemId": 5,
      "sampleQty": 100,
      "passedQty": 100,
      "failedQty": 0,
      "result": "Pass"
    }
  ]
}
```

Thay `goodsReceiptItemId` bằng `{grnItemId}`.

**Mong đợi:** `204 No Content`. Kiểm tra lại `GET /api/goods-receipts/{grnId}`: `status` là `QCPassed`, `items[0].qcResult` đã có dữ liệu.

> Ví dụ này kiểm 100% lô hàng (`sampleQty` = `receivedQty`) và không có hàng lỗi. Khi cập nhật tồn kho, hệ thống cộng `receivedQty - failedQty`.

**Một số rule có thể thử với phiếu chưa QC:** `passedQty + failedQty` khác `sampleQty` → `400` `QC_SAMPLE_QTY_MISMATCH`; `failedQty` > 0 mà thiếu `failureReason` → `400` `QC_FAILURE_REASON_REQUIRED`; `result` ngoài `Pass`/`Fail`/`ConditionalPass` → `400` `QC_INVALID_RESULT`.

### Bước 11. Cập nhật tồn kho

**Tài khoản:** `warehouse01@erp.vn` · **Request:** `PUT /api/goods-receipts/{grnId}/update-stock` (không có body)

**Mong đợi:** `204 No Content`.

### Bước 12. Kiểm tra kết quả

| Request | Mong đợi (với DB mới khởi tạo) |
|---|---|
| `GET /api/materials/1` | `currentStock` = **850** (750 + 100); `isLowStock` = `false` |
| `GET /api/goods-receipts/{grnId}` | `status` = `StockUpdated` |
| `GET /api/purchase-orders/{poId}` | `status` = `FullyReceived`; `items[0].receivedQty` = 100 |
| `GET /api/purchase-orders/{poId}/deliverystatus` | `overallProgressPct` = 100; `isOverdue` = `false`; `items[0].remainingQty` = 0 |

Gọi lại `PUT /api/goods-receipts/{grnId}/update-stock` lần nữa → `409` (phiếu đã `StockUpdated`, không thể cộng kho hai lần).

### Bước 13. Đóng PO

**Tài khoản:** `purchase.mgr@erp.vn` · **Request:** `PUT /api/purchase-orders/{poId}/status`

```json
{ "newStatus": "Closed" }
```

**Mong đợi:** `200`; PO có `status` = `Closed`. Chỉ PO đã `FullyReceived` mới đóng được.

---

## 5. Kịch bản B: nhận hàng từng phần và QC không đạt

Mục tiêu: xem hệ thống xử lý khi nhà cung cấp giao thiếu và có lô bị loại. Dùng vật tư `2` (Vải lưới, tồn ban đầu 120) và tạo PO trực tiếp, không qua báo giá.

**B1. Tạo PO** · `buyer01@erp.vn` · `POST /api/purchase-orders`

```json
{
  "supplierId": 1,
  "orderDate": "YYYY-MM-DD",
  "expectedDeliveryDate": "YYYY-MM-DD",
  "currency": "VND",
  "exchangeRate": 1,
  "notes": "Kịch bản nhận hàng từng phần",
  "items": [ { "materialId": 2, "quantity": 100, "unitPrice": 38000 } ]
}
```

Dùng `orderDate` là hôm nay và `expectedDeliveryDate` sau đó vài ngày (phải sau `orderDate`). **Mong đợi:** `201` với `purchaseOrderId`; PO ở trạng thái `Draft`.

**B2. Đưa PO tới trạng thái `Ordered`:** `buyer01` gửi `{ "newStatus": "Submitted" }` → `purchase.mgr` gửi `{ "newStatus": "Approved" }` → `buyer01` gửi `{ "newStatus": "Ordered" }` (đều qua `PUT /api/purchase-orders/{id}/status`).

**B3. Nhận đợt 1 (60 mét)** · `warehouse01` · `POST /api/goods-receipts` với `receivedQty: 60`. Sau đó QC đạt 60/60 (`sampleQty` 60, `passedQty` 60, `failedQty` 0, `result` `Pass`) và `update-stock`.

**Mong đợi:**
- `GET /api/materials/2` → `currentStock` = **180** (120 + 60).
- PO chuyển sang `PartialReceived` (chưa đủ hàng).

**B4. Nhận đợt 2 (40 mét còn lại)** · `POST /api/goods-receipts` với `receivedQty: 40`, rồi QC không đạt:

```json
{
  "items": [
    {
      "goodsReceiptItemId": 7,
      "sampleQty": 40,
      "passedQty": 0,
      "failedQty": 40,
      "failureReason": "Vải bị lỗi màu, không đạt tiêu chuẩn",
      "result": "Fail"
    }
  ]
}
```

Thay `goodsReceiptItemId` bằng `items[0].id` thật của phiếu đợt 2 (lấy từ `GET /api/goods-receipts/{id}`).

**Mong đợi:**
- QC trả `204`; phiếu có `status` = `QCFailed`.
- `PUT /api/goods-receipts/{id}/update-stock` cho phiếu này → `409` `GRN_INVALID_STATUS_FOR_STOCK_UPDATE`.
- `GET /api/materials/2` → `currentStock` vẫn **180** (hàng lỗi không vào kho).
- `GET /api/purchase-orders/{id}/deliverystatus` → trong `items[0]`: `receivedQty` = 60, `rejectedQty` = 40, `remainingQty` = 40, `progressPct` = 60.
- PO vẫn là `PartialReceived`; số lượng của phiếu `QCFailed` không còn bị giữ chỗ, nên có thể tạo thêm GRN mới cho 40 mét còn thiếu.

---

## 6. Kiểm tra phân quyền

| Tài khoản | Thao tác | Mong đợi |
|---|---|---|
| `admin@erp.vn` | `PUT /api/goods-receipts/{id}/qc` hoặc `/update-stock` | `403`: chỉ role Warehouse được QC và cập nhật kho |
| `viewer@erp.vn` | `POST /api/goods-receipts` | `403` |
| `viewer@erp.vn` | `GET /api/quotations` | `403`: Viewer không xem được báo giá |
| `viewer@erp.vn` | `GET /api/purchase-orders` | `200`: Viewer được đọc PO |
| `buyer01@erp.vn` | `POST /api/quotations/{id}/convert-to-purchase-order` (báo giá đã `Approved`) | `403`, `errorCode` = `FORBIDDEN_CONVERT_QUOTATION` |
| `buyer01@erp.vn` | `PUT /api/purchase-orders/{id}/cancel` | `403`: chỉ PurchaseManager/Admin được hủy PO |
| `viewer@erp.vn` | `DELETE /api/suppliers/9/materials/9` | `403`: chỉ PurchaseManager/Admin được xóa vật tư nhà cung cấp |

---

## 7. (Tùy chọn) KPI nhà cung cấp

Sau khi hoàn tất Kịch bản A, đăng nhập `purchase.mgr@erp.vn` và gọi:

`POST /api/supplier-kpis/calculate?yearMonth=YYYY-MM` (tháng hiện tại, ví dụ `2026-12`)

**Mong đợi:** `200`; trong `data` có dòng của nhà cung cấp `1` với `hasData` = `true` và `totalOrders` ≥ 1. Nếu đây là PO hoàn tất duy nhất của nhà cung cấp này trong tháng, các chỉ số giao đúng hạn, tỷ lệ QC đạt và độ chính xác số lượng đều là 100, và `score` = 100 (công thức: 40% đúng hạn + 35% QC đạt + 25% chính xác số lượng). Nhà cung cấp không có đơn hoàn tất trong tháng sẽ có `hasData` = `false`.

Cũng có thể thử `GET /api/reports/low-stock` (vật tư dưới mức tồn tối thiểu) và `GET /api/reports/pending-deliveries` (PO đang chờ giao).

---

## 8. Xử lý sự cố

| Hiện tượng | Cách xử lý |
|---|---|
| Không mở được `http://localhost:8080/swagger` | Chạy `docker compose ps` và `docker compose logs api`; kiểm tra cổng 8080 có bị chiếm không |
| `db-init` báo lỗi hoặc API không khởi động | Xem `docker compose logs db-init`. SQL Server cần khoảng 2 GB RAM trống |
| Đổi `MSSQL_SA_PASSWORD` rồi API không kết nối được DB | Mật khẩu chỉ áp dụng khi tạo volume lần đầu → `docker compose down -v` rồi chạy lại |
| `db-init` báo database tồn tại nhưng thiếu marker khởi tạo | Script cố ý dừng để không xóa dữ liệu → `docker compose down -v` rồi chạy lại |
| `401` ở mọi request | Chưa Authorize hoặc token hết hạn (30 phút) → đăng nhập lại |
| `INVALID_GRN_RECEIPT_DATE` | Ngày nhận hàng phải nằm trong khoảng từ ngày đặt hàng của PO đến hôm nay (theo giờ UTC của server) |
| `QUOTATION_EXPIRED` | Báo giá đã quá `validUntilDate`; tạo báo giá mới với ngày hiệu lực ở tương lai |

---

## 9. Kiểm thử các sửa lỗi nghiệp vụ

### 9.1. Xóa vật tư nhà cung cấp cần quyền PurchaseManager

Supplier `9` có liên kết với material `9` trong database seed, chưa được dùng trong PO/báo giá seed.

1. Đăng nhập Swagger bằng `viewer@erp.vn`, gọi `DELETE /api/suppliers/9/materials/9`.
2. Mong đợi `403` do policy `RequirePurchaseManager`.
3. Đăng nhập bằng `purchase.mgr@erp.vn`, gọi lại cùng request.
4. Mong đợi `204 No Content`.

Nếu đã xóa liên kết khi chạy thử trước đó, tạo lại bằng `POST /api/suppliers/9/materials` với body `{ "materialId": 9, "unitPrice": 18000, "currency": "VND", "leadTimeDays": 5 }`, rồi lặp lại bước kiểm tra quyền. Nếu liên kết đang được dùng bởi báo giá hoặc PO, service sẽ trả `409` `SUPPLIER_MATERIAL_IN_USE`; hãy chọn một liên kết seed chưa được dùng.

### 9.2. Không tạo PO cho supplier Blacklisted

Đăng nhập bằng `buyer01@erp.vn`, gọi `POST /api/purchase-orders`:

```json
{
  "supplierId": 10,
  "orderDate": "YYYY-MM-DD",
  "expectedDeliveryDate": "YYYY-MM-DD",
  "currency": "VND",
  "exchangeRate": 1,
  "items": [
    { "materialId": 1, "quantity": 10, "unitPrice": 45000 }
  ]
}
```

Điền `orderDate` là hôm nay và `expectedDeliveryDate` là ngày sau đó. Supplier `10` trong seed có trạng thái `Blacklisted`. Mong đợi `409`, `errorCode` = `SUPPLIER_BLACKLISTED`, không tạo PO.

### 9.3. Cộng hàng nhận trừ lượng lỗi, không trừ theo mẫu đạt

Tạo PO thử cho supplier `1`, quantity `100` của material `1`, đưa PO qua `Submitted` → `Approved` → `Ordered` như các bước 1–8 của Kịch bản A. Ghi lại `{poId}` và `{poItemId}`.

1. Đăng nhập `warehouse01@erp.vn`, tạo GRN cho `{poId}` với `{poItemId}` và `receivedQty: 100`.
2. Lấy `{grnId}` và `{grnItemId}` từ response/`GET /api/goods-receipts/{grnId}`.
3. Gửi `PUT /api/goods-receipts/{grnId}/qc` với body:

```json
{
  "acceptConditionalPass": true,
  "items": [
    {
      "goodsReceiptItemId": 1,
      "sampleQty": 10,
      "passedQty": 8,
      "failedQty": 2,
      "failureReason": "Hai mẫu bị lỗi",
      "result": "ConditionalPass"
    }
  ]
}
```

Thay `goodsReceiptItemId` bằng `{grnItemId}`. Mong đợi QC trả `204` và GRN chuyển `QCPassed`.

4. Gọi `PUT /api/goods-receipts/{grnId}/update-stock`.
5. Kiểm tra `GET /api/purchase-orders/{poId}`: `items[0].receivedQty` tăng `98`. `GET /api/materials/1` cũng cho thấy `currentStock` tăng `98`. Số lượng mẫu đạt là `8`, nhưng lượng được nhập là `ReceivedQty - FailedQty` = `100 - 2`.

### 9.4. PO có GRN đang xử lý không thể bị hủy

Tạo PO thử, chuyển đến `Ordered`, rồi tạo GRN `Pending` cho PO đó. Đăng nhập `purchase.mgr@erp.vn`, gọi `PUT /api/purchase-orders/{poId}/cancel`:

```json
{ "cancelReason": "Kiểm tra chặn PO còn phiếu nhận" }
```

Mong đợi `409`, `errorCode` = `PO_HAS_ACTIVE_GOODS_RECEIPT`; trạng thái PO vẫn là `Ordered`. Với PO `Ordered`/`PartialReceived`, QC và cập nhật tồn kho vẫn chạy được theo luồng Kịch bản A/B. Một PO `Cancelled` kèm GRN `Pending`, `QCInProgress` hoặc `QCPassed` là trạng thái không thể tạo qua API sau bản sửa này; muốn kiểm tra hai guard từ chối QC/cập nhật kho trên dữ liệu lịch sử không nhất quán cần một fixture database riêng.

### 9.5. Gửi đồng thời hai yêu cầu tạo GRN

Rowversion được cấu hình cho `Materials`, `PurchaseOrders`, `PurchaseOrderItems` và `GoodsReceipts`. Tạo PO mới ở trạng thái `Ordered` với material `1`, quantity ít nhất `30`; ghi `{poId}` và `{poItemId}`. Đăng nhập Swagger bằng Warehouse và lấy JWT ở **Authorize**. Mở PowerShell ở máy chạy Docker, thay token và IDs trong script sau. Hai job phát request cùng lúc tới `POST /api/goods-receipts`:

```powershell
$apiUrl = "http://localhost:8080/api/goods-receipts"
$token = "<access-token>"
$poId = 123
$poItemId = 456
$receiptDate = (Get-Date).ToUniversalTime().ToString("yyyy-MM-dd")

$bodies = @(
    @{ purchaseOrderId = $poId; receiptDate = $receiptDate; items = @(@{ purchaseOrderItemId = $poItemId; receivedQty = 10 }) },
    @{ purchaseOrderId = $poId; receiptDate = $receiptDate; items = @(@{ purchaseOrderItemId = $poItemId; receivedQty = 11 }) }
) | ForEach-Object { $_ | ConvertTo-Json -Depth 5 -Compress }

$jobs = foreach ($body in $bodies) {
    Start-Job -ArgumentList $apiUrl, $token, $body -ScriptBlock {
        param($url, $accessToken, $requestBody)
        try {
            $response = Invoke-WebRequest -Uri $url -Method Post `
                -Headers @{ Authorization = "Bearer $accessToken" } `
                -ContentType "application/json" -Body $requestBody
            [pscustomobject]@{ StatusCode = [int]$response.StatusCode; Body = $response.Content }
        }
        catch {
            $response = $_.Exception.Response
            if ($null -eq $response) {
                [pscustomobject]@{ StatusCode = 0; Body = $_.Exception.Message }
            }
            else {
                $reader = [System.IO.StreamReader]::new($response.GetResponseStream())
                [pscustomobject]@{ StatusCode = [int]$response.StatusCode; Body = $reader.ReadToEnd() }
                $reader.Dispose()
            }
        }
    }
}

$jobs | Wait-Job | Receive-Job
$jobs | Remove-Job
```

Mong đợi một request trả `201` và request bị xung đột trả `409`. Nếu PO rowversion bị dùng trước, `errorCode` là `CONCURRENCY_CONFLICT`; nếu hai request cùng sinh GRNNumber và SQL Server phát hiện unique trước, `errorCode` là `UNIQUE_CONSTRAINT_VIOLATION`. Cả hai trường hợp đều trả 409. Nếu cả hai trả `201`, hai lần chạy chưa đọc cùng rowversion; dùng PO thử mới và chạy lại.
