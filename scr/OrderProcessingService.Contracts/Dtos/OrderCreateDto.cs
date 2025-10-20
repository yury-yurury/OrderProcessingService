namespace OrderProcessingService.Contracts.Dtos;

public record OrderCreateDto(int CustomerId, List<OrderItemRequestDto> Items);