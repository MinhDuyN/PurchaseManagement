-- ============================================================
-- PURCHASE MANAGEMENT SYSTEM
-- Full Schema + Seed Data
-- .NET 8 Backend Personal Project - Nguyen Minh Duy 2025
-- Database: PurchaseManagement
-- SQL Server 2019+
-- ============================================================

-- Bắt buộc cho filtered index (sqlcmd mặc định tắt).
SET QUOTED_IDENTIFIER ON;
GO

USE master;
GO

IF DB_ID(N'PurchaseManagement') IS NOT NULL
BEGIN
    ALTER DATABASE PurchaseManagement SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE PurchaseManagement;
END
GO

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'PurchaseManagement')
    CREATE DATABASE PurchaseManagement;
GO

USE PurchaseManagement;
GO

-- ============================================================
-- DROP TABLES (reverse FK order for clean re-run)
-- ============================================================
IF OBJECT_ID('Payments',           'U') IS NOT NULL DROP TABLE Payments;
IF OBJECT_ID('InvoiceItems',       'U') IS NOT NULL DROP TABLE InvoiceItems;
IF OBJECT_ID('Invoices',           'U') IS NOT NULL DROP TABLE Invoices;
IF OBJECT_ID('SupplierKPIs',       'U') IS NOT NULL DROP TABLE SupplierKPIs;
IF OBJECT_ID('QCResults',          'U') IS NOT NULL DROP TABLE QCResults;
IF OBJECT_ID('GoodsReceiptItems',  'U') IS NOT NULL DROP TABLE GoodsReceiptItems;
IF OBJECT_ID('GoodsReceipts',      'U') IS NOT NULL DROP TABLE GoodsReceipts;
IF OBJECT_ID('PurchaseOrderItems', 'U') IS NOT NULL DROP TABLE PurchaseOrderItems;
IF OBJECT_ID('PurchaseOrders',     'U') IS NOT NULL DROP TABLE PurchaseOrders;
IF OBJECT_ID('QuotationItems',     'U') IS NOT NULL DROP TABLE QuotationItems;
IF OBJECT_ID('Quotations',         'U') IS NOT NULL DROP TABLE Quotations;
IF OBJECT_ID('SupplierMaterials',  'U') IS NOT NULL DROP TABLE SupplierMaterials;
IF OBJECT_ID('SupplierContacts',   'U') IS NOT NULL DROP TABLE SupplierContacts;
IF OBJECT_ID('Materials',          'U') IS NOT NULL DROP TABLE Materials;
IF OBJECT_ID('MaterialCategories', 'U') IS NOT NULL DROP TABLE MaterialCategories;
IF OBJECT_ID('Suppliers',          'U') IS NOT NULL DROP TABLE Suppliers;
IF OBJECT_ID('RefreshTokens',      'U') IS NOT NULL DROP TABLE RefreshTokens;
IF OBJECT_ID('Users',              'U') IS NOT NULL DROP TABLE Users;
IF OBJECT_ID('Roles',              'U') IS NOT NULL DROP TABLE Roles;
GO

-- ============================================================
-- 1. ROLES
-- ============================================================
CREATE TABLE Roles (
    Id          INT           IDENTITY(1,1) PRIMARY KEY,
    Name        NVARCHAR(50)  NOT NULL UNIQUE,
    Description NVARCHAR(200) NULL,
    CreatedDate DATETIME2     NOT NULL DEFAULT GETUTCDATE()
);

-- ============================================================
-- 2. USERS
-- ============================================================
CREATE TABLE Users (
    Id           INT           IDENTITY(1,1) PRIMARY KEY,
    FullName     NVARCHAR(100) NOT NULL,
    Email        NVARCHAR(150) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(255) NOT NULL,
    RoleId       INT           NOT NULL,
    IsActive     BIT           NOT NULL DEFAULT 1,
    CreatedDate  DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    UpdatedDate  DATETIME2     NULL,
    CONSTRAINT FK_Users_Roles FOREIGN KEY (RoleId) REFERENCES Roles(Id)
);

-- ============================================================
-- 3. REFRESH TOKENS
-- ============================================================
CREATE TABLE RefreshTokens (
    Id          INT           IDENTITY(1,1) PRIMARY KEY,
    UserId      INT           NOT NULL,
    TokenHash   NVARCHAR(500) NOT NULL,
    ExpiresAt   DATETIME2     NOT NULL,
    IsRevoked   BIT           NOT NULL DEFAULT 0,
    CreatedDate DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT FK_RefreshTokens_Users FOREIGN KEY (UserId) REFERENCES Users(Id)
);

-- ============================================================
-- 4. SUPPLIERS
-- ============================================================
CREATE TABLE Suppliers (
    Id              INT            IDENTITY(1,1) PRIMARY KEY,
    Code            NVARCHAR(20)   NOT NULL UNIQUE,
    Name            NVARCHAR(200)  NOT NULL,
    TaxCode         NVARCHAR(20)   NULL UNIQUE,
    Country         NVARCHAR(100)  NOT NULL DEFAULT N'Vietnam',
    Currency        NVARCHAR(10)   NOT NULL DEFAULT 'VND',
    PaymentTermDays INT            NOT NULL DEFAULT 30,
    LeadTimeDays    INT            NOT NULL DEFAULT 7,
    Status          NVARCHAR(20)   NOT NULL DEFAULT 'Active',
    Rating          DECIMAL(3,1)   NULL CHECK (Rating >= 0 AND Rating <= 5),
    Notes           NVARCHAR(500)  NULL,
    IsActive        BIT            NOT NULL DEFAULT 1,
    CreatedDate     DATETIME2      NOT NULL DEFAULT GETUTCDATE(),
    UpdatedDate     DATETIME2      NULL,
    CONSTRAINT CK_Suppliers_Status   CHECK (Status IN ('Active','Inactive','Blacklisted')),
    CONSTRAINT CK_Suppliers_Currency CHECK (Currency IN ('VND','USD','EUR','CNY'))
);

-- ============================================================
-- 5. SUPPLIER CONTACTS
-- ============================================================
CREATE TABLE SupplierContacts (
    Id           INT           IDENTITY(1,1) PRIMARY KEY,
    SupplierId   INT           NOT NULL,
    ContactName  NVARCHAR(100) NOT NULL,
    Position     NVARCHAR(100) NULL,
    Email        NVARCHAR(150) NULL,
    Phone        NVARCHAR(20)  NULL,
    IsPrimary    BIT           NOT NULL DEFAULT 0,
    CreatedDate  DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT FK_SupplierContacts_Suppliers FOREIGN KEY (SupplierId) REFERENCES Suppliers(Id)
);

