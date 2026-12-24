using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PurchaseManagement.Core.Interfaces.Services;
using PurchaseManagement.Shared.DTOs.PurchaseOrder;

namespace PurchaseManagement.API.Controllers
{
    [Route("api/purchase-orders")]
    [ApiController]
    [Authorize]
    public class PurchaseOrderController : Controller
    {
        private readonly IPurchaseOrderService _purchaseOrderService;

        public PurchaseOrderController(
            IPurchaseOrderService purchaseOrderService)
        {
            _purchaseOrderService = purchaseOrderService;
        }

        [HttpPost]
        [Authorize(Policy = "RequireBuyerOrAbove")]
        public async Task<IActionResult> Create(
            [FromBody] CreatePurchaseOrderRequest request)
        {
            var purchaseOrderId =
                await _purchaseOrderService.CreateAsync(request);

            return StatusCode(
                StatusCodes.Status201Created,
                new
                {
                    purchaseOrderId
                });
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] PurchaseOrderFilterRequest request)
        {
            var result = await _purchaseOrderService.GetAllAsync(request);
            return Ok(result);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _purchaseOrderService.GetByIdAsync(id);
            return Ok(result);
        }

        [HttpPut("{id:int}")]
        [Authorize(Policy = "RequireBuyerOrAbove")]
        public async Task<IActionResult> Update(
            int id,
            [FromBody] UpdatePurchaseOrderRequest request)
        {
            await _purchaseOrderService.UpdateAsync(id, request);

            return NoContent();
        }

        [HttpGet("{id:int}/history")]
        public async Task<IActionResult> GetHistory(int id)
        {
            var result = await _purchaseOrderService.GetHistoryAsync(id);
            return Ok(result);
        }

        [HttpGet("{id:int}/deliverystatus")]
        public async Task<IActionResult> GetDeliveryStatus(int id)
        {
            var result = await _purchaseOrderService
                .GetDeliveryStatusAsync(id);

            return Ok(result);
        }

        [HttpPut("{id:int}/cancel")]
        [Authorize(Policy = "RequirePurchaseManager")]
        public async Task<IActionResult> Cancel(int id,[FromBody] CancelPurchaseOrderRequest request)
        {
            await _purchaseOrderService.CancelAsync(id, request);

            return Ok(new
            {
                message = "Purchase Order cancelled successfully."
            });
        }

        [HttpGet("pending-approval")]
        [Authorize(Policy = "RequirePurchaseManager")]
        public async Task<IActionResult> GetPendingApproval()
        {
            var result = await _purchaseOrderService.GetPendingApprovalAsync();

            return Ok(result);
        }

        [HttpPut("{id:int}/status")]
        public async Task<IActionResult> UpdateStatus(int id,[FromBody] UpdatePurchaseOrderStatusRequest request)
        {
            await _purchaseOrderService.UpdateStatusAsync(id, request);

            return Ok(new
            {
                message = "Purchase Order status updated successfully."
            });
        }
    }
}
