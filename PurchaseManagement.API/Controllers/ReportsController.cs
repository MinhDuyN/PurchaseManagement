
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PurchaseManagement.Core.Interfaces.Services;
using PurchaseManagement.Shared.Responses;

namespace PurchaseManagement.API.Controllers;

[Route("api/reports")]
[ApiController]
[Authorize]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService)
    {
        _reportService = reportService;
    }

    // 1. GET /api/reports/purchase-summary?from=2025-01-01&to=2025-03-31&supplierId=1
    [HttpGet("purchase-summary")]
    public async Task<IActionResult> GetPurchaseSummary(
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to,
        [FromQuery] int? supplierId)
    {
        if (from > to)
        {
            return BadRequest(
                ApiResponse<object>.FailureResponse(
                    "From date must be less than or equal to To date."));
        }

        var result = await _reportService.GetPurchaseSummaryAsync(
            from, to, supplierId);

        return Ok(ApiResponse<object>.SuccessResponse(result));
    }

    // 2. GET /api/reports/spending-by-supplier?from=2025-01-01&to=2025-03-31
    [HttpGet("spending-by-supplier")]
    public async Task<IActionResult> GetSpendingBySupplier(
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to)
    {
        if (from.HasValue && to.HasValue && from > to)
        {
            return BadRequest(
                ApiResponse<object>.FailureResponse(
                    "From date must be less than or equal to To date."));
        }

        var result = await _reportService.GetSpendingBySupplierAsync(
            from, to);

        return Ok(ApiResponse<object>.SuccessResponse(result));
    }

    // 3. GET /api/reports/spending-by-material?from=2025-01-01&to=2025-03-31
    [HttpGet("spending-by-material")]
    public async Task<IActionResult> GetSpendingByMaterial(
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to)
    {
        if (from.HasValue && to.HasValue && from > to)
        {
            return BadRequest(
                ApiResponse<object>.FailureResponse(
                    "From date must be less than or equal to To date."));
        }

        var result = await _reportService.GetSpendingByMaterialAsync(
            from, to);

        return Ok(ApiResponse<object>.SuccessResponse(result));
    }

    // 4. GET /api/reports/spending-by-month?year=2025
    [HttpGet("spending-by-month")]
    public async Task<IActionResult> GetSpendingByMonth(
        [FromQuery] int year)
    {
        if (year < 1 || year > 9999)
        {
            return BadRequest(
                ApiResponse<object>.FailureResponse(
                    "Year must be between 1 and 9999."));
        }

        var result = await _reportService.GetSpendingByMonthAsync(year);

        return Ok(ApiResponse<object>.SuccessResponse(result));
    }

    // 5. GET /api/reports/top-suppliers?limit=10&from=2025-01-01&to=2025-03-31
    [HttpGet("top-suppliers")]
    public async Task<IActionResult> GetTopSuppliers(
        [FromQuery] int limit = 10,
        [FromQuery] DateOnly? from = null,
        [FromQuery] DateOnly? to = null)
    {
        if (limit < 1 || limit > 100)
        {
            return BadRequest(
                ApiResponse<object>.FailureResponse(
                    "Limit must be between 1 and 100."));
        }

        if (from.HasValue && to.HasValue && from > to)
        {
            return BadRequest(
                ApiResponse<object>.FailureResponse(
                    "From date must be less than or equal to To date."));
        }

        var result = await _reportService.GetTopSuppliersAsync(
            limit, from, to);

        return Ok(ApiResponse<object>.SuccessResponse(result));
    }

    // 6. GET /api/reports/top-materials?limit=10&from=2025-01-01&to=2025-03-31
    [HttpGet("top-materials")]
    public async Task<IActionResult> GetTopMaterials(
        [FromQuery] int limit = 10,
        [FromQuery] DateOnly? from = null,
        [FromQuery] DateOnly? to = null)
    {
        if (limit < 1 || limit > 100)
        {
            return BadRequest(
                ApiResponse<object>.FailureResponse(
                    "Limit must be between 1 and 100."));
        }

        if (from.HasValue && to.HasValue && from > to)
        {
            return BadRequest(
                ApiResponse<object>.FailureResponse(
                    "From date must be less than or equal to To date."));
        }

        var result = await _reportService.GetTopMaterialsAsync(
            limit, from, to);

        return Ok(ApiResponse<object>.SuccessResponse(result));
    }

    // 7. GET /api/reports/po-cycle-time?from=2025-01-01&to=2025-03-31
    [HttpGet("po-cycle-time")]
    public async Task<IActionResult> GetPoCycleTime(
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to)
    {
        if (from > to)
        {
            return BadRequest(
                ApiResponse<object>.FailureResponse(
                    "From date must be less than or equal to To date."));
        }

        var result = await _reportService.GetPoCycleTimeAsync(
            from, to);

        return Ok(ApiResponse<object>.SuccessResponse(result));
    }

    // 8. GET /api/reports/low-stock?categoryId=1
    [HttpGet("low-stock")]
    public async Task<IActionResult> GetLowStock(
        [FromQuery] int? categoryId)
    {
        if (categoryId.HasValue && categoryId.Value <= 0)
        {
            return BadRequest(
                ApiResponse<object>.FailureResponse(
                    "CategoryId must be greater than 0."));
        }

        var result = await _reportService.GetLowStockAsync(categoryId);

        return Ok(ApiResponse<object>.SuccessResponse(result));
    }

    // 9. GET /api/reports/pending-deliveries
    [HttpGet("pending-deliveries")]
    public async Task<IActionResult> GetPendingDeliveries()
    {
        var result = await _reportService.GetPendingDeliveriesAsync();

        return Ok(ApiResponse<object>.SuccessResponse(result));
    }
}