-- ============================================================
-- 6. MATERIAL CATEGORIES
-- ============================================================
CREATE TABLE MaterialCategories (
    Id          INT           IDENTITY(1,1) PRIMARY KEY,
    Code        NVARCHAR(20)  NOT NULL UNIQUE,
    Name        NVARCHAR(100) NOT NULL,
    Description NVARCHAR(300) NULL,
    IsActive    BIT           NOT NULL DEFAULT 1,
    CreatedDate DATETIME2     NOT NULL DEFAULT GETUTCDATE()
);

-- ============================================================
-- 7. MATERIALS
-- ============================================================
CREATE TABLE Materials (
    Id           INT            IDENTITY(1,1) PRIMARY KEY,
    Code         NVARCHAR(30)   NOT NULL UNIQUE,
    Name         NVARCHAR(200)  NOT NULL,
    CategoryId   INT            NOT NULL,
    Unit         NVARCHAR(20)   NOT NULL,
    Description  NVARCHAR(500)  NULL,
    MinStockQty  DECIMAL(12,2)  NOT NULL DEFAULT 0 CHECK (MinStockQty >= 0),
    CurrentStock DECIMAL(12,2)  NOT NULL DEFAULT 0 CHECK (CurrentStock >= 0),
    IsActive     BIT            NOT NULL DEFAULT 1,
    CreatedDate  DATETIME2      NOT NULL DEFAULT GETUTCDATE(),
    UpdatedDate  DATETIME2      NULL,
    RowVersion   ROWVERSION     NOT NULL,
    CONSTRAINT FK_Materials_Categories FOREIGN KEY (CategoryId) REFERENCES MaterialCategories(Id)
);

-- ============================================================
-- 8. SUPPLIER MATERIALS (many-to-many)
-- ============================================================
CREATE TABLE SupplierMaterials (
    Id            INT           IDENTITY(1,1) PRIMARY KEY,
    SupplierId    INT           NOT NULL,
    MaterialId    INT           NOT NULL,
    UnitPrice     DECIMAL(18,4) NULL,
    Currency      NVARCHAR(10)  NULL DEFAULT 'VND',
    LeadTimeDays  INT           NULL,
    Notes         NVARCHAR(300) NULL,
    CreatedDate   DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT FK_SupplierMaterials_Suppliers FOREIGN KEY (SupplierId) REFERENCES Suppliers(Id),
    CONSTRAINT FK_SupplierMaterials_Materials FOREIGN KEY (MaterialId) REFERENCES Materials(Id),
    CONSTRAINT UQ_SupplierMaterials UNIQUE (SupplierId, MaterialId)
);

-- ============================================================
-- 9. QUOTATIONS (RFQ)
-- ============================================================
CREATE TABLE Quotations (
    Id              INT            IDENTITY(1,1) PRIMARY KEY,
    QuotationNumber NVARCHAR(30)   NOT NULL UNIQUE,
    SupplierId      INT            NOT NULL,
    CreatedByUserId INT            NOT NULL,
    Status          NVARCHAR(30)   NOT NULL DEFAULT 'Draft',
    ValidUntilDate  DATE           NOT NULL,
    Notes           NVARCHAR(500)  NULL,
    CreatedDate     DATETIME2      NOT NULL DEFAULT GETUTCDATE(),
    UpdatedDate     DATETIME2      NULL,
    RowVersion      ROWVERSION     NOT NULL,
    CONSTRAINT FK_Quotations_Suppliers FOREIGN KEY (SupplierId) REFERENCES Suppliers(Id),
    CONSTRAINT FK_Quotations_Users     FOREIGN KEY (CreatedByUserId) REFERENCES Users(Id),
    CONSTRAINT CK_Quotations_Status    CHECK (Status IN ('Draft','Sent','QuoteReceived','Approved','Converted','Rejected','Expired'))
);

-- ============================================================
-- 10. QUOTATION ITEMS
-- ============================================================
CREATE TABLE QuotationItems (
    Id             INT           IDENTITY(1,1) PRIMARY KEY,
    QuotationId    INT           NOT NULL,
    MaterialId     INT           NOT NULL,
    RequestedQty   DECIMAL(12,2) NOT NULL CHECK (RequestedQty > 0),
    UnitPrice      DECIMAL(18,4) NULL CHECK (UnitPrice >= 0),
    Currency       NVARCHAR(10)  NOT NULL DEFAULT 'VND',
    DeliveryDays   INT           NULL,
    Notes          NVARCHAR(300) NULL,
    CONSTRAINT FK_QuotationItems_Quotations FOREIGN KEY (QuotationId) REFERENCES Quotations(Id),
    CONSTRAINT FK_QuotationItems_Materials  FOREIGN KEY (MaterialId)  REFERENCES Materials(Id)
);

-- ============================================================
-- 11. PURCHASE ORDERS
-- ============================================================
CREATE TABLE PurchaseOrders (
    Id                   INT            IDENTITY(1,1) PRIMARY KEY,
    PONumber             NVARCHAR(30)   NOT NULL UNIQUE,
    SupplierId           INT            NOT NULL,
    QuotationId          INT            NULL,
    CreatedByUserId      INT            NOT NULL,
    ApprovedByUserId     INT            NULL,
    Status               NVARCHAR(30)   NOT NULL DEFAULT 'Draft',
    OrderDate            DATE           NOT NULL,
    ExpectedDeliveryDate DATE           NOT NULL,
    ActualDeliveryDate   DATE           NULL,
    Currency             NVARCHAR(10)   NOT NULL DEFAULT 'VND',
    ExchangeRate         DECIMAL(12,4)  NOT NULL DEFAULT 1 CHECK (ExchangeRate > 0),
    TotalAmount          DECIMAL(18,2)  NOT NULL DEFAULT 0,
    TotalAmountVND       DECIMAL(18,2)  NOT NULL DEFAULT 0,
    CancelReason         NVARCHAR(500)  NULL,
    CancelledDate        DATETIME2      NULL,
    Notes                NVARCHAR(1000) NULL,
    CreatedDate          DATETIME2      NOT NULL DEFAULT GETUTCDATE(),
    UpdatedDate          DATETIME2      NULL,
    RowVersion            ROWVERSION     NOT NULL,
    CONSTRAINT FK_PO_Suppliers    FOREIGN KEY (SupplierId)       REFERENCES Suppliers(Id),
    CONSTRAINT FK_PO_Quotations   FOREIGN KEY (QuotationId)      REFERENCES Quotations(Id),
    CONSTRAINT FK_PO_CreatedBy    FOREIGN KEY (CreatedByUserId)  REFERENCES Users(Id),
    CONSTRAINT FK_PO_ApprovedBy   FOREIGN KEY (ApprovedByUserId) REFERENCES Users(Id),
    CONSTRAINT CK_PO_Status CHECK (Status IN ('Draft','Submitted','Approved','Ordered','PartialReceived','FullyReceived','Closed','Cancelled')),
    CONSTRAINT CK_PO_Dates  CHECK (ExpectedDeliveryDate > OrderDate),
    CONSTRAINT CK_PO_Currency CHECK (Currency IN ('VND','USD','EUR','CNY'))
);

