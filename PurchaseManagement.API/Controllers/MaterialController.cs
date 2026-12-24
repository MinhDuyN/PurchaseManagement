using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PurchaseManagement.Core.Interfaces.Services;
using PurchaseManagement.Shared.DTOs.Common;
using PurchaseManagement.Shared.DTOs.Material;

namespace PurchaseManagement.API.Controllers
{
    [Route("api/materials")]
    [ApiController]
    [Authorize]
    public class MaterialController : Controller
    {
        private readonly IMaterialService _materialService;

        public MaterialController(IMaterialService materialService)
        {
            _materialService = materialService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] MaterialFilterRequest request)
        {
            var result = await _materialService.GetAllAsync(request);

            var totalPages = (int)Math.Ceiling(result.TotalCount / (double)request.PageSize);

            return Ok(new
            {
                items = result.Items,
                totalCount = result.TotalCount,
                page = request.Page,
                pageSize = request.PageSize,
                totalPages
            });
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _materialService.GetByIdAsync(id);

            return Ok(result);
        }

        // GET: api/materials/{id}/stock-transactions
        [HttpGet("{id:int}/stock-transactions")]
        public async Task<IActionResult> GetStockTransactions(
            int id,
            [FromQuery] PagedRequest request)
        {
            var result = await _materialService.GetStockTransactionsAsync(id, request);

            return Ok(result);
        }

        [HttpPost]
        [Authorize(Policy = "RequirePurchaseManager")]
        public async Task<IActionResult> Create(
            [FromBody] CreateMaterialRequest request)
        {
            var result = await _materialService.CreateAsync(request);

            return CreatedAtAction(
                nameof(GetById),
                new { id = result.Id },
                result);
        }

        [HttpPut("{id:int}")]
        [Authorize(Policy = "RequirePurchaseManager")]
        public async Task<IActionResult> Update(int id,[FromBody] UpdateMaterialRequest request)
        {
            await _materialService.UpdateAsync(id, request);

            return NoContent();
        }

        [HttpDelete("{id:int}")]
        [Authorize(Policy = "RequireAdmin")]
        public async Task<IActionResult> Delete(int id)
        {
            await _materialService.DeleteAsync(id);

            return NoContent();
        }
    }
}
