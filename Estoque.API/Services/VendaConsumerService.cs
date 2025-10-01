using System.Text;
using System.Text.Json;
using Estoque.API.Data;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Estoque.API.Services
{
    public class VendaRealizadaDto
    {
        public int ProdutoId { get; set; }
        public int Quantidade { get; set; }
    }

    /// <summary>
    /// Serviço de background que escuta a fila de vendas no RabbitMQ
    /// para processar as atualizações de estoque.
    /// </summary>
    public class VendaConsumerService : BackgroundService
    {
        private readonly IConnection _connection;
        private readonly IModel _channel;
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<VendaConsumerService> _logger;
        private readonly string _queueName;

        public VendaConsumerService(IServiceProvider serviceProvider, IConfiguration configuration, ILogger<VendaConsumerService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
            
            var factory = new ConnectionFactory { HostName = configuration["RabbitMQ:Host"] };
            _connection = factory.CreateConnection();
            _channel = _connection.CreateModel();
            
            _queueName = configuration["RabbitMQ:Queue"] ?? "vendas-queue";
            _channel.QueueDeclare(queue: _queueName, durable: true, exclusive: false, autoDelete: false, arguments: null);
        }

        protected override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var consumer = new EventingBasicConsumer(_channel);

            consumer.Received += async (ch, ea) =>
            {
                var body = ea.Body.ToArray();
                var message = Encoding.UTF8.GetString(body);

                try
                {
                    await ProcessarVenda(message);
                    _channel.BasicAck(ea.DeliveryTag, false);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erro ao processar mensagem da fila. A mensagem será reenfileirada.");
                    _channel.BasicNack(ea.DeliveryTag, false, true);
                }
            };

            _channel.BasicConsume(queue: _queueName, autoAck: false, consumer: consumer);

            return Task.CompletedTask;
        }

        private async Task ProcessarVenda(string message)
        {
            var vendaDto = JsonSerializer.Deserialize<VendaRealizadaDto>(message);
            if (vendaDto == null) return;

            using var scope = _serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<EstoqueContext>();
            var produto = await context.Produtos.FindAsync(vendaDto.ProdutoId);

            if (produto != null)
            {
                if (produto.QuantidadeEmEstoque >= vendaDto.Quantidade)
                {
                    produto.QuantidadeEmEstoque -= vendaDto.Quantidade;
                    await context.SaveChangesAsync();
                }
                else
                {
                    _logger.LogWarning($"Venda não processada. Estoque insuficiente para o produto {vendaDto.ProdutoId}.");
                }
            }
            else
            {
                _logger.LogWarning($"Produto com ID {vendaDto.ProdutoId} não encontrado no estoque ao processar a venda.");
            }
        }

        public override void Dispose()
        {
            if (_channel.IsOpen) _channel.Close();
            if (_connection.IsOpen) _connection.Close();
            base.Dispose();
        }
    }
}