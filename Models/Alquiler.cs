using AlquilerRopa.Data;

namespace AlquilerRopa.Models;

public class ItemAlquiler
{
    public int Id { get; set; }
    public int AlquilerId { get; set; }
    public int PrendaId { get; set; }

    public string NombrePrenda { get; set; } = "";
    public string Codigo { get; set; } = "";
    public decimal Precio { get; set; }
}

public class Alquiler : IEntidadConId
{
    public int Id { get; set; }

    // Datos del cliente
    public string ClienteNombre { get; set; } = "";
    public string ClienteDocumento { get; set; } = "";
    public string ClienteTelefono { get; set; } = "";
    public string ClienteDireccion { get; set; } = "";

    // Prendas alquiladas
    public List<ItemAlquiler> Items { get; set; } = new();

    // Datos financieros
    public decimal MontoTotal { get; set; }
    public decimal Abono { get; set; }

    // Fechas
    public DateTime FechaAlquiler { get; set; } = DateTime.Now;
    public DateTime FechaDevolucionPactada { get; set; }
    public DateTime? FechaDevolucionReal { get; set; }

    public EstadoAlquiler Estado { get; set; } = EstadoAlquiler.Activo;
    public string Notas { get; set; } = "";
    public string UsuarioRegistro { get; set; } = "";

    public int DiasRestantes =>
        (FechaDevolucionPactada.Date - DateTime.Today).Days;
}
