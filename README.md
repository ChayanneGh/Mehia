# Mehia API

API REST del taller de carpintería **Mehia**, construida con .NET 11, ASP.NET Core, Entity Framework Core y PostgreSQL. Expone la gestión de catálogo, clientes/proveedores/usuarios, inventario, cotizaciones, pedidos, facturación, pagos y cierres fiscales, además de un catálogo público para la web.

## Requisitos

- [.NET 11 SDK](https://dotnet.microsoft.com/download)
- PostgreSQL 14 o superior (probado con PostgreSQL 19)

## Configuración

### 1. Base de datos

Cree la base de datos `DB_Mehia` (o el nombre que prefiera) y aplique los scripts de `Mehia.Infrastructure/Data/` **en este orden** sobre una base creada a partir del modelo de EF Core:

```powershell
psql -h localhost -U postgres -d DB_Mehia -f Mehia.Infrastructure/Data/00_inspect_domain_values.sql
psql -h localhost -U postgres -d DB_Mehia -f Mehia.Infrastructure/Data/UtcTimestampsMigration.sql
psql -h localhost -U postgres -d DB_Mehia -f Mehia.Infrastructure/Data/BusinessRulesMigration.sql
```

> `UtcTimestampsMigration.sql` corrige los defaults y datos semilla para guardar UTC *wall-clock* en columnas `timestamp without time zone` (revisar `seed_timestamp` antes de ejecutarlo en una BD existente). `BusinessRulesMigration.sql` instala los triggers y restricciones de stock, pagos, facturas y cierres fiscales; es idempotente.

### 2. User secrets (desarrollo)

`Mehia.Api` usa [User Secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets) para no versionar credenciales ni la clave JWT. El `UserSecretsId` está en `Mehia.Api/Mehia.Api.csproj`:

```powershell
dotnet user-secrets set --project Mehia.Api "ConnectionStrings:MehiaDatabase" "Host=localhost;Port=5432;Database=DB_Mehia;Username=postgres;Password=TU_PASSWORD"
dotnet user-secrets set --project Mehia.Api "Jwt:Key" "ClaveSecretaDeAlMenos32CaracteresParaFirmarJWT2026!"
```

`appsettings.json` contiene valores de desarrollo sin contraseña (`Jwt:Key` vacía). En Development, si `Jwt:Key` no está configurada, la API genera una clave efímera y registra una advertencia (los tokens se invalidan al reiniciar). En otros entornos, `Jwt:Key` con al menos 32 caracteres es obligatoria.

Los orígenes CORS permitidos se configuran en `Cors:AllowedOrigins` (`appsettings.json`); por defecto incluyen los puestos locales de Vite, React, Angular y la propia API.

### 3. Ejecutar

```powershell
dotnet build Mehia.slnx
dotnet run --project Mehia.Api
```

- HTTP: `http://localhost:5226`
- HTTPS: `https://localhost:7025` (ver `Mehia.Api/Properties/launchSettings.json`)
- OpenAPI JSON: `http://localhost:5226/openapi/v1.json` (solo Development)
- **Scalar UI**: `http://localhost:5226/scalar/v1` (solo Development)

## Autenticación y autorización

- `POST /api/auth/login` devuelve `accessToken` (JWT Bearer) y `refreshToken` de un solo uso.
- `POST /api/auth/refresh` rota el refresh token; `POST /api/auth/logout` lo revoca.
- Reintentos fallidos de login: bloqueo temporal (`423 Locked`) y límite de tasa por IP (`429 Too Many Requests`).
- Roles configurados en `Authorization:AdminRoles` y `Authorization:StaffRoles`:
  - **Staff**: operación del taller (catálogo, clientes, materiales, compras, cotizaciones, pedidos, facturas, pagos).
  - **Admin**: además, usuarios, roles, proveedores y mutaciones del catálogo.
  - **Anónimo**: únicamente `GET /api/public/catalog-products`, `GET /api/public/catalog-products/{id}` y los endpoints de `/api/auth`.
- Todos los listados devuelven `PagedResult<T>`: `{ "items": [...], "page": 1, "pageSize": 20, "totalCount": 0, "totalPages": 0 }`.

### Paginación y filtros

Todos los endpoints de listado aceptan `?page=1&pageSize=20` (`pageSize` máximo 200) y filtros específicos:

| Endpoint | Filtros |
| --- | --- |
| `/api/public/catalog-products` | solo `visibleOnWeb = true` |
| `/api/catalog-products`, `/api/work-types` | — |
| `/api/roles`, `/api/clientes`, `/api/materiales` | — |
| `/api/usuarios`, `/api/proveedores` | `active`, `roleId` (usuarios) |
| `/api/compras-materiales` | `supplierId`, `desde`, `hasta` |
| `/api/detalles-compra` / `/api/compras-materiales/{purchaseId}/detalles` | **`purchaseId` obligatorio**, `materialId` |
| `/api/cotizaciones`, `/api/pedidos` | `clientId`, `status`, `desde`, `hasta` |
| `/api/pedido-avances` / `/api/pedidos/{orderId}/avances` | **`orderId` obligatorio** |
| `/api/pedido-materiales` / `/api/pedidos/{orderId}/materiales` | **`orderId` obligatorio**, `materialId` |
| `/api/facturas` | `orderId`, `status`, `desde`, `hasta` |
| `/api/pagos` | `invoiceId`, `desde`, `hasta` |
| `/api/cierres-fiscales` | `desde`, `hasta` |

Los listados de líneas hijas sin el identificador del padre devuelven `400 Bad Request`, evitando recorridos completos de tabla.

### Fechas y errores

- Las fechas se intercambian como `DateTimeOffset` y se almacenan en UTC (`timestamp without time zone`) mediante convertidores EF Core. En los DTOs de actualización, los campos de fecha son anulables: si se omiten en el JSON, conservan el valor original.
- `ApiExceptionHandler` devuelve `ProblemDetails`: `404` no encontrado, `400` regla de negocio/validación, `409` conflicto (unicidad, dependencias, stock insuficiente, sobrepago, concurrencia), `401`/`403` autenticación/autorización.

## Pruebas

```powershell
dotnet test Mehia.slnx
```

Las pruebas unitarias (EF Core InMemory) se ejecutan siempre: paginación y filtros, login (éxito, clave incorrecta, usuario inactivo, bloqueo, rotación de refresh token), preservación de fechas en `PUT`, conflictos de unicidad y borrado con dependencias, y conversión UTC.

Las pruebas de integración con PostgreSQL real se activan con una cadena de conexión a una instancia de pruebas (puede ser un contenedor/Testcontainers o una instancia local). **Cada ejecución crea y elimina su propia base de datos aislada**; nunca modifica `DB_Mehia`:

```powershell
$env:MEHIA_TEST_PG_CONNECTION = "Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=TU_PASSWORD"
dotnet test Mehia.slnx
```

Estas pruebas verifican los tipos de columna de fecha sin desplazamiento por zona horaria, los índices únicos y traducción de `SQLSTATE`, los borrados con dependencias y la concurrencia de pagos y stock sobre los triggers reales.

## Herramientas EF Core

`Microsoft.EntityFrameworkCore.Design` y `Tools` están referenciados únicamente en `Mehia.Api` (proyecto de arranque), por lo que los comandos `dotnet ef` deben apuntar a él:

```powershell
dotnet ef migrations add NombreMigracion --project Mehia.Infrastructure --startup-project Mehia.Api
dotnet ef database update --project Mehia.Infrastructure --startup-project Mehia.Api
```

## Colección HTTP

`Mehia.Api/Mehia.Api.http` contiene ejemplos ejecutables desde Visual Studio / Rider / VS Code (REST Client) para login, refresh, catálogo público e interno y los principales recursos con paginación y filtros.