-- Một báo giá chỉ được convert thành một PO.
CREATE UNIQUE INDEX UX_PO_QuotationId
    ON PurchaseOrders(QuotationId)
    WHERE QuotationId IS NOT NULL;

-- ============================================================
-- 12. PURCHASE ORDER ITEMS
-- ============================================================
CREATE TABLE PurchaseOrderItems (
    Id              INT           IDENTITY(1,1) PRIMARY KEY,
    PurchaseOrderId INT           NOT NULL,
    MaterialId      INT           NOT NULL,
    Quantity        DECIMAL(12,2) NOT NULL CHECK (Quantity > 0),
    UnitPrice       DECIMAL(18,4) NOT NULL CHECK (UnitPrice >= 0),
    TotalPrice      AS (CAST(Quantity * UnitPrice AS DECIMAL(18,2))),
    ReceivedQty     DECIMAL(12,2) NOT NULL DEFAULT 0,
    RejectedQty     DECIMAL(12,2) NOT NULL DEFAULT 0,
    Notes           NVARCHAR(500) NULL,
    RowVersion      ROWVERSION    NOT NULL,
    CONSTRAINT FK_POItems_PO        FOREIGN KEY (PurchaseOrderId) REFERENCES PurchaseOrders(Id),
    CONSTRAINT FK_POItems_Materials FOREIGN KEY (MaterialId)      REFERENCES Materials(Id)
);

-- ============================================================
-- 13. GOODS RECEIPTS (GRN)
-- ============================================================
CREATE TABLE GoodsReceipts (
    Id                INT           IDENTITY(1,1) PRIMARY KEY,
    GRNNumber         NVARCHAR(30)  NOT NULL UNIQUE,
    PurchaseOrderId   INT           NOT NULL,
    ReceivedByUserId  INT           NOT NULL,
    ReceiptDate       DATE          NOT NULL,
    DeliveryNote      NVARCHAR(100) NULL,
    Status            NVARCHAR(30)  NOT NULL DEFAULT 'Pending',
    IsOnTime          BIT           NULL,
    Notes             NVARCHAR(500) NULL,
    CreatedDate       DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    RowVersion        ROWVERSION    NOT NULL,
    CONSTRAINT FK_GRN_PO        FOREIGN KEY (PurchaseOrderId)  REFERENCES PurchaseOrders(Id),
    CONSTRAINT FK_GRN_Users     FOREIGN KEY (ReceivedByUserId) REFERENCES Users(Id),
    CONSTRAINT CK_GRN_Status    CHECK (Status IN ('Pending','QCInProgress','QCPassed','QCFailed','StockUpdated','Reversed'))
);

-- ============================================================
-- 14. GOODS RECEIPT ITEMS
-- ============================================================
CREATE TABLE GoodsReceiptItems (
    Id                INT           IDENTITY(1,1) PRIMARY KEY,
    GoodsReceiptId    INT           NOT NULL,
    PurchaseOrderItemId INT         NOT NULL,
    MaterialId        INT           NOT NULL,
    ReceivedQty       DECIMAL(12,2) NOT NULL CHECK (ReceivedQty > 0),
    Notes             NVARCHAR(300) NULL,
    CONSTRAINT FK_GRNItems_GRN     FOREIGN KEY (GoodsReceiptId)      REFERENCES GoodsReceipts(Id),
    CONSTRAINT FK_GRNItems_POItems FOREIGN KEY (PurchaseOrderItemId) REFERENCES PurchaseOrderItems(Id),
    CONSTRAINT FK_GRNItems_Mat     FOREIGN KEY (MaterialId)           REFERENCES Materials(Id)
);

-- ============================================================
-- 15. QC RESULTS
-- ============================================================
CREATE TABLE QCResults (
    Id                  INT           IDENTITY(1,1) PRIMARY KEY,
    GoodsReceiptItemId  INT           NOT NULL UNIQUE,
    InspectedByUserId   INT           NOT NULL,
    InspectedDate       DATE          NOT NULL,
    SampleQty           DECIMAL(12,2) NOT NULL CHECK (SampleQty > 0),
    PassedQty           DECIMAL(12,2) NOT NULL CHECK (PassedQty >= 0),
    FailedQty           DECIMAL(12,2) NOT NULL CHECK (FailedQty >= 0),
    AcceptedQty         DECIMAL(12,2) NOT NULL CHECK (AcceptedQty >= 0), -- lượng được phép nhập kho
    FailureReason       NVARCHAR(500) NULL,
    Result              NVARCHAR(20)  NOT NULL,
    Notes               NVARCHAR(500) NULL,
    CONSTRAINT FK_QC_GRNItems FOREIGN KEY (GoodsReceiptItemId) REFERENCES GoodsReceiptItems(Id),
    CONSTRAINT FK_QC_Users    FOREIGN KEY (InspectedByUserId)  REFERENCES Users(Id),
    CONSTRAINT CK_QC_Result   CHECK (Result IN ('Pass','Fail','ConditionalPass')),
    CONSTRAINT CK_QC_SampleSum CHECK (PassedQty + FailedQty = SampleQty)
);

-- ============================================================
-- 16. INVOICES
-- ============================================================
CREATE TABLE Invoices (
    Id              INT            IDENTITY(1,1) PRIMARY KEY,
    InvoiceNumber   NVARCHAR(50)   NOT NULL UNIQUE,
    SupplierId      INT            NOT NULL,
    PurchaseOrderId INT            NOT NULL,
    InvoiceDate     DATE           NOT NULL,
    DueDate         DATE           NOT NULL,
    TotalAmount     DECIMAL(18,2)  NOT NULL,
    Currency        NVARCHAR(10)   NOT NULL DEFAULT 'VND',
    Status          NVARCHAR(30)   NOT NULL DEFAULT 'Pending',
    Notes           NVARCHAR(500)  NULL,
    CreatedDate     DATETIME2      NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT FK_Invoices_Suppliers FOREIGN KEY (SupplierId)      REFERENCES Suppliers(Id),
    CONSTRAINT FK_Invoices_PO        FOREIGN KEY (PurchaseOrderId) REFERENCES PurchaseOrders(Id),
    CONSTRAINT CK_Invoices_Status    CHECK (Status IN ('Pending','Matched','PartialPaid','FullyPaid','Disputed'))
);

