# ConviTEC

Sistema de distribución de productos con cuatro sedes independientes (Liberia, Alajuela, San José y Limón) que se comunican por paso de mensajes mediante RabbitMQ. Proyecto 2 de CE1103 Algoritmos y Estructuras de Datos I, TEC.

## Requisitos

| Herramienta | Versión | Para qué |
| --- | --- | --- |
| .NET SDK | 10.0 | Compilar y ejecutar el backend |
| Docker Desktop | reciente (en Windows requiere WSL2) | Ejecutar RabbitMQ |
| Git | cualquiera | Clonar el repositorio |

## Estructura del repositorio

```
Backend/        API y lógica de cada sede (.NET 10, ASP.NET Core)
  Messaging/    Mensajería: protocolo, bus RabbitMQ y bus en memoria
  Services/     Pedidos, inventario, catálogo, entregas (Dijkstra) y ventas
  Persistence/  Lectura y escritura atómica de archivos JSON
  DataStructures/  ListaEnlazada<T> y ArbolAvl<K,V> propios
  Graphs/       Grafo de distribución
  wwwroot/      Interfaz web de cada sede
Tests/          Pruebas xUnit
Data/           Datos: rutas.json, Productos.json, InventarioInicial.json
Data/estado/    Estado guardado de cada sede (no se sube a Git)
Docs/           Documento de diseño, diagramas UML y guía de mensajería
```

## Configuración

1. Clonar y entrar al repositorio:
   ```powershell
   git clone https://github.com/ManJiNu/CoviTEC.git
   cd CoviTEC
   git checkout Development
   ```
2. Levantar RabbitMQ (una sola vez por computadora que lo aloje):
   ```powershell
   docker run -d --name rabbit -p 5672:5672 -p 15672:15672 rabbitmq:3-management
   ```
   Espere unos 30 segundos a que termine de arrancar (`docker logs rabbit --tail 5`). El panel de administración queda en http://localhost:15672 (usuario y clave `guest`, solo desde la misma computadora).
3. Configuración de mensajería: la sección `Mensajeria` de `Backend/appsettings.json` trae valores por defecto. Para datos propios de una máquina (usuario, clave, host del broker) cree `Backend/appsettings.Local.json`, que Git ignora; no suba credenciales al repositorio.

## Compilación

```powershell
dotnet build Backend/Backend.csproj
```

## Ejecución

Cada sede es una instancia distinta, con su código y su puerto. En una terminal por sede:

```powershell
dotnet run --project Backend -- --Mensajeria:SedeLocal=Alajuela --urls http://localhost:5001
dotnet run --project Backend -- --Mensajeria:SedeLocal=SanJose  --urls http://localhost:5002
dotnet run --project Backend -- --Mensajeria:SedeLocal=Liberia  --urls http://localhost:5003
dotnet run --project Backend -- --Mensajeria:SedeLocal=Limon    --urls http://localhost:5004
```

Cada sede imprime `conectando a RabbitMQ` y luego `conectada`. Para verificar:

```powershell
Invoke-RestMethod http://localhost:5001/health
Invoke-RestMethod http://localhost:5001/api/sede
```

### Registrar un pedido

```powershell
$cuerpo = '{"destino":"Cañas","lineas":[{"codigo":"A001","cantidad":7},{"codigo":"A002","cantidad":12}]}'
Invoke-RestMethod -Method Post -Uri http://localhost:5001/api/pedidos -ContentType "application/json" -Body $cuerpo
```

Responde 200 si el pedido se acepta y 422 con el motivo si se rechaza o cancela.

### Dos o más computadoras

RabbitMQ corre en una sola máquina y las demás se conectan a ella por red local. Cree un usuario en el broker (`guest` no sirve desde otra máquina), abra el puerto 5672 en el firewall y arranque las sedes remotas con `--Mensajeria:Host=<IP del broker>`, `--Mensajeria:Usuario` y `--Mensajeria:Contrasena`. El procedimiento completo está en [Docs/Mensajeria-RabbitMQ.md](Docs/Mensajeria-RabbitMQ.md).

