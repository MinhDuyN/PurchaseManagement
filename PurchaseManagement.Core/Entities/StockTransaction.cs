#nullable disable
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PurchaseManagement.Core.Entities;

/// <summary>Một dòng sổ kho. Chỉ thêm mới, không sửa và không xóa.</summary>
public class StockTransaction
{
    [Key]
    public int Id { get; set; }

    public int MaterialId { get; set; }

    [Required]
    [StringLength(20)]
    public string TransactionType { get; set; }

    [Column(TypeName = "decimal(12, 2)")]
    public decimal Quantity { get; set; }

    [Column(TypeName = "decimal(12, 2)")]
    public decimal BalanceAfter { get; set; }

    public int? GoodsReceiptItemId { get; set; }

    public int? CreatedByUserId { get; set; }

    public DateTime CreatedDate { get; set; }

    [StringLength(500)]
    public string Notes { get; set; }

    [ForeignKey("MaterialId")]
    public virtual Material Material { get; set; }

    [ForeignKey("GoodsReceiptItemId")]
    public virtual GoodsReceiptItem GoodsReceiptItem { get; set; }

    [ForeignKey("CreatedByUserId")]
    public virtual User CreatedByUser { get; set; }
}
