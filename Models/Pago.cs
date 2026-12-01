namespace AlquilerRopa.Models;
public class Pago
{
    public int Id { get; set; }
    public int AlquilerId { get; set; }
    public decimal Monto { get; set; }
    public DateTime Fecha { get; set; }
    public string Metodo { get; set; } = "";
    public string Usuario { get; set; } = "";
}
