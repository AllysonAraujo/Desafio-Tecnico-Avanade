using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Vendas.API.Data;
using Vendas.API.DTOs;
using Vendas.API.Models;
using Vendas.API.Services;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using System.Net.Http.Headers;

namespace Vendas.API.Controllers
{
    public class ProdutoDto
    {
        public int Id { get; set; }
        public string Nome { get; set; } = string.Empty;
        public decimal Preco { get; set; }
        public int QuantidadeEmEstoque { get; set; }
    }

    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class PedidosController : ControllerBase
    {
        private readonly VendasContext _context;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IRabbitMQProducer _rabbitMQProducer;
        private readonly IConfiguration _configuration;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public PedidosController(
            VendasContext context, 
            IHttpClientFactory httpClientFactory, 
            IRabbitMQProducer rabbitMQProducer, 
            IConfiguration configuration, 
            IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _httpClientFactory = httpClientFactory;
            _rabbitMQProducer = rabbitMQProducer;
            _configuration = configuration;
            _httpContextAccessor = httpContextAccessor;
        }

        /// <summary>
        /// Obtém a lista de todos os pedidos realizados.
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Pedido>>> GetPedidos()
        {
            return await _context.Pedidos.ToListAsync();
        }

        /// <summary>
        /// Cria um novo pedido, validando o estoque antes da confirmação.
        /// </summary>
        /// <param name="criarPedidoDto">Dados do pedido a ser criado.</param>
        [HttpPost]
        public async Task<ActionResult<Pedido>> CriarPedido(CriarPedidoDto criarPedidoDto)
        {
            var estoqueApiUrl = _configuration["ServiceUrls:EstoqueAPI"];
            var httpClient = _httpClientFactory.CreateClient();
            
            var token = _httpContextAccessor.HttpContext?.Request.Headers["Authorization"].ToString();
            if (!string.IsNullOrEmpty(token))
            {
                httpClient.DefaultRequestHeaders.Add("Authorization", token);
            }

            HttpResponseMessage response;

            try
            {
                response = await httpClient.GetAsync($"{estoqueApiUrl}/api/produtos/{criarPedidoDto.ProdutoId}");
            }
            catch (Exception ex)
            {
                return StatusCode(503, new { message = "Serviço de Estoque indisponível.", error = ex.Message });
            }

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                    return NotFound(new { message = "Produto não encontrado no estoque." });
                
                return StatusCode((int)response.StatusCode, new { message = "Erro ao comunicar com o serviço de estoque.", details = await response.Content.ReadAsStringAsync() });
            }

            var content = await response.Content.ReadAsStringAsync();
            var produto = JsonSerializer.Deserialize<ProdutoDto>(content, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (produto == null || produto.QuantidadeEmEstoque < criarPedidoDto.Quantidade)
            {
                return BadRequest(new { message = "Quantidade em estoque insuficiente." });
            }

            var pedido = new Pedido
            {
                ProdutoId = criarPedidoDto.ProdutoId,
                Quantidade = criarPedidoDto.Quantidade,
                DataPedido = DateTime.UtcNow,
                Status = "Confirmado",
                ValorTotal = produto.Preco * criarPedidoDto.Quantidade 
            };

            _context.Pedidos.Add(pedido);
            await _context.SaveChangesAsync();

            var mensagemVenda = new { ProdutoId = pedido.ProdutoId, Quantidade = pedido.Quantidade };
            _rabbitMQProducer.PublishVenda(mensagemVenda);

            return CreatedAtAction(nameof(GetPedidos), new { id = pedido.Id }, pedido);
        }
    }
}