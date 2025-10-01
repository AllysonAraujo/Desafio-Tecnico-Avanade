using System.Text;
using System.Text.Json;
using RabbitMQ.Client;

namespace Vendas.API.Services
{
    public interface IRabbitMQProducer
    {
        void PublishVenda(object message);
    }

    /// <summary>
    /// Serviço responsável por publicar mensagens de venda na fila do RabbitMQ.
    /// </summary>
    public class RabbitMQProducer : IRabbitMQProducer, IDisposable
    {
        private readonly IConnection? _connection;
        private readonly IModel? _channel;
        private readonly string _queueName;
        private readonly ILogger<RabbitMQProducer> _logger;

        public RabbitMQProducer(IConfiguration configuration, ILogger<RabbitMQProducer> logger)
        {
            _logger = logger;
            _queueName = configuration["RabbitMQ:Queue"] ?? "vendas-queue";
            try
            {
                var factory = new ConnectionFactory { HostName = configuration["RabbitMQ:Host"] };
                _connection = factory.CreateConnection();
                _channel = _connection.CreateModel();
                _channel.QueueDeclare(queue: _queueName, durable: true, exclusive: false, autoDelete: false, arguments: null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Não foi possível conectar ao RabbitMQ Producer.");
                _connection = null;
                _channel = null;
            }
        }

        public void PublishVenda(object message)
        {
            if (_channel == null || _connection == null || !_connection.IsOpen)
            {
                _logger.LogWarning("Não foi possível publicar: a conexão com o RabbitMQ não está aberta.");
                return;
            }

            try
            {
                var jsonString = JsonSerializer.Serialize(message);
                var body = Encoding.UTF8.GetBytes(jsonString);

                _channel.BasicPublish(exchange: "", routingKey: _queueName, basicProperties: null, body: body);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao publicar mensagem no RabbitMQ.");
            }
        }

        public void Dispose()
        {
            try
            {
                _channel?.Close();
                _connection?.Close();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao fechar conexão com RabbitMQ.");
            }
        }
    }
}