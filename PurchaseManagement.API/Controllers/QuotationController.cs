using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PurchaseManagement.Core.Interfaces.Services;
using PurchaseManagement.Shared.DTOs.Quotation;

namespace PurchaseManagement.API.Controllers
{
    [Route("api/quotations")]
    [ApiController]
    [Authorize]
    public class QuotationController : Controller
    {
        private readonly IQuotationService _quotationService;

        public QuotationController(IQuotationService quotationService)
        {
            _quotationService = quotationService;
        }

        [HttpGet]
        [Authorize(Policy = "RequireBuyerOrAbove")]
        public async Task<IActionResult> GetAll([FromQuery] QuotationFilterRequest filter)
        {
            var result = await _quotationService.GetAllAsync(filter);

            return Ok(result);
        }

        [HttpGet("{id:int}")]
        [Authorize(Policy = "RequireBuyerOrAbove")]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _quotationService.GetByIdAsync(id);

            return Ok(result);
        }

        [HttpPost]
        [Authorize(Policy = "RequireBuyerOrAbove")]
        public async Task<IActionResult> Create(
            [FromBody] CreateQuotationRequest request)
        {
            var result = await _quotationService.CreateAsync(request);

            return CreatedAtAction(
                 nameof(GetById),
                new { id = result.Id },result);
        }

        [HttpPut("{id:int}/status")]
        [Authorize(Policy = "RequireBuyerOrAbove")]
        public async Task<IActionResult> UpdateStatus(int id,[FromBody] UpdateQuotationStatusRequest request)
        {
            var result = await _quotationService.UpdateStatusAsync(id, request);  

            return Ok(result);
        }

        [HttpPost("{id:int}/convert-to-purchase-order")]
        [Authorize(Policy = "RequireBuyerOrAbove")]
        public async Task<IActionResult> ConvertToPurchaseOrder(int id)
        {
            var purchaseOrderId =
                await _quotationService.ConvertToPurchaseOrderAsync(id);

            return Ok(new
            {
                purchaseOrderId
            });
        }
    }
}