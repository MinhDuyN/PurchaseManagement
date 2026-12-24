using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PurchaseManagement.Core.Interfaces.Services;
using PurchaseManagement.Shared.DTOs.GoodsReceipt;

namespace PurchaseManagement.API.Controllers
{
    [Route("api/goods-receipts")]
    [ApiController]
    [Authorize]
    public class GoodsReceiptController : Controller
    {
        private readonly IGoodsReceiptService _goodsReceiptService;

        public GoodsReceiptController(
            IGoodsReceiptService goodsReceiptService)
        {
            _goodsReceiptService = goodsReceiptService;
        }

        // POST: api/goods-receipts
        [HttpPost]
        [Authorize(Roles = "Admin,PurchaseManager,Buyer,Warehouse")]
        public async Task<IActionResult> Create(
            [FromBody] CreateGoodsReceiptRequest request)
        {
            var goodsReceiptId =
                await _goodsReceiptService.CreateAsync(request);

            return StatusCode(
                StatusCodes.Status201Created,
                new
                {
                    goodsReceiptId
                });
        }

        // GET: api/goods-receipts
        [HttpGet]
        [Authorize(Roles = "Admin,PurchaseManager,Buyer,Warehouse,Viewer")]
        public async Task<IActionResult> GetAll(
            [FromQuery] GoodsReceiptFilterRequest request)
        {
            var result =
                await _goodsReceiptService.GetAllAsync(request);

            return Ok(result);
        }

        // GET: api/goods-receipts/{id}
        [HttpGet("{id:int}")]
        [Authorize(Roles = "Admin,PurchaseManager,Buyer,Warehouse,Viewer")]
        public async Task<IActionResult> GetById(int id)
        {
            var result =
                await _goodsReceiptService.GetByIdAsync(id);

            return Ok(result);
        }

        // GET: api/goods-receipts/pending-qc
        [HttpGet("pending-qc")]
        [Authorize(Roles = "Admin,PurchaseManager,Warehouse")]
        public async Task<IActionResult> GetPendingQC()
        {
            var result =
                await _goodsReceiptService.GetPendingQCAsync();

            return Ok(result);
        }

        // PUT: api/goods-receipts/{id}/qc
        [HttpPut("{id:int}/qc")]
        [Authorize(Roles = "Warehouse")]
        public async Task<IActionResult> SubmitQC(
            int id,
            [FromBody] SubmitGoodsReceiptQCRequest request)
        {
            await _goodsReceiptService.SubmitQCAsync(id, request);

            return NoContent();
        }

        // PUT: api/goods-receipts/{id}/reverse
        [HttpPut("{id:int}/reverse")]
        [Authorize(Roles = "Warehouse")]
        public async Task<IActionResult> Reverse(
            int id,
            [FromBody] ReverseGoodsReceiptRequest request)
        {
            await _goodsReceiptService.ReverseAsync(id, request);

            return NoContent();
        }

        // GET: api/goods-receipts/{id}/history
        [HttpGet("{id:int}/history")]
        [Authorize(Roles = "Admin,PurchaseManager,Buyer,Warehouse,Viewer")]
        public async Task<IActionResult> GetHistory(int id)
        {
            var result = await _goodsReceiptService.GetHistoryAsync(id);

            return Ok(result);
        }

        // PUT: api/goods-receipts/{id}/update-stock
        [HttpPut("{id:int}/update-stock")]
        [Authorize(Roles = "Warehouse")]
        public async Task<IActionResult> UpdateStock(int id)
        {
            await _goodsReceiptService.UpdateStockAsync(id);

            return NoContent();
        }
    }
}
