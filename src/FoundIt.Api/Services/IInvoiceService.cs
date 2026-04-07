namespace FoundIt.Api.Services;

public interface IInvoiceService
{
    Task CreateInvoiceAsync(Guid orderId);
}
