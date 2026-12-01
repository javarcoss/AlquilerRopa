# AlquilerRopa

Aplicación web para administrar el inventario y el alquiler de prendas de una boutique. Incluye gestión de clientes, reservas, alquileres, devoluciones, pagos, calendario y reportes. También permite importar el inventario desde Excel y descargar una plantilla.

## Tecnologías

- C#, .NET 8, ASP.NET Core y Blazor Server.
- MySQL, Entity Framework Core y Pomelo.
- ClosedXML para archivos Excel.

## Configuración local

Instala el SDK de .NET 8 y configura un servidor MySQL local. Crea una base vacía llamada `alquiler_ropa` y un usuario de base de datos con permisos para aplicar migraciones y operar sobre ella.

Desde PowerShell, en la raíz del repositorio, configura la conexión y las credenciales iniciales. Sustituye los valores de ejemplo antes de ejecutar. La contraseña inicial debe tener 8 caracteres alfanuméricos y el código de confirmación debe tener 4 dígitos.

```powershell
$env:ConnectionStrings__DefaultConnection = 'Server=localhost;Port=3306;Database=alquiler_ropa;User=TU_USUARIO;Password=TU_CLAVE_MYSQL;'
$env:AdminInicial__Password = 'TUCLAVE8'
$env:AdminInicial__CodigoConfirmacion = '0000'
```

Usa la misma terminal para restaurar, aplicar las migraciones e iniciar la aplicación. Si ya tienes `dotnet ef` 8 instalado, omite la línea de instalación.

```powershell
dotnet restore AlquilerRopa.csproj
dotnet tool install --global dotnet-ef --version 8.0.13
dotnet ef database update --project AlquilerRopa.csproj
dotnet run --project AlquilerRopa.csproj --launch-profile http
```

Abre `http://localhost:5150` e inicia sesión con el usuario `admin` y la contraseña configurada. El primer arranque crea el administrador y las categorías de ejemplo. Después puedes retirar de la terminal las variables de la contraseña inicial y del código de confirmación. La cadena de conexión sigue siendo necesaria para iniciar la aplicación.

## Estructura

- `Components/Pages` contiene los módulos de administración.
- `Pages` contiene el formulario de inicio de sesión.
- `Services` contiene la lógica de negocio y de autenticación.
- `Data` y `Migrations` contienen el acceso a datos y el esquema de MySQL.
- `wwwroot` contiene estilos, archivos estáticos y la plantilla de inventario.

La base local, los respaldos y las credenciales se configuran fuera de Git.
