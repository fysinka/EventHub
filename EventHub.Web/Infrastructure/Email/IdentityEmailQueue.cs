using System.Threading.Channels;

namespace EventHub.Web.Infrastructure.Email;

public sealed class IdentityEmailQueue(IServiceScopeFactory scopeFactory, ILogger<IdentityEmailQueue> logger)
    : BackgroundService
{
    private readonly Channel<IdentityEmailRequest> messages = Channel.CreateBounded<IdentityEmailRequest>(
        new BoundedChannelOptions(32) { SingleReader = true, FullMode = BoundedChannelFullMode.Wait });

    public void Enqueue(IdentityEmailRequest message)
    {
        if (!messages.Writer.TryWrite(message))
        {
            logger.LogWarning("The EventHub Identity email queue is full.");
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var message in messages.Reader.ReadAllAsync(stoppingToken))
        {
            using var scope = scopeFactory.CreateScope();
            var sender = scope.ServiceProvider.GetRequiredService<ResendEmailSender>();
            await sender.SendAsync(message, stoppingToken);
        }
    }
}