-- ============================================================
-- 17. INVOICE ITEMS
-- ============================================================
CREATE TABLE InvoiceItems (
    Id                  INT           IDENTITY(1,1) PRIMARY KEY,
    InvoiceId           INT           NOT NULL,
    GoodsReceiptItemId  INT           NOT NULL,
    MaterialId          INT           NOT NULL,
    Quantity            DECIMAL(12,2) NOT NULL,
    UnitPrice           DECIMAL(18,4) NOT NULL,
    TotalPrice          AS (CAST(Quantity * UnitPrice AS DECIMAL(18,2))),
    CONSTRAINT FK_InvItems_Invoice FOREIGN KEY (InvoiceId)          REFERENCES Invoices(Id),
    CONSTRAINT FK_InvItems_GRItem  FOREIGN KEY (GoodsReceiptItemId) REFERENCES GoodsReceiptItems(Id),
    CONSTRAINT FK_InvItems_Mat     FOREIGN KEY (MaterialId)          REFERENCES Materials(Id)
);

-- ============================================================
-- 18. PAYMENTS
-- ============================================================
CREATE TABLE Payments (
    Id            INT           IDENTITY(1,1) PRIMARY KEY,
    InvoiceId     INT           NOT NULL,
    PaidByUserId  INT           NOT NULL,
    PaymentDate   DATE          NOT NULL,
    Amount        DECIMAL(18,2) NOT NULL CHECK (Amount > 0),
    Currency      NVARCHAR(10)  NOT NULL DEFAULT 'VND',
    PaymentMethod NVARCHAR(50)  NULL,
    Reference     NVARCHAR(100) NULL,
    Notes         NVARCHAR(300) NULL,
    CreatedDate   DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT FK_Payments_Invoices FOREIGN KEY (InvoiceId)    REFERENCES Invoices(Id),
    CONSTRAINT FK_Payments_Users    FOREIGN KEY (PaidByUserId) REFERENCES Users(Id)
);

-- ============================================================
-- 19. SUPPLIER KPIs
-- ============================================================
CREATE TABLE SupplierKPIs (
    Id               INT          IDENTITY(1,1) PRIMARY KEY,
    SupplierId       INT          NOT NULL,
    YearMonth        NVARCHAR(7)  NOT NULL,
    TotalOrders      INT          NOT NULL DEFAULT 0,
    OnTimeDeliveries INT          NOT NULL DEFAULT 0,
    OnTimeRate       DECIMAL(5,2) NOT NULL,
    QCPassRate       DECIMAL(5,2) NOT NULL,
    AvgLeadTimeDays  DECIMAL(5,1) NOT NULL,
    Score            DECIMAL(5,2) NOT NULL,
    CalculatedDate   DATETIME2    NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT FK_SupplierKPIs_Suppliers FOREIGN KEY (SupplierId) REFERENCES Suppliers(Id),
    CONSTRAINT UQ_SupplierKPIs UNIQUE (SupplierId, YearMonth)
);
GO

ALTER TABLE SupplierKPIs
ADD QuantityAccuracy DECIMAL(5,2) NULL;
GO

-- ============================================================
-- 20. DOCUMENT SEQUENCES (bộ đếm số chứng từ theo tiền tố)
-- ============================================================
CREATE TABLE DocumentSequences (
    Prefix     NVARCHAR(40) NOT NULL PRIMARY KEY,
    LastNumber INT          NOT NULL CHECK (LastNumber > 0)
);

-- ============================================================
-- 21. DOCUMENT STATUS HISTORIES (ai đổi trạng thái, khi nào, vì sao)
-- ============================================================
CREATE TABLE DocumentStatusHistories (
    Id              INT           IDENTITY(1,1) PRIMARY KEY,
    DocumentType    NVARCHAR(20)  NOT NULL,
    DocumentId      INT           NOT NULL,
    FromStatus      NVARCHAR(30)  NULL,
    ToStatus        NVARCHAR(30)  NOT NULL,
    Reason          NVARCHAR(500) NULL,
    ChangedByUserId INT           NULL, -- NULL = hệ thống tự chuyển
    ChangedDate     DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT FK_StatusHistories_Users FOREIGN KEY (ChangedByUserId) REFERENCES Users(Id),
    CONSTRAINT CK_StatusHistories_Type  CHECK (DocumentType IN ('Quotation','PurchaseOrder','GoodsReceipt'))
);
CREATE INDEX IX_StatusHistories_Document ON DocumentStatusHistories(DocumentType, DocumentId, Id);

-- ============================================================
-- 22. STOCK TRANSACTIONS (sổ kho: chỉ thêm, không sửa, không xóa)
-- ============================================================
CREATE TABLE StockTransactions (
    Id                 INT           IDENTITY(1,1) PRIMARY KEY,
    MaterialId         INT           NOT NULL,
    TransactionType    NVARCHAR(20)  NOT NULL,
    Quantity           DECIMAL(12,2) NOT NULL CHECK (Quantity <> 0),
    BalanceAfter       DECIMAL(12,2) NOT NULL CHECK (BalanceAfter >= 0),
    GoodsReceiptItemId INT           NULL,
    CreatedByUserId    INT           NULL,
    CreatedDate        DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    Notes              NVARCHAR(500) NULL,
    CONSTRAINT FK_StockTransactions_Materials FOREIGN KEY (MaterialId)         REFERENCES Materials(Id),
    CONSTRAINT FK_StockTransactions_GRNItems  FOREIGN KEY (GoodsReceiptItemId) REFERENCES GoodsReceiptItems(Id),
    CONSTRAINT FK_StockTransactions_Users     FOREIGN KEY (CreatedByUserId)    REFERENCES Users(Id),
    CONSTRAINT CK_StockTransactions_Type      CHECK (TransactionType IN ('Opening','Receipt','ReceiptReversal'))
);
CREATE INDEX IX_StockTransactions_Material ON StockTransactions(MaterialId, Id);
-- Mỗi dòng phiếu nhập chỉ được cộng kho một lần và đảo một lần.
CREATE UNIQUE INDEX UX_StockTransactions_GRNItem_Type
    ON StockTransactions(GoodsReceiptItemId, TransactionType)
    WHERE GoodsReceiptItemId IS NOT NULL;
GO


-- ============================================================
-- INDEXES (performance)
-- ============================================================
CREATE INDEX IX_Users_Email          ON Users(Email);
CREATE INDEX IX_Users_RoleId         ON Users(RoleId);
CREATE INDEX IX_Suppliers_Status     ON Suppliers(Status);
CREATE INDEX IX_Materials_CategoryId ON Materials(CategoryId);
CREATE INDEX IX_Materials_Code       ON Materials(Code);
CREATE INDEX IX_PO_SupplierId        ON PurchaseOrders(SupplierId);
CREATE INDEX IX_PO_Status            ON PurchaseOrders(Status);
CREATE INDEX IX_PO_OrderDate         ON PurchaseOrders(OrderDate);
CREATE INDEX IX_GRN_POId             ON GoodsReceipts(PurchaseOrderId);
CREATE INDEX IX_GRN_Status           ON GoodsReceipts(Status);
CREATE INDEX IX_SupplierKPIs_Month   ON SupplierKPIs(YearMonth);
GO


-- ============================================================
-- ============================================================
-- SEED DATA
-- ============================================================
-- ============================================================

