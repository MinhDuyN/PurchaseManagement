using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PurchaseManagement.Shared.DTOs.Supplier;
using PurchaseManagement.Core.Interfaces.Services;

namespace PurchaseManagement.API.Controllers
{
    [Route("api/suppliers")]
    [ApiController]
    [Authorize]
    public class SupplierController : Controller
    {
        private readonly ISupplierService _supplierService;

        public SupplierController(ISupplierService supplierService)
        {
            _supplierService = supplierService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] SupplierFilterRequest request)
        {
            var result = await _supplierService.GetAllAsync(request);

            return Ok(new
            {
                items = result.Items,
                totalCount = result.TotalCount,
                page = request.Page,
                pageSize = request.PageSize
            });
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _supplierService.GetByIdAsync(id);

            return Ok(result);
        }

        [HttpGet("{id:int}/materials")]
        public async Task<IActionResult> GetMaterials(int id)
        {
            var result = await _supplierService.GetSupplierMaterialsAsync(id);

            return Ok(result);
        }

        [HttpPost("{id:int}/materials")]
        [Authorize(Policy = "RequirePurchaseManager")]
        public async Task<IActionResult> AddMaterial(int id,[FromBody] CreateSupplierMaterialRequest request)
        {
            var result = await _supplierService.AddSupplierMaterialAsync(id, request);

            return Ok(result);
        }

        [HttpDelete("{id:int}/materials/{materialId:int}")]
        [Authorize(Policy = "RequirePurchaseManager")]
        public async Task<IActionResult> DeleteMaterial(int id,int materialId)
        {
            await _supplierService.DeleteSupplierMaterialAsync(id,materialId);
            return NoContent();
        }

        [HttpGet("{id:int}/kpis")]
        public async Task<IActionResult> GetKpis(int id)
        {
            var result = await _supplierService.GetSupplierKpisAsync(id);

            return Ok(result);
        }

        [HttpGet("{id:int}/purchase-orders")]
        public async Task<IActionResult> GetPurchaseOrders(int id,[FromQuery] SupplierPurchaseOrderFilterRequest request)
        {
            var result = await _supplierService
                .GetSupplierPurchaseOrdersAsync(id, request);

            var totalPages = (int)Math.Ceiling(
                result.TotalCount / (double)request.PageSize);

            return Ok(new
            {
                items = result.Items,
                totalCount = result.TotalCount,
                totalAmountVND = result.TotalAmount,
                page = request.Page,
                pageSize = request.PageSize,
                totalPages
            });
        }

        [HttpPost]
        [Authorize(Policy = "RequirePurchaseManager")]
        public async Task<IActionResult> Create([FromBody] CreateSupplierRequest request)
        {
            var result = await _supplierService.CreateAsync(request);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        [HttpPut("{id:int}")]
        [Authorize(Policy = "RequirePurchaseManager")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateSupplierRequest request)
        {
            await _supplierService.UpdateAsync(id, request);
            return NoContent();
        }

        [HttpDelete("{id:int}")]
        [Authorize(Policy = "RequireAdmin")]
        public async Task<IActionResult> Delete(int id)
        {
            await _supplierService.DeleteAsync(id);
            return NoContent();
        }
    }
}
