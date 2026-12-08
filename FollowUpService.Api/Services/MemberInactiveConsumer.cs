using System.Text;
using System.Text.Json;
using FollowUpService.Api.Models;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace FollowUpService.Api.Services;

public record MedlemBlevInaktivEvent(Guid MemberId, int InactiveDays);

public class MemberInactiveConsumer(
    IConfiguration configuration,
    IServiceScopeFactory scopeFactory,
    IFollowUpStore store,
    ILogger<MemberInactiveConsumer> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!configuration.GetValue<bool>("RabbitMq:Enabled"))
        {
            logger.LogInformation("RabbitMQ-consumer er slået fra i konfigurationen.");
            return;
        }

        var hostName = configuration["RabbitMq:HostName"] ?? "localhost";
        var queueName = configuration["RabbitMq:QueueName"] ?? "medlem-blev-inaktiv";

        var factory = new ConnectionFactory { HostName = hostName };
        await using var connection = await factory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await channel.QueueDeclareAsync(
            queue: queueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            try
            {
                var json = Encoding.UTF8.GetString(ea.Body.ToArray());
                var evt = JsonSerializer.Deserialize<MedlemBlevInaktivEvent>(
                    json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (evt is not null)
                {
                    using var scope = scopeFactory.CreateScope();
                    var memberClient = scope.ServiceProvider.GetRequiredService<IMemberServiceClient>();
                    var member = await memberClient.GetMemberAsync(evt.MemberId, stoppingToken);

                    if (member is null)
                    {
                        logger.LogWarning("Medlem {MemberId} blev ikke fundet i MemberService.", evt.MemberId);
                    }
                    else if (!member.HasConsent)
                    {
                        logger.LogInformation("Medlem {MemberId} har ikke givet samtykke. Ingen opfølgning oprettet.", evt.MemberId);
                    }
                    else
                    {
                        store.Add(new FollowUpCase
                        {
                            MemberId = member.Id,
                            TrainerId = member.TrainerId,
                            InactiveDays = evt.InactiveDays
                        });
                        logger.LogInformation("Oprettede opfølgningssag for medlem {MemberId} hos træner {TrainerId}.", member.Id, member.TrainerId);
                    }
                }

                await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Fejl ved behandling af MedlemBlevInaktiv-hændelse.");
            }
        };

        await channel.BasicConsumeAsync(queue: queueName, autoAck: false, consumer: consumer, cancellationToken: stoppingToken);

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}