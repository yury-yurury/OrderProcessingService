using Microsoft.AspNetCore.Mvc;
using OrderProcessingService.Business.Services;
using OrderProcessingService.Contracts.Dtos;

namespace OrderProcessingService.Controllers;

[ApiController]
[Route("[controller]/[action]")]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orders;

    public OrdersController(IOrderService orders) 
    {
        _orders = orders;
    }

    /// <summary>
    /// Submits a new order for processing.
    /// </summary>
    /// <param name="dto">The order creation data transfer object.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// Returns <see cref="OrderAcceptedDto"/> Сontaining the created order ID.
    /// </returns>
    [HttpPost]
    public async Task<ActionResult<OrderAcceptedDto>> Submit([FromBody] OrderCreateDto dto, CancellationToken ct)
    {
        try
        {
            var result = await _orders.SubmitAsync(dto, ct);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Retrieves the total number of processed orders.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The number of processed orders.</returns>
    [HttpGet]
    public async Task<ActionResult<long>> ProcessedCount(CancellationToken ct)
    {
        var processedCount = await _orders.GetProcessedCountAsync(ct);
        return Ok(processedCount);
    }
}
