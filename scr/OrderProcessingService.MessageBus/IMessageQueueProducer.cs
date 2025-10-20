namespace OrderProcessingService.MessageBus;

public interface IMessageQueueProducer
{
    void Enqueue(int orderId);
}
