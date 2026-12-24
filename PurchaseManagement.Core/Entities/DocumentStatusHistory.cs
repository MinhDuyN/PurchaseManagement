#nullable disable
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PurchaseManagement.Core.Entities;

/// <summary>Lịch sử đổi trạng thái của báo giá, PO và GRN.</summary>
public class DocumentStatusHistory
{
    [Key]
    public int Id { get; set; }

    [Required]
    [StringLength(20)]
    public string DocumentType { get; set; }

    public int DocumentId { get; set; }

    [StringLength(30)]
    public string FromStatus { get; set; }

    [Required]
    [StringLength(30)]
    public string ToStatus { get; set; }

    [StringLength(500)]
    public string Reason { get; set; }

    /// <summary>Null khi hệ thống tự chuyển trạng thái.</summary>
    public int? ChangedByUserId { get; set; }

    public DateTime ChangedDate { get; set; }

    [ForeignKey("ChangedByUserId")]
    public virtual User ChangedByUser { get; set; }
}