-- ============================================================
-- SEED: Roles
-- ============================================================
SET IDENTITY_INSERT Roles ON;
INSERT INTO Roles (Id, Name, Description) VALUES
(1, 'Admin',           N'Quản trị hệ thống - Full access'),
(2, 'PurchaseManager', N'Trưởng bộ phận mua hàng - Approve PO, xem KPI'),
(3, 'Buyer',           N'Nhân viên mua hàng - Tạo RFQ, PO, GRN'),
(4, 'Warehouse',       N'Thủ kho - Nhận hàng, QC, cập nhật tồn kho'),
(5, 'Viewer',          N'Xem báo cáo - Read-only');
SET IDENTITY_INSERT Roles OFF;
GO

-- ============================================================
-- SEED: Users
-- Password for ALL users: Admin@123456
-- BCrypt hash generated for "Admin@123456"
-- ============================================================
SET IDENTITY_INSERT Users ON;
INSERT INTO Users (Id, FullName, Email, PasswordHash, RoleId, IsActive) VALUES
(1, N'Nguyễn Minh Duy',    'admin@erp.vn',
 '$2a$12$XxMFw2GPH5Wo06.tVtJUmeYXv0dYjOA3w4PUiww69hCJZcaKrMt0S', 1, 1),
(2, N'Trần Văn Khoa',      'purchase.mgr@erp.vn',
 '$2a$12$XxMFw2GPH5Wo06.tVtJUmeYXv0dYjOA3w4PUiww69hCJZcaKrMt0S', 2, 1),
(3, N'Lê Thị Hương',       'buyer01@erp.vn',
 '$2a$12$XxMFw2GPH5Wo06.tVtJUmeYXv0dYjOA3w4PUiww69hCJZcaKrMt0S', 3, 1),
(4, N'Phạm Quốc Bảo',      'buyer02@erp.vn',
 '$2a$12$XxMFw2GPH5Wo06.tVtJUmeYXv0dYjOA3w4PUiww69hCJZcaKrMt0S', 3, 1),
(5, N'Ngô Thị Lan',        'warehouse01@erp.vn',
 '$2a$12$XxMFw2GPH5Wo06.tVtJUmeYXv0dYjOA3w4PUiww69hCJZcaKrMt0S', 4, 1),
(6, N'Đinh Văn Toàn',      'warehouse02@erp.vn',
 '$2a$12$XxMFw2GPH5Wo06.tVtJUmeYXv0dYjOA3w4PUiww69hCJZcaKrMt0S', 4, 1),
(7, N'Võ Thị Bích',        'viewer@erp.vn',
 '$2a$12$XxMFw2GPH5Wo06.tVtJUmeYXv0dYjOA3w4PUiww69hCJZcaKrMt0S', 5, 1);
SET IDENTITY_INSERT Users OFF;
GO

-- ============================================================
-- SEED: Suppliers (10 nhà cung cấp)
-- ============================================================

SET IDENTITY_INSERT Suppliers ON;
INSERT INTO Suppliers (Id, Code, Name, TaxCode, Country, Currency, PaymentTermDays, LeadTimeDays, Status, Rating, Notes) VALUES
(1,  'SUP-202511-001', N'Công ty TNHH Nguyên liệu Miền Nam',  '0300123456', N'Vietnam', 'VND', 30, 5,  'Active',      4.5, N'Nhà cung cấp vải chính'),
(2,  'SUP-202511-002', N'Công ty CP Cao su Đồng Nai',          '3600456789', N'Vietnam', 'VND', 45, 7,  'Active',      4.2, N'Cao su đế giày'),
(3,  'SUP-202511-003', N'Korea Chemicals Co., Ltd',             '390045987',         N'South Korea', 'USD', 60, 14, 'Active',   4.8, N'Keo dán nhập khẩu'),
(4,  'SUP-202512-001', N'Công ty TNHH Phụ liệu Bình Dương',    '3700789012', N'Vietnam', 'VND', 30, 3,  'Active',      3.9, N'Chỉ may, khóa kéo'),
(5,  'SUP-202512-002', N'Taiwan Sole Technology',               '400036897',         N'Taiwan',  'USD', 60, 21, 'Active',      4.6, N'Đế giày kỹ thuật cao'),
(6,  'SUP-202512-003', N'Công ty CP Bao bì Tân Phú',           '0301234567', N'Vietnam', 'VND', 30, 3,  'Active',      4.0, N'Hộp, túi đóng gói'),
(7,  'SUP-202601-001', N'Công ty TNHH Vải Thun Việt',          '0701234567', N'Vietnam', 'VND', 30, 7,  'Inactive',    3.5, N'Tạm ngừng hợp tác'),
(8,  'SUP-202601-002', N'China Lace & Trim Co.',                '4000456789',         N'China',   'CNY', 45, 21, 'Active',      4.1, N'Ren, trang trí'),
(9,  'SUP-202601-003', N'Công ty TNHH Hóa chất Sài Gòn',       '0302345678', N'Vietnam', 'VND', 30, 5,  'Active',      4.3, N'Dung môi, chất tẩy'),
(10, 'SUP-202601-004', N'Bad Supplier JSC',                     '0303456789', N'Vietnam', 'VND', 30, 7,  'Blacklisted', 1.5, N'Vi phạm chất lượng nhiều lần');
SET IDENTITY_INSERT Suppliers OFF;
GO

-- ============================================================
-- SEED: SupplierContacts
-- ============================================================
INSERT INTO SupplierContacts (SupplierId, ContactName, Position, Email, Phone, IsPrimary) VALUES
(1, N'Nguyễn Hoàng Nam',   N'Giám đốc kinh doanh', 'nam.nguyen@nguyenlieu.vn',  '0901234567', 1),
(1, N'Trần Thị Hoa',       N'Kế toán',             'hoa.tran@nguyenlieu.vn',    '0901234568', 0),
(2, N'Lê Văn Bình',        N'Trưởng phòng bán hàng','binh.le@caosudonnai.vn',   '0912345678', 1),
(3, N'Kim Ji-ho',           N'Sales Manager',        'jiho.kim@koreachem.com',   '+821012345678', 1),
(4, N'Phạm Thị Cúc',       N'Kinh doanh',           'cuc.pham@phulieubinhduong.vn','0923456789', 1),
(5, N'David Chen',          N'Export Manager',       'd.chen@taiwansole.com',    '+886912345678', 1),
(6, N'Huỳnh Văn Tài',      N'Kinh doanh',           'tai.huynh@baobirephu.vn',  '0934567890', 1),
(8, N'Wang Lei',            N'Sales Rep',            'wang.lei@chinalace.com',   '+8613812345678', 1),
(9, N'Đoàn Thanh Tùng',    N'Trưởng phòng KD',      'tung.doan@hoachatsaigon.vn','0945678901', 1);
GO

