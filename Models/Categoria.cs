using AlquilerRopa.Data;

namespace AlquilerRopa.Models;

// Categorías personalizables: camisas, pantalones, zapatos, vestidos de matrimonio, quinceañero, etc.
public class Categoria : IEntidadConId
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
}
