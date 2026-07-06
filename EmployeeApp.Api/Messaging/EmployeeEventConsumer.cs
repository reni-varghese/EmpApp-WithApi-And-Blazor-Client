using EmployeeApp.Api.Events;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.VisualBasic;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;

namespace EmployeeApp.Api.Messaging
{
    public class EmployeeEventConsumer : BackgroundService
    {

        private  IConnection _connection;
        private  IChannel _channel;
        private readonly ILogger<EmployeeEventConsumer> _logger;
        private readonly IConfiguration _config;

        public EmployeeEventConsumer(ILogger<EmployeeEventConsumer> logger,
            IConfiguration config
            )
        {
            _logger = logger;
            _config = config;
        }

        public override async Task StartAsync(CancellationToken cancellationToken)
        {
            var rabbitConfig = _config.GetSection("RabbitMq");

            var factory = new ConnectionFactory
            {
                HostName = rabbitConfig["HostName"]!,
                Port = int.Parse(rabbitConfig["Port"]!),
                UserName=rabbitConfig["UserName"]!,
                Password=rabbitConfig["Password"]!,
                VirtualHost = rabbitConfig["VirtualHost"]!

            };
            _connection = await factory.CreateConnectionAsync();
            _channel = await _connection.CreateChannelAsync();
            _logger.LogInformation("Hosting service Started in the Background++++++++++++++++++++++++++++");


            await base.StartAsync(cancellationToken);
        }


        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {

            var queueName = _config.GetSection("RabbitMq")["EmployeeQueue"];

            await _channel.QueueDeclareAsync(
                queue: queueName!,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null,
                cancellationToken:stoppingToken

                );

            var consumer = new AsyncEventingBasicConsumer(_channel);
            consumer.ReceivedAsync += async (sender, eventArgs) =>
            {

                var body = eventArgs.Body.ToArray();
                var message = Encoding.UTF8.GetString(body);
                var empEvent = JsonSerializer.Deserialize<EmployeeEvent>(message);
                _logger.LogInformation(empEvent?.EventType);
            

                _logger.LogInformation("Event {Type} : {Id}, {Name}, {Time}========================================",
                    empEvent.EventType,
                    empEvent.EmployeeId,
                    empEvent.EmployeeName,
                    empEvent.OccurredAt


                    );

                await _channel.BasicAckAsync(eventArgs.DeliveryTag, multiple: false);



            };

            await _channel.BasicConsumeAsync(
                queue: queueName!,
                autoAck: false,
                consumer: consumer,
                cancellationToken: stoppingToken

                );

            await Task.Delay(Timeout.Infinite, stoppingToken);



                

        }

        public override async Task StopAsync(CancellationToken cancellationToken)
        {

            _logger.LogInformation("Hosting Service stopping.......");
            if (_channel != null) await _channel.CloseAsync();
            if (_connection != null) await _connection.CloseAsync();
            await base.StopAsync(cancellationToken);
        }
    }
}