-- ============================================================
-- SEED: MaterialCategories
-- ============================================================
SET IDENTITY_INSERT MaterialCategories ON;
INSERT INTO MaterialCategories (Id, Code, Name, Description) VALUES
(1, 'FABRIC',   N'Vải',              N'Các loại vải may mặc, vải đặc biệt'),
(2, 'SOLE',     N'Đế giày',          N'Đế cao su, đế EVA, đế TPU'),
(3, 'ADHESIVE', N'Keo & Hóa chất',   N'Keo dán, dung môi, chất tẩy'),
(4, 'TRIM',     N'Phụ liệu',         N'Chỉ may, khóa kéo, ren, trang trí'),
(5, 'PACK',     N'Bao bì',           N'Hộp giày, túi PE, nhãn mác');
SET IDENTITY_INSERT MaterialCategories OFF;
GO

-- ============================================================
-- SEED: Materials (20 vật tư)
-- ============================================================
SET IDENTITY_INSERT Materials ON;
INSERT INTO Materials (Id, Code, Name, CategoryId, Unit, Description, MinStockQty, CurrentStock) VALUES
(1,  'MAT-FABRIC-001', N'Vải canvas 600D',          1, N'mét',  N'Vải canvas dày, màu đen, khổ 1.5m',    500,  750),
(2,  'MAT-FABRIC-002', N'Vải lưới thoáng khí',      1, N'mét',  N'Vải lưới 3D cho mũ giày',              300,  120),
(3,  'MAT-FABRIC-003', N'Vải da PU tổng hợp',       1, N'mét',  N'Da PU, độ dày 1.2mm',                  200,  350),
(4,  'MAT-SOLE-001',   N'Đế cao su ngoài cỡ 40-45', 2, N'đôi',  N'Đế cao su tự nhiên, chống trơn',      1000, 2300),
(5,  'MAT-SOLE-002',   N'Đế EVA trung size 36-42',  2, N'đôi',  N'Đế lót EVA nhẹ, êm chân',             1500, 800),
(6,  'MAT-SOLE-003',   N'Đế TPU kỹ thuật cao',      2, N'đôi',  N'Đế TPU nhập Taiwan, bền cao',          500,  550),
(7,  'MAT-ADHESIVE-001',N'Keo PU nhập Hàn Quốc',    3, N'kg',   N'Keo polyurethane, bond strength >3MPa',200,  185),
(8,  'MAT-ADHESIVE-002',N'Dung môi Methyl Ethyl Ketone',3,N'lít',N'MEK 99.5% purity',                     100,  40),
(9,  'MAT-ADHESIVE-003',N'Keo nước nội địa',         3, N'kg',   N'Keo latex, dùng sơ chế',               300,  410),
(10, 'MAT-TRIM-001',   N'Chỉ nylon 210D/3',         4, N'cuộn', N'Chỉ may, màu đen, cuộn 5000m',         200,  310),
(11, 'MAT-TRIM-002',   N'Khóa kéo YKK 5mm',         4, N'cái',  N'Khóa kéo YKK #5, dài 20cm',           2000, 1800),
(12, 'MAT-TRIM-003',   N'Lót giày kháng khuẩn',     4, N'đôi',  N'Lót EVA kháng khuẩn có than hoạt tính',1000,1200),
(13, 'MAT-TRIM-004',   N'Velcro dán 2.5cm',         4, N'mét',  N'Velcro đôi, rộng 2.5cm',               300,  190),
(14, 'MAT-TRIM-005',   N'Ren trang trí 1cm',        4, N'mét',  N'Ren trắng nhập Trung Quốc',            200,  280),
(15, 'MAT-PACK-001',   N'Hộp giày kích cỡ M',       5, N'cái',  N'Hộp carton 30x18x12cm, in logo',      3000, 2100),
(16, 'MAT-PACK-002',   N'Túi PE đóng gói',          5, N'cái',  N'Túi PE trong, 30x45cm',               5000, 6200),
(17, 'MAT-PACK-003',   N'Nhãn size + mã vạch',      5, N'cái',  N'Nhãn giấy, có sẵn mã vạch EAN-13',   5000, 3800),
(18, 'MAT-FABRIC-004', N'Vải lót giày kháng ẩm',    1, N'mét',  N'Vải lót mỏng, chống ẩm, kháng nấm',  400,  90),
(19, 'MAT-SOLE-004',   N'Miếng lót cổ giày',        2, N'đôi',  N'Foam mềm bọc cổ giày',               800,  750),
(20, 'MAT-TRIM-006',   N'Móc khóa trang trí đồng',  4, N'cái',  N'Móc đồng xi, đường kính 15mm',        500,  320);
SET IDENTITY_INSERT Materials OFF;
GO

-- ============================================================
-- SEED: SupplierMaterials (gán vật tư cho nhà cung cấp)
-- ============================================================
INSERT INTO SupplierMaterials (SupplierId, MaterialId, UnitPrice, Currency, LeadTimeDays) VALUES
(1, 1, 45000,  'VND', 5),
(1, 2, 38000,  'VND', 5),
(1, 3, 62000,  'VND', 7),
(1, 18, 28000, 'VND', 5),
(2, 4, 35000,  'VND', 7),
(2, 5, 22000,  'VND', 7),
(2, 19, 8000,  'VND', 5),
(3, 7, 4.5,    'USD', 14),
(3, 8, 2.8,    'USD', 14),
(4, 10, 55000, 'VND', 3),
(4, 11, 3500,  'VND', 3),
(4, 13, 12000, 'VND', 3),
(5, 6, 12.5,   'USD', 21),
(6, 15, 2800,  'VND', 3),
(6, 16, 350,   'VND', 3),
(6, 17, 450,   'VND', 3),
(8, 14, 1.2,   'CNY', 21),
(8, 20, 2.8,   'CNY', 21),
(9, 8, 38000,  'VND', 5),
(9, 9, 18000,  'VND', 5);
GO

-- ============================================================
-- SEED: Quotations (5 phiếu RFQ)
-- ============================================================
SET IDENTITY_INSERT Quotations ON;
INSERT INTO Quotations (Id, QuotationNumber, SupplierId, CreatedByUserId, Status, ValidUntilDate, Notes) VALUES
(1, 'RFQ-2025-01-001', 1, 3, 'Converted',     '2025-12-31', N'RFQ vải Q1 2025'),
(2, 'RFQ-2025-01-002', 2, 3, 'QuoteReceived', '2025-12-31', N'RFQ đế cao su Q1 2025'),
(3, 'RFQ-2025-02-001', 3, 4, 'Converted',     '2025-12-31', N'RFQ keo Hàn Quốc'),
(4, 'RFQ-2025-03-001', 4, 3, 'Sent',          '2025-12-31', N'RFQ phụ liệu tháng 3'),
(5, 'RFQ-2025-03-002', 6, 4, 'Draft',         '2025-12-31', N'RFQ bao bì Q2');
SET IDENTITY_INSERT Quotations OFF;
GO

