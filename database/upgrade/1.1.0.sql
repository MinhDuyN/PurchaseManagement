-- ============================================================
-- Nâng cấp database 1.0.0 -> 1.1.0
-- Chạy lại nhiều lần vẫn an toàn; không xóa dữ liệu đang có.
-- init.sh tự chạy file này mỗi lần db-init khởi động.
-- ============================================================
:ON ERROR EXIT
SET QUOTED_IDENTIFIER ON;
GO

USE PurchaseManagement;
GO

IF COL_LENGTH('dbo.Quotations', 'RowVersion') IS NULL
    ALTER TABLE Quotations ADD RowVersion ROWVERSION NOT NULL;
GO

IF OBJECT_ID(N'dbo.CK_PO_Currency', N'C') IS NULL
    ALTER TABLE PurchaseOrders WITH NOCHECK
        ADD CONSTRAINT CK_PO_Currency CHECK (Currency IN ('VND','USD','EUR','CNY'));
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_PO_QuotationId')
BEGIN
    IF EXISTS (SELECT 1 FROM PurchaseOrders WHERE QuotationId IS NOT NULL
               GROUP BY QuotationId HAVING COUNT(*) > 1)
        PRINT 'WARNING: UX_PO_QuotationId was not created because some quotations already have more than one PO.';
    ELSE
        CREATE UNIQUE INDEX UX_PO_QuotationId
            ON PurchaseOrders(QuotationId) WHERE QuotationId IS NOT NULL;
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints
               WHERE name = N'CK_GRN_Status' AND definition LIKE '%Reversed%')
BEGIN
    ALTER TABLE GoodsReceipts DROP CONSTRAINT CK_GRN_Status;
    ALTER TABLE GoodsReceipts ADD CONSTRAINT CK_GRN_Status
        CHECK (Status IN ('Pending','QCInProgress','QCPassed','QCFailed','StockUpdated','Reversed'));
END;
GO

IF COL_LENGTH('dbo.QCResults', 'AcceptedQty') IS NULL
    ALTER TABLE QCResults ADD AcceptedQty DECIMAL(12,2) NULL CHECK (AcceptedQty >= 0);
GO

-- Dữ liệu cũ: phiếu đã đạt QC nhập kho theo ReceivedQty - FailedQty.
UPDATE q
SET AcceptedQty = CASE WHEN g.Status IN ('QCPassed','StockUpdated')
                       THEN gi.ReceivedQty - q.FailedQty ELSE 0 END
FROM QCResults q
JOIN GoodsReceiptItems gi ON gi.Id = q.GoodsReceiptItemId
JOIN GoodsReceipts g ON g.Id = gi.GoodsReceiptId
WHERE q.AcceptedQty IS NULL;

IF COLUMNPROPERTY(OBJECT_ID('dbo.QCResults'), 'AcceptedQty', 'AllowsNull') = 1
    ALTER TABLE QCResults ALTER COLUMN AcceptedQty DECIMAL(12,2) NOT NULL;
GO

-- ============================================================
-- 20. DOCUMENT SEQUENCES (bộ đếm số chứng từ theo tiền tố)
-- ============================================================
IF OBJECT_ID(N'dbo.DocumentSequences', N'U') IS NULL
BEGIN
    CREATE TABLE DocumentSequences (
        Prefix     NVARCHAR(40) NOT NULL PRIMARY KEY,
        LastNumber INT          NOT NULL CHECK (LastNumber > 0)
    );
END;
GO

-- ============================================================
-- 21. DOCUMENT STATUS HISTORIES (ai đổi trạng thái, khi nào, vì sao)
-- ============================================================
IF OBJECT_ID(N'dbo.DocumentStatusHistories', N'U') IS NULL
BEGIN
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
END;
GO

-- ============================================================
-- 22. STOCK TRANSACTIONS (sổ kho: chỉ thêm, không sửa, không xóa)
-- ============================================================
IF OBJECT_ID(N'dbo.StockTransactions', N'U') IS NULL
BEGIN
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
END;
GO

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

PRINT '=== DATABASE IS AT VERSION 1.1.0 ===';
GO
