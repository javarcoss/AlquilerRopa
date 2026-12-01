using System.Text.Json;

namespace AlquilerRopa.Data;

// Almacén genérico que persiste una lista de entidades en un archivo JSON dentro de App_Data.
// No requiere ningún paquete NuGet externo ni motor de base de datos: funciona 100% offline.
public class JsonFileStore<T> where T : class, IEntidadConId
{
    private readonly string _rutaArchivo;
    private readonly SemaphoreSlim _semaforo = new(1, 1);
    private static readonly JsonSerializerOptions _opciones = new() { WriteIndented = true };

    public JsonFileStore(string nombreArchivo, IWebHostEnvironment entorno)
    {
        var carpetaDatos = Path.Combine(entorno.ContentRootPath, "App_Data");
        Directory.CreateDirectory(carpetaDatos);
        _rutaArchivo = Path.Combine(carpetaDatos, nombreArchivo);

        if (!File.Exists(_rutaArchivo))
        {
            File.WriteAllText(_rutaArchivo, "[]");
        }
    }

    public async Task<List<T>> ObtenerTodosAsync()
    {
        await _semaforo.WaitAsync();
        try
        {
            return await LeerListaAsync();
        }
        finally
        {
            _semaforo.Release();
        }
    }

    public async Task<T?> ObtenerPorIdAsync(int id)
    {
        var lista = await ObtenerTodosAsync();
        return lista.FirstOrDefault(x => x.Id == id);
    }

    public async Task<T> AgregarAsync(T entidad)
    {
        await _semaforo.WaitAsync();
        try
        {
            var lista = await LeerListaAsync();
            entidad.Id = lista.Count == 0 ? 1 : lista.Max(x => x.Id) + 1;
            lista.Add(entidad);
            await EscribirListaAsync(lista);
            return entidad;
        }
        finally
        {
            _semaforo.Release();
        }
    }

    public async Task ActualizarAsync(T entidad)
    {
        await _semaforo.WaitAsync();
        try
        {
            var lista = await LeerListaAsync();
            var indice = lista.FindIndex(x => x.Id == entidad.Id);
            if (indice >= 0)
            {
                lista[indice] = entidad;
            }
            await EscribirListaAsync(lista);
        }
        finally
        {
            _semaforo.Release();
        }
    }

    public async Task EliminarAsync(int id)
    {
        await _semaforo.WaitAsync();
        try
        {
            var lista = await LeerListaAsync();
            lista.RemoveAll(x => x.Id == id);
            await EscribirListaAsync(lista);
        }
        finally
        {
            _semaforo.Release();
        }
    }

    // --- Métodos internos: NO adquieren el semáforo (evita interbloqueos con los métodos públicos) ---

    private async Task<List<T>> LeerListaAsync()
    {
        var json = await File.ReadAllTextAsync(_rutaArchivo);
        if (string.IsNullOrWhiteSpace(json)) return new List<T>();
        return JsonSerializer.Deserialize<List<T>>(json, _opciones) ?? new List<T>();
    }

    private async Task EscribirListaAsync(List<T> lista)
    {
        var json = JsonSerializer.Serialize(lista, _opciones);
        await File.WriteAllTextAsync(_rutaArchivo, json);
    }
}
