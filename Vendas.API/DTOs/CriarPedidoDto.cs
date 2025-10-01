using System.ComponentModel.DataAnnotations;

namespace Vendas.API.DTOs
{
    public class CriarPedidoDto
    {
        [Required]
        public int ProdutoId { get; set; }

        [Required]
        [Range(1, int.MaxValue)]
        public int Quantidade { get; set; }
    }
}