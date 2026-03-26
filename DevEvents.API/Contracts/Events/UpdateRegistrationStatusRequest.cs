using DevEvents.Domain;

namespace DevEvents.API.Contracts.Events;

public class UpdateRegistrationStatusRequest
{
    public RegistrationStatus Status { get; set; }
}
