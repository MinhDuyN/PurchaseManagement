using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PurchaseManagement.Core.Interfaces.Services;

namespace PurchaseManagement.API.Controllers
{
    [Route("api/material-categories")]
    [ApiController]
    [Authorize]
    public class MaterialCategoriesController : Controller
    {
        private readonly IMaterialService _materialService;

        public MaterialCategoriesController(IMaterialService materialService)
        {
            _materialService = materialService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var result = await _materialService.GetCategoriesAsync();

            return Ok(result);
        }
    }
}
