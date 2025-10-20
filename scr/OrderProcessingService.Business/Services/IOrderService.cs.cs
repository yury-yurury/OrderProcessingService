using OrderProcessingService.Contracts.Dtos;

namespace OrderProcessingService.Business.Services;

public interface IOrderService
{
    Task<OrderAcceptedDto> SubmitAsync(OrderCreateDto dto, CancellationToken ct);
    Task<long> GetProcessedCountAsync(CancellationToken ct);
}
