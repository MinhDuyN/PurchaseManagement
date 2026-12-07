using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PurchaseManagement.Core.Interfaces.Services;
using PurchaseManagement.Shared.Responses;

namespace PurchaseManagement.API.Controllers;

[Route("api/supplier-kpis")]
[ApiController]
[Authorize]
public class SupplierKpisController : ControllerBase
{
    private readonly ISupplierService _supplierService;

    public SupplierKpisController(ISupplierService supplierService)
    {
        _supplierService = supplierService;
    }

    // GET /api/supplier-kpis?yearMonth=2025-04
    [HttpGet]
    public async Task<IActionResult> GetByMonth(
        [FromQuery] string yearMonth)
    {
        var result = await _supplierService
            .GetSupplierKpisByMonthAsync(yearMonth);

        return Ok(
            ApiResponse<object>.SuccessResponse(
                result,
                "Supplier KPIs retrieved successfully."));
    }

    // GET /api/supplier-kpis/1?from=2025-01&to=2025-03
    [HttpGet("{supplierId:int}")]
    public async Task<IActionResult> GetBySupplier(
        int supplierId,
        [FromQuery] string? from,
        [FromQuery] string? to)
    {
        var result = await _supplierService
            .GetSupplierKpisByDateRangeAsync(
                supplierId,
                from,
                to);

        return Ok(
            ApiResponse<object>.SuccessResponse(
                result,
                "Supplier KPI history retrieved successfully."));
    }

    // POST /api/supplier-kpis/calculate?yearMonth=2025-01
    [HttpPost("calculate")]
    [Authorize(Policy = "RequirePurchaseManager")]
    public async Task<IActionResult> Calculate(
        [FromQuery] string yearMonth)
    {
        var result = await _supplierService
            .CalculateSupplierKpisAsync(yearMonth);

        return Ok(
            ApiResponse<object>.SuccessResponse(
                result,
                "Supplier KPIs calculated successfully."));
    }
}