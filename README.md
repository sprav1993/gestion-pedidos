# Gestión de pedidos

Aplicación pequeña en .NET 10 y Angular 22 para registrar, consultar, editar y anular pedidos. Muestra tres problemas comunes en sistemas de pago: **no duplicar una operación cuando se reintenta**, **no pisar el cambio de otra persona** y **no mostrar datos de otro cliente**.

## Ejecutar en local

Requiere el SDK de .NET 10, Node.js 24.15 o superior y PostgreSQL. La forma más simple de tener la base es Docker: copie `.env.example` como `.env`, complete los valores y ejecute `docker compose up -d db`.

```
# Terminal 1: API en http://localhost:5225
cd backend/src/OrderManagement.Api
# Solo la primera vez:
dotnet user-secrets set "ConnectionStrings:Orders" "Host=localhost;Database=orders;Username=postgres;Password=postgres"
dotnet user-secrets set "Admin:Password" "UNA_CONTRASEÑA"
dotnet user-secrets set "Demo:Password" "OTRA_CONTRASEÑA"
dotnet run

# Terminal 2: pantalla en http://localhost:4200
cd frontend
npm ci
npm start
```

Al arrancar, la API crea las tablas con migraciones de EF Core, registra al administrador y carga los datos de ejemplo.

| Usuario | Contraseña inicial | Qué hace |
|---|---|---|
| `admin` | `Admin:Password` | Crea usuarios y cambia contraseñas |
| `evaluador`, `cliente` | `Demo:Password` | Ven y registran sus propios pedidos |

Los demás usuarios se crean desde la pantalla del administrador, cada uno con su contraseña. Los datos de ejemplo están en `backend/src/OrderManagement.Infrastructure/Persistence/demo-data.sql` y se cargan una sola vez.

## Ejecutar con Docker

Levanta la misma imagen que se despliega, en `http://localhost:8080`, junto con PostgreSQL. Con el `.env` completo, ejecute:

```
docker compose up --build
```

## Pruebas

```
cd backend && dotnet test       # 48 pruebas
cd frontend && npm test         # 27 pruebas
```

Las pruebas de la API crean bases temporales en el PostgreSQL de `docker compose`. Para usar otro servidor, defina `TEST_POSTGRES` con su cadena de conexión.

## Arquitectura

El backend sigue Clean Architecture: las dependencias apuntan hacia el dominio y el compilador lo comprueba, porque cada capa es un proyecto.

```mermaid
flowchart LR
  Api --> Application
  Api --> Infrastructure
  Infrastructure --> Application
  Application --> Domain
```

| Capa (`backend/src/OrderManagement.*`) | Contenido |
|---|---|
| `Domain` | Entidades `Order`, `User` e `IdempotencyKey`. Sin dependencias |
| `Application` | Casos de uso (`OrderRegistrationService`, `OrderService`, `UserService`, `LoginService`), validaciones e interfaces |
| `Infrastructure` | Implementa esas interfaces: repositorios con EF Core y PostgreSQL, hash de contraseñas y JWT |
| `Api` | Endpoints, autorización, tarea en segundo plano y arranque |

El frontend se divide por función (`auth`, `orders`, `users`) y cada una separa sus responsabilidades:

| Carpeta (`frontend/src/app/<función>`) | Contenido |
|---|---|
| `models` | Tipos de datos |
| `data-access` | Llamadas a la API y reglas de envío |
| `features` | Pantallas y formularios que usan `data-access` |
| `ui` | Piezas visuales que solo reciben datos |

`core` contiene la sesión, los guards y el interceptor. `shared/ui`, lo visual que comparten varias funciones.

## API

| Solicitud | Respuestas |
|---|---|
| `POST /api/auth/login` | 200 con el token, 401 credenciales incorrectas, 429 demasiados intentos |
| `GET /api/users`, `POST /api/users` | 200 o 201, 400, 403 si no es administrador, 409 usuario repetido |
| `PUT /api/users/{id}/password` | 204, 400, 403, 404 |
| `POST /api/orders` con `Idempotency-Key` | 201 creado o repetido, 400, 409 referencia duplicada, 422 clave usada con otros datos |
| `GET /api/customers/{id}/orders` con `status`, `reference`, `page` y `pageSize` | 200, 400, 401 sin token válido, 404 si el cliente no es el del token |
| `GET /api/orders/{id}` | 200 con la versión, 404 si no existe o es de otro cliente |
| `PUT /api/orders/{id}` con la versión | 200, 400, 404, 409 |
| `POST /api/orders/{id}/cancel` con la versión | 200, 404, 409 |

Un 409 incluye `code`: `version_conflict` si otra persona lo cambió antes, `not_pending` si ya se procesó o anuló, y `duplicate_reference`.

## Ramas y despliegue continuo

| Rama | Uso |
|---|---|
| `main` | Lo que está publicado |
| `develop` | Integración de los cambios terminados |
| `feature/...` | Un cambio; nace de `develop` y vuelve por pull request |

`.github/workflows/ci.yml` corre en cada pull request y en cada cambio de `main` y `develop`: compila y prueba la API contra PostgreSQL, prueba y compila el frontend, construye la imagen y comprueba que arranca. Render despliega `main` solo si todo termina bien.

## Desplegar la demo

`Dockerfile` genera una sola imagen: la API entrega también el Angular compilado. `render.yaml` describe el servicio y su base PostgreSQL, que se enlazan sin copiar la cadena de conexión. Fuera de Development el modo demo está apagado; para encenderlo se definen `Demo__Enabled` y `Demo__Password`. `/health` indica si la app está en marcha.

| Variable | Para qué sirve | Dónde vive |
|---|---|---|
| `ConnectionStrings__Orders` | Conexión a PostgreSQL | La enlaza Render; en local, `user-secrets` |
| `Admin__Password` | Contraseña inicial de `admin` | Render; en local, `.env` |
| `Demo__Password` | Contraseña inicial de los usuarios de ejemplo | Render; en local, `.env` |
| `Jwt__Key` | Firma los tokens | La genera Render; en local, `.env` |

## Convenciones de nombres

El código está en inglés. Los textos de pantalla, los comentarios y la documentación, en español.

| Elemento | Convención | Ejemplo |
|---|---|---|
| Tipos y métodos de C# | PascalCase; `Async` en métodos asíncronos | `OrderProcessor`, `RegisterAsync` |
| Campos privados de C# | `_camelCase` | `_database` |
| Pruebas de C# | `Método_Escenario_Resultado` | `CreateOrder_WhenRetried_ReturnsSameResponseWithoutDuplicating` |
| Archivos de Angular | kebab-case, sin sufijo de tipo | `new-order-form.ts` |
| Clases y selectores de Angular | PascalCase y prefijo `app-` | `NewOrderForm`, `app-new-order-form` |
| Rutas de la API | Sustantivos en plural | `/api/customers/{id}/orders` |
| Tablas y columnas | snake_case, tablas en plural | `orders.customer_id` |
| Índices y claves | `pk_`, `fk_`, `ix_` | `ix_orders_customer_id_reference` |
| Variables de entorno | `Sección__Clave` en .NET; `MAYUSCULAS` en `.env` | `Demo__Password`, `JWT_KEY` |
| Ramas | `tipo/descripcion-corta` | `feature/date-filter`, `fix/order-total` |
| Commits | [Conventional Commits](https://www.conventionalcommits.org/es/) | `feat: agregar filtro por fecha` |

`backend/.editorconfig` define las reglas de C# y GitHub Actions rechaza los cambios que no las cumplen.

## Decisiones

- **La base de datos decide los duplicados** con una restricción `UNIQUE`; pedido y clave de idempotencia se guardan en la misma transacción.
- **El navegador conserva la clave** mientras no haya respuesta definitiva, así un reintento no duplica.
- **Concurrencia optimista con `xmin`**, una columna que PostgreSQL ya mantiene en cada fila. Se compara con la versión que vio el usuario.
- **Anular no borra**: el pedido conserva su historia y su referencia sigue ocupada.
- **Cinco minutos para cambiar un pedido** antes de que el proceso en segundo plano lo cierre (`OrderService.ChangeWindow`).
- **404 en lugar de 403** al pedir datos ajenos, para no revelar si existen.
- **Contraseñas con hash** (`PasswordHasher` de ASP.NET Core) y un solo mensaje de error, para no revelar qué usuarios existen.
- **PostgreSQL** en desarrollo, pruebas y despliegue: el mismo motor en todas partes y sin costo de licencia. Con EF Core, pasar a SQL Server exige cambiar el proveedor, regenerar las migraciones y adaptar `demo-data.sql`.
- **Solo el administrador crea usuarios**, y siempre como clientes: la API no permite pedir otro rol.
- **Los repositorios solo exponen lo que piden los casos de uso.** No hay repositorio genérico, mediador ni mapeadores: agregarían código sin resolver un problema de este tamaño.

## Límites conocidos

- Cada usuario depende del administrador para cambiar su contraseña. Un token ya emitido sigue vigente hasta una hora.
- Las claves de idempotencia no se depuran.
- El proceso en segundo plano supone una sola instancia de la API.
