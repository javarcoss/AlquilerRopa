namespace AlquilerRopa.Data;

// Toda entidad que se guarde en un archivo JSON debe tener un Id autoincremental.
public interface IEntidadConId
{
    int Id { get; set; }
}
