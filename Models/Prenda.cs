using AlquilerRopa.Data;

namespace AlquilerRopa.Models;

public class Prenda : IEntidadConId
{
    public int Id { get; set; }
    public string Codigo { get; set; } = "";           // Código/SKU autogenerado
    public string Nombre { get; set; } = "";
    public int CategoriaId { get; set; }
    public string Talla { get; set; } = "";
    public string Tipo { get; set; } = "";              // Subtipo libre, ej: "Vestido de novia"
    public string Color { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public decimal PrecioAlquiler { get; set; }
    public EstadoPrenda Estado { get; set; } = EstadoPrenda.Disponible;
    public DateTime FechaRegistro { get; set; } = DateTime.Now;
}