INSERT INTO QuotationItems (QuotationId, MaterialId, RequestedQty, UnitPrice, Currency) VALUES
(1, 1, 1000, 44000, 'VND'),
(1, 2, 500,  37000, 'VND'),
(2, 4, 3000, 34000, 'VND'),
(2, 5, 2000, 21500, 'VND'),
(3, 7, 200,  4.3,   'USD'),
(3, 8, 100,  2.75,  'USD'),
(4, 10, 500, 54000, 'VND'),
(4, 11, 5000,3400,  'VND'),
(5, 15, 5000,2750,  'VND'),
(5, 16, 10000,340,  'VND');
GO

-- ============================================================
-- SEED: Purchase Orders (6 đơn hàng ở các trạng thái khác nhau)
-- ============================================================
SET IDENTITY_INSERT PurchaseOrders ON;
INSERT INTO PurchaseOrders (Id, PONumber, SupplierId, QuotationId, CreatedByUserId, ApprovedByUserId, Status, OrderDate, ExpectedDeliveryDate, ActualDeliveryDate, Currency, ExchangeRate, TotalAmount, TotalAmountVND, Notes) VALUES
(1, 'PO-2025-01-001', 1, 1, 3, 2, 'Closed',         '2025-01-05', '2025-01-15', '2025-01-14', 'VND', 1,      44000000,  44000000,  N'Vải tháng 1'),
(2, 'PO-2025-01-002', 2, NULL, 3, 2, 'FullyReceived','2025-01-10', '2025-01-25', '2025-01-25', 'VND', 1,      89500000,  89500000,  N'Đế tháng 1'),
(3, 'PO-2025-02-001', 3, 3, 4, 2, 'Ordered',         '2025-02-03', '2025-02-20', NULL,         'USD', 24500,  1135,      27807500,  N'Keo nhập Hàn'),
(4, 'PO-2025-03-001', 1, NULL, 3, 2, 'Approved',     '2025-03-01', '2025-03-15', NULL,         'VND', 1,      62000000,  62000000,  N'Vải tháng 3'),
(5, 'PO-2025-03-002', 4, NULL, 3, NULL, 'Submitted',  '2025-03-05', '2025-03-20', NULL,         'VND', 1,      44000000,  44000000,  N'Phụ liệu tháng 3'),
(6, 'PO-2025-03-003', 6, NULL, 4, NULL, 'Draft',      '2025-03-10', '2025-03-25', NULL,         'VND', 1,      17500000,  17500000,  N'Bao bì Q2');
SET IDENTITY_INSERT PurchaseOrders OFF;
GO

-- PO Items
INSERT INTO PurchaseOrderItems (PurchaseOrderId, MaterialId, Quantity, UnitPrice, ReceivedQty, RejectedQty) VALUES
(1, 1, 1000, 44000, 1000, 0),
(2, 4, 2000, 34000, 2000, 50),
(2, 5, 1000, 21500, 1000, 0),
(3, 7, 200,  4.3,   0,    0),
(3, 8, 100,  2.75,  0,    0),
(4, 1, 1000, 44000, 0,    0),
(4, 3, 300,  60000, 0,    0),
(5, 10, 500, 54000, 0,    0),
(5, 11, 5000, 3400, 0,    0),
(6, 15, 5000, 2800, 0,    0),
(6, 16, 10000, 350, 0,    0);
GO

-- ============================================================
-- SEED: Goods Receipts (GRN)
-- ============================================================
SET IDENTITY_INSERT GoodsReceipts ON;
INSERT INTO GoodsReceipts (Id, GRNNumber, PurchaseOrderId, ReceivedByUserId, ReceiptDate, DeliveryNote, Status, IsOnTime, Notes) VALUES
(1, 'GRN-2025-01-001', 1, 5, '2025-01-14', 'DN-NL-20250114', 'StockUpdated', 1, N'Nhận đủ, chất lượng tốt'),
(2, 'GRN-2025-01-002', 2, 5, '2025-01-24', 'DN-CS-20250124', 'StockUpdated', 1, N'Có 50 đôi đế cao su bị lỗi, NCC giao bù'),
(3, 'GRN-2025-02-001', 3, 6, '2025-02-15', 'DN-KR-20250215', 'QCPassed',     1, N'Nhận 100kg keo, đã QC, chờ cập nhật kho'),
(4, 'GRN-2025-01-003', 2, 5, '2025-01-25', 'DN-CS-20250125', 'StockUpdated', 1, N'NCC giao bù 50 đôi lỗi');
SET IDENTITY_INSERT GoodsReceipts OFF;
GO

-- GRN Items
SET IDENTITY_INSERT GoodsReceiptItems ON;
INSERT INTO GoodsReceiptItems (Id, GoodsReceiptId, PurchaseOrderItemId, MaterialId, ReceivedQty) VALUES
(1, 1, 1, 1, 1000),
(2, 2, 2, 4, 2000),
(3, 2, 3, 5, 1000),
(4, 3, 4, 7, 100),
(5, 4, 2, 4, 50);
SET IDENTITY_INSERT GoodsReceiptItems OFF;
GO

-- QC Results
SET IDENTITY_INSERT QCResults ON;
INSERT INTO QCResults (Id, GoodsReceiptItemId, InspectedByUserId, InspectedDate, SampleQty, PassedQty, FailedQty, AcceptedQty, FailureReason, Result) VALUES
(1, 1, 6, '2025-01-14', 50, 50, 0, 1000,  NULL,                    'Pass'),
(2, 2, 6, '2025-01-24', 100, 50, 50, 1950, N'Đế bị rỗ bề mặt, sai kích thước', 'ConditionalPass'),
(3, 3, 6, '2025-01-24', 50, 50, 0, 1000,  NULL,                    'Pass'),
(4, 4, 6, '2025-02-15', 20, 20, 0, 100,   NULL,                    'Pass'),
(5, 5, 6, '2025-01-25', 50, 50, 0, 50,    NULL,                    'Pass');
SET IDENTITY_INSERT QCResults OFF;
GO

-- ============================================================
-- SEED: Supplier KPIs (tháng 1-3/2025)
-- ============================================================
INSERT INTO SupplierKPIs (SupplierId, YearMonth, TotalOrders, OnTimeDeliveries, OnTimeRate, QCPassRate, AvgLeadTimeDays, Score) VALUES
(1, '2025-01', 3, 3, 100.00, 98.50, 8.5,  96.45),
(1, '2025-02', 2, 2, 100.00, 99.00, 9.0,  97.35),
(1, '2025-03', 4, 4, 100.00, 97.80, 8.0,  95.73),
(2, '2025-01', 2, 1, 50.00,  75.00, 14.5, 46.25),
(2, '2025-02', 3, 2, 66.67,  80.00, 13.0, 54.67),
(2, '2025-03', 2, 2, 100.00, 85.00, 11.0, 69.75),
(3, '2025-02', 1, 1, 100.00, 100.00,14.0, 97.50),
(4, '2025-01', 4, 4, 100.00, 95.00, 3.0,  93.25),
(4, '2025-02', 3, 3, 100.00, 96.00, 3.5,  94.10),
(6, '2025-01', 5, 5, 100.00, 99.50, 2.5,  97.33);
GO

-- ============================================================
-- SEED: Invoices & Payments (cho PO đã Closed/FullyReceived)
-- ============================================================
SET IDENTITY_INSERT Invoices ON;
INSERT INTO Invoices (Id, InvoiceNumber, SupplierId, PurchaseOrderId, InvoiceDate, DueDate, TotalAmount, Currency, Status) VALUES
(1, 'INV-NL-20250115', 1, 1, '2025-01-15', '2025-02-14', 44000000, 'VND', 'FullyPaid'),
(2, 'INV-CS-20250125', 2, 2, '2025-01-25', '2025-03-10', 89500000, 'VND', 'FullyPaid');
SET IDENTITY_INSERT Invoices OFF;
GO

INSERT INTO Payments (InvoiceId, PaidByUserId, PaymentDate, Amount, Currency, PaymentMethod, Reference) VALUES
(1, 2, '2025-02-10', 44000000, 'VND', N'Chuyển khoản', 'TT-20250210-001'),
(2, 2, '2025-03-05', 89500000, 'VND', N'Chuyển khoản', 'TT-20250305-001');
GO

-- ============================================================
-- SEED: bộ đếm số chứng từ và số dư đầu sổ kho
-- ============================================================
INSERT INTO DocumentSequences (Prefix, LastNumber)
SELECT s.Prefix, MAX(s.Number)
FROM (
    SELECT LEFT(d.Code, LEN(d.Code) - d.Tail) AS Prefix,
           TRY_CAST(RIGHT(d.Code, d.Tail) AS INT) AS Number
    FROM (
        SELECT c.Code, NULLIF(CHARINDEX('-', REVERSE(c.Code)), 0) - 1 AS Tail
        FROM (
            SELECT PONumber AS Code FROM PurchaseOrders
            UNION ALL SELECT GRNNumber FROM GoodsReceipts
            UNION ALL SELECT QuotationNumber FROM Quotations
            UNION ALL SELECT Code FROM Suppliers
            UNION ALL SELECT Code FROM Materials
        ) c
    ) d
) s
WHERE s.Number > 0
  AND NOT EXISTS (SELECT 1 FROM DocumentSequences x WHERE x.Prefix = s.Prefix)
GROUP BY s.Prefix;

INSERT INTO StockTransactions (MaterialId, TransactionType, Quantity, BalanceAfter, Notes)
SELECT m.Id, 'Opening', m.CurrentStock, m.CurrentStock, N'Số dư khi bắt đầu mở sổ kho'
FROM Materials m
WHERE m.CurrentStock > 0
  AND NOT EXISTS (SELECT 1 FROM StockTransactions t WHERE t.MaterialId = m.Id);
GO

-- ============================================================
-- KIỂM TRA SEED: dừng ngay nếu dữ liệu mẫu không khớp
-- ============================================================
IF EXISTS (
    SELECT 1
    FROM PurchaseOrders p
    JOIN PurchaseOrderItems i ON i.PurchaseOrderId = p.Id
    GROUP BY p.Id, p.TotalAmount, p.TotalAmountVND, p.ExchangeRate
    HAVING p.TotalAmount <> SUM(i.TotalPrice)
        OR p.TotalAmountVND <> ROUND(p.TotalAmount * p.ExchangeRate, 2)
)
    THROW 50001, 'Seed error: PO total does not match its items.', 1;

IF EXISTS (
    SELECT 1
    FROM PurchaseOrderItems i
    OUTER APPLY (
        SELECT SUM(q.AcceptedQty) AS Accepted
        FROM GoodsReceiptItems gi
        JOIN GoodsReceipts g ON g.Id = gi.GoodsReceiptId AND g.Status = 'StockUpdated'
        JOIN QCResults q ON q.GoodsReceiptItemId = gi.Id
        WHERE gi.PurchaseOrderItemId = i.Id
    ) r
    WHERE i.ReceivedQty <> ISNULL(r.Accepted, 0) OR i.ReceivedQty > i.Quantity
)
    THROW 50002, 'Seed error: PO received quantity does not match goods receipts.', 1;
GO

-- ============================================================
-- VERIFICATION QUERIES
-- ============================================================
PRINT '=== DATABASE CREATED SUCCESSFULLY ===';
PRINT '';

SELECT 'Roles'             AS [Table], COUNT(*) AS [Rows] FROM Roles
UNION ALL
SELECT 'Users',              COUNT(*) FROM Users
UNION ALL
SELECT 'Suppliers',          COUNT(*) FROM Suppliers
UNION ALL
SELECT 'SupplierContacts',   COUNT(*) FROM SupplierContacts
UNION ALL
SELECT 'MaterialCategories', COUNT(*) FROM MaterialCategories
UNION ALL
SELECT 'Materials',          COUNT(*) FROM Materials
UNION ALL
SELECT 'SupplierMaterials',  COUNT(*) FROM SupplierMaterials
UNION ALL
SELECT 'Quotations',         COUNT(*) FROM Quotations
UNION ALL
SELECT 'QuotationItems',     COUNT(*) FROM QuotationItems
UNION ALL
SELECT 'PurchaseOrders',     COUNT(*) FROM PurchaseOrders
UNION ALL
SELECT 'PurchaseOrderItems', COUNT(*) FROM PurchaseOrderItems
UNION ALL
SELECT 'GoodsReceipts',      COUNT(*) FROM GoodsReceipts
UNION ALL
SELECT 'GoodsReceiptItems',  COUNT(*) FROM GoodsReceiptItems
UNION ALL
SELECT 'QCResults',          COUNT(*) FROM QCResults
UNION ALL
SELECT 'Invoices',           COUNT(*) FROM Invoices
UNION ALL
SELECT 'Payments',           COUNT(*) FROM Payments
UNION ALL
SELECT 'SupplierKPIs',       COUNT(*) FROM SupplierKPIs;
GO

PRINT '';
PRINT '=== LOGIN CREDENTIALS (all users) ===';
PRINT 'Password: Admin@123456';
PRINT 'Admin:            admin@erp.vn';
PRINT 'PurchaseManager:  purchase.mgr@erp.vn';
PRINT 'Buyer 1:          buyer01@erp.vn';
PRINT 'Buyer 2:          buyer02@erp.vn';
PRINT 'Warehouse 1:      warehouse01@erp.vn';
PRINT 'Warehouse 2:      warehouse02@erp.vn';
PRINT 'Viewer:           viewer@erp.vn';
GO