## Pruebas

```powershell
dotnet test Tests/Tests.csproj
```

Las pruebas de integración con RabbitMQ real solo corren si RabbitMQ está encendido y se define la variable de entorno:

```powershell
$env:CONVITEC_RABBIT = "localhost"
dotnet test Tests/Tests.csproj
```

## Mensajería entre sedes

- Un exchange directo (`convitec.sedes`) y una cola por sede (`sede.<código>`).
- Un pedido reserva unidades en cada sede participante; si una reserva falla o no responde en 10 s, se cancela el pedido completo y se liberan todas las reservas. Las reservas sin confirmar vencen a los 60 s.
- Los cambios de inventario se publican a las demás sedes con cantidades absolutas.

El diseño completo, con las alternativas evaluadas, está en el documento de diseño del proyecto.

## Problemas frecuentes

| Síntoma | Causa y solución |
| --- | --- |
| `connection refused` al conectar | RabbitMQ no está encendido: `docker start rabbit`. |
| `connection.start was never received` | RabbitMQ aún está arrancando: espere unos segundos. |
| `ACCESS_REFUSED` desde otra computadora | `guest` solo funciona en local: cree un usuario en el broker. |
| El puerto ya está en uso | Cambie el valor de `--urls` o cierre la otra instancia. |

## Persistencia

Cada sede guarda su estado en `Data/estado/<Sede>/` y lo recupera al arrancar:

- `inventario.json`: existencias del inventario local. La primera vez se toman de `Data/InventarioInicial.json`.
- `pedidos.json`: pedidos pendientes de entrega e historial.

Las reservas de pedidos en curso no se guardan: expiran solas, así que perderlas al reiniciar no afecta el inventario. El inventario de las otras sedes tampoco se guarda; se reconstruye al arrancar pidiéndolo por mensajes. Para volver al estado inicial basta borrar la carpeta de la sede. Otra carpeta de estado se indica con `--Persistencia:Carpeta=<ruta>`.

## Catálogo

`Data/Productos.json` es el catálogo común a todas las sedes (código, nombre, descripción, categoría y precio). Se carga en un árbol AVL por código y se agrupa por categoría. Se consulta en `GET /api/catalogo` (con `?categoria=` para filtrar). Las unidades se agregan al inventario de la sede desde la pestaña Inventario o con `POST /api/inventario/agregar`.

## Diagramas UML de clases

Representan las principales entidades del Backend y sus relaciones. Las flechas punteadas con triángulo indican que una clase implementa una interfaz, las flechas simples que una clase usa a otra, y el rombo composición. El documento de diseño completo está en [`Docs/ConviTEC_Documento_de_diseno.pdf`](Docs/ConviTEC_Documento_de_diseno.pdf).

**1. Mensajería**

![UML mensajería](Docs/UML_1_mensajeria.png)

**2. Pedidos**

![UML pedidos](Docs/UML_2_pedidos.png)

**3. Inventario y catálogo**

![UML inventario y catálogo](Docs/UML_3_inventario_catalogo.png)

**4. Distribución, ventas y estructuras de datos**

![UML distribución, ventas y estructuras](Docs/UML_4_distribucion_ventas_estructuras.png)

## Estado de la validación

- Prueba con dos computadoras reales: realizada el 2 de diciembre de 2026 (Alajuela y San José con un mismo RabbitMQ); el detalle está en el documento de diseño.
- Pulido visual de la interfaz: realizado (Persona 4).

## Integrantes

| Integrante | Parte |
| --- | --- |
| Persona 1 (Alvaro Sojo) | Estructuras de datos, inventario y catálogo |
| Persona 2 | Grafo, rutas y Dijkstra |
| Persona 3 | Mensajería, pedidos y sedes |
| Persona 4 | Interfaz gráfica |
