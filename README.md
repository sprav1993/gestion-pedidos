# Gestión de pedidos

Aplicación pequeña en .NET 10 y Angular 22 para registrar y consultar pedidos. Muestra dos problemas comunes en sistemas de pago: **no duplicar una operación cuando se reintenta** y **no mostrar datos de otro cliente**.

## Ejecutar en local

Requiere el SDK de .NET 10 y Node.js 24.15 o superior (también sirve 22.22.3 o superior de la rama 22). No necesita SQL Server.

```
# Terminal 1: API en http://localhost:5225
cd backend/src/OrdersApi
dotnet run

# Terminal 2: pantalla en http://localhost:4200
cd frontend
npm ci
npm start
```

Sin configuración, la API usa el **modo demo**: base SQLite local, datos ficticios e ingreso eligiendo un cliente.

## Ejecutar con Docker

Levanta la misma imagen que se despliega, en `http://localhost:8080`. Copie `.env.example` como `.env`, complete los valores y ejecute:

```
docker compose up --build
```

## Pruebas

```
cd backend && dotnet test       # 19 pruebas
cd frontend && npm test         # 11 pruebas
```

Las pruebas de la API usan SQLite. Para correrlas en SQL Server, defina `TEST_SQLSERVER` con una cadena de conexión a un servidor de desarrollo.

## Estructura

| Carpeta | Contenido |
|---|---|
| `backend/src/OrdersApi` | API: `Orders`, `Data`, `Security` y `Demo` |
| `backend/sql` | Tablas de la API |
| `backend/tests/OrdersApi.Tests` | Pruebas de integración |
| `frontend/src/app` | Angular: `core` (sesión), `login` y `orders` |

## API

| Solicitud | Respuestas |
|---|---|
| `POST /api/orders` con `Idempotency-Key` | 201 creado o repetido, 400, 409 referencia duplicada, 422 clave usada con otros datos |
| `GET /api/customers/{id}/orders` | 200, 400, 401 sin token válido, 404 si el cliente no es el del token |

## Usar SQL Server

Cree las tablas con `backend/sql/create-orders-schema.sql` y guarde la conexión fuera del código:

```
cd backend/src/OrdersApi
dotnet user-secrets set "ConnectionStrings:Orders" "Server=localhost;Database=OrdersDev;Trusted_Connection=True;TrustServerCertificate=True"
```

La base queda vacía: los datos ficticios solo se cargan en SQLite.

## Ramas y despliegue continuo

| Rama | Uso |
|---|---|
| `main` | Lo que está publicado |
| `develop` | Integración de los cambios terminados |
| `feature/...` | Un cambio; nace de `develop` y vuelve por pull request |

`.github/workflows/ci.yml` corre en cada pull request y en cada cambio de `main` y `develop`: compila y prueba la API contra SQL Server, prueba y compila el frontend, construye la imagen y comprueba que arranca. Render despliega `main` solo si todo termina bien.

## Desplegar la demo

`Dockerfile` genera una sola imagen: la API entrega también el Angular compilado. `render.yaml` la describe para Render. Fuera de Development el modo demo está apagado; para encenderlo se exige `Demo__AccessCode`, de al menos 10 caracteres. `/health` indica si la app está en marcha.

| Variable | Para qué sirve | Dónde vive |
|---|---|---|
| `Demo__AccessCode` | Código para entrar a la demo | Render; en local, `.env` |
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
| Tablas y columnas | PascalCase, tablas en plural | `Orders.CustomerId` |
| Índices y claves | `PK_`, `FK_`, `IX_` | `IX_Orders_CustomerId_Reference` |
| Variables de entorno | `Sección__Clave` en .NET; `MAYUSCULAS` en `.env` | `Demo__AccessCode`, `JWT_KEY` |
| Ramas | `tipo/descripcion-corta` | `feature/date-filter`, `fix/order-total` |
| Commits | [Conventional Commits](https://www.conventionalcommits.org/es/) | `feat: agregar filtro por fecha` |

`backend/.editorconfig` define las reglas de C# y GitHub Actions rechaza los cambios que no las cumplen.

## Decisiones

- **La base de datos decide los duplicados** con una restricción `UNIQUE`; pedido y clave de idempotencia se guardan en la misma transacción.
- **El navegador conserva la clave** mientras no haya respuesta definitiva, así un reintento no duplica.
- **404 en lugar de 403** al pedir datos ajenos, para no revelar si existen.
- **Organización por función**, sin capas adicionales: son dos operaciones.

## Límites conocidos

- El ingreso es de demostración; un sistema real usaría un proveedor de identidad.
- Las claves de idempotencia no se depuran.
- El proceso en segundo plano supone una sola instancia de la API.
