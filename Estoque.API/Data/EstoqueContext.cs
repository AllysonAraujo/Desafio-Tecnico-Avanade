using Microsoft.EntityFrameworkCore;
using Estoque.API.Models;

namespace Estoque.API.Data
{
    public class EstoqueContext : DbContext
    {
        public EstoqueContext(DbContextOptions<EstoqueContext> options) : base(options) { }

        public DbSet<Produto> Produtos { get; set; }
    }
}