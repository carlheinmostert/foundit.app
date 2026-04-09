namespace FoundIt.Api.Services;

public interface IInvoiceService
{
    Task CreateInvoiceAsync(Guid orderId);
    Task CreateInvoiceForPaymentAsync(List<Guid> orderIds);
}
