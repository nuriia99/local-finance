namespace LocalFinance.Application.Contracts.Imports;

public interface IUpdateStatusService
{
    Task<UpdateStatusDto> GetStatusAsync(DateOnly today, CancellationToken cancellationToken);
}
