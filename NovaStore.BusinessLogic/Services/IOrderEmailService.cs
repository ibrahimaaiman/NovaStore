using NovaStore.DataAccess.Models;

namespace NovaStore.BusinessLogic.Services;

public interface IOrderEmailService
{
    Task SendConfirmationAsync(Order order, string email);

    Task SendDeliveryConfirmationAsync(Order order, string email);
}
