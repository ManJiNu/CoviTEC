# Mensajería entre sedes (RabbitMQ)

Guía de la Persona 3: cómo instalar RabbitMQ, arrancar las sedes y probar la comunicación entre computadoras.

## 1. Requisitos

- .NET SDK 10 (`dotnet --version` debe mostrar `10.x`).
- Docker Desktop (en Windows requiere WSL 2: `wsl --install` en PowerShell como administrador y reiniciar).
- Git.

## 2. Instalar y levantar RabbitMQ

```
docker run -d --name rabbit -p 5672:5672 -p 15672:15672 rabbitmq:3-management
```

- Puerto `5672`: AMQP, el que usan las sedes.
- Puerto `15672`: panel web (`http://localhost:15672`, usuario `guest`, contraseña `guest`).
- Uso diario: `docker start rabbit` y `docker stop rabbit`. Docker Desktop debe estar abierto.
- Esperar unos 30 segundos después de iniciarlo antes de arrancar las sedes.

## 3. Arrancar una sede

Cada sede es una instancia del mismo programa. Desde la raíz del repositorio:

```
dotnet run --project Backend --urls http://localhost:5001 --Mensajeria:SedeLocal=Alajuela
```

| Sede | Código (`SedeLocal`) | Puerto sugerido |
|---|---|---|
| Alajuela | `Alajuela` | 5001 |
| San José | `SanJose` | 5002 |
| Liberia | `Liberia` | 5003 |
| Limón | `Limon` | 5004 |

Cada sede se ejecuta en su propia ventana de terminal. Al arrancar debe mostrar
`Sede X conectada a RabbitMQ.` Si no logra conectarse, reintenta 10 veces (cada 3 segundos) y se detiene
indicando qué revisar.

La configuración está en `Backend/appsettings.json`, sección `Mensajeria`:

| Clave | Significado | Por defecto |
|---|---|---|
| `Host` / `Puerto` | Dirección de RabbitMQ | `localhost` / `5672` |
| `Usuario` / `Contrasena` | Credenciales | `guest` / `guest` |
| `SedeLocal` | Código de esta sede | (obligatorio) |
| `Sedes` | Códigos de todas las sedes | las 4 sedes |
| `TiempoEsperaReservaSegundos` | Espera máxima de respuesta de otra sede | 10 |
| `ExpiracionReservaSegundos` | Una reserva sin confirmar se libera a los | 60 |

Los valores propios de cada computadora (IP de RabbitMQ, usuario, contraseña) van en
`Backend/appsettings.Local.json`, que **no se sube a Git**.

## 4. Probar un pedido entre sedes

Con Alajuela (5001) y San José (5002) corriendo, en otra terminal:

```
$cuerpo = '{"destino":"Heredia","lineas":[{"codigo":"A002","cantidad":15}]}'
Invoke-RestMethod -Method Post -Uri "http://localhost:5001/api/pedidos" -ContentType "application/json" -Body $cuerpo
(Invoke-RestMethod http://localhost:5001/api/sede).inventario
(Invoke-RestMethod http://localhost:5002/api/sede).inventario
```

Alajuela tiene 10 de `A002` y San José 20: el pedido de 15 toma 10 de Alajuela y 5 de San José. El resultado
es `aceptado = True` y los inventarios quedan en 0 y 15.

Respuestas posibles de `POST /api/pedidos`:

- `200`: pedido aceptado (queda pendiente de entrega).
- `422`: pedido rechazado o cancelado; el campo `motivo` explica por qué (producto inexistente, inventario
  insuficiente, destino inalcanzable, sede que no respondió).

Para ver el motivo de un rechazo en PowerShell:

```
try { Invoke-RestMethod -Method Post -Uri "http://localhost:5001/api/pedidos" -ContentType "application/json" -Body $cuerpo } catch { $_.ErrorDetails.Message }
```

## 5. Ejecutar en dos computadoras

Una computadora aloja RabbitMQ (la computadora A). Las demás se conectan a ella por red. Reparto de ejemplo:
A: RabbitMQ + Liberia + Alajuela; B: San José + Limón.

**En la computadora A (la de RabbitMQ):**

1. Averiguar la IP: `ipconfig` (campo «Dirección IPv4», por ejemplo `192.168.1.25`).
2. Abrir el puerto 5672 en el firewall (PowerShell como administrador):
   ```
   New-NetFirewallRule -DisplayName "RabbitMQ" -Direction Inbound -Protocol TCP -LocalPort 5672 -Action Allow
   ```
3. Crear un usuario propio, porque `guest` solo funciona desde la misma computadora:
   ```
   docker exec rabbit rabbitmqctl add_user convitec Convitec2026
   docker exec rabbit rabbitmqctl set_user_tags convitec administrator
   docker exec rabbit rabbitmqctl set_permissions -p / convitec ".*" ".*" ".*"
   ```
   (Usar una contraseña propia; no subirla a Git.)

**En la computadora B**, crear `Backend/appsettings.Local.json`:

```json
{
  "Mensajeria": {
    "Host": "192.168.1.25",
    "Usuario": "convitec",
    "Contrasena": "Convitec2026"
  }
}
```

Verificar que B ve a A: `Test-NetConnection 192.168.1.25 -Port 5672` debe mostrar `TcpTestSucceeded : True`.
Luego arrancar las sedes de cada computadora con su `--Mensajeria:SedeLocal=...`. La computadora A también puede usar
un `appsettings.Local.json` con `Usuario` y `Contrasena` si dejó de usar `guest`.

Las dos computadoras deben estar en la misma red. Si el Wi-Fi de la universidad las aísla, usar el punto de
acceso (hotspot) de un celular o un cable de red.

Liberia participa en los mensajes aunque su grafo de entregas esté aislado: solo sus destinos de entrega
están restringidos.

## 6. Protocolo de mensajes

Cada sede tiene una cola `sede.<código>` y todas se comunican por el exchange `convitec.sedes`. Ninguna sede
lee los archivos o estructuras de otra: toda comunicación es por mensajes.

| Mensaje | De → a | Contenido | Efecto |
|---|---|---|---|
| `SolicitudReserva` | sede del pedido → proveedora | idPedido, productos y cantidades | La proveedora reserva todo o nada y responde |
| `RespuestaReserva` | proveedora → sede del pedido | éxito y motivo | La sede del pedido decide confirmar o cancelar |
| `ConfirmarReserva` | sede del pedido → proveedoras | idPedido | Descuentan el inventario y avisan a las demás sedes |
| `CancelarReserva` | sede del pedido → proveedoras | idPedido, motivo | Liberan la reserva |
| `ActualizarInventario` | sede → todas | sede y existencias reales | Actualiza la copia del inventario global |
| `ConsultarInventario` / `RespuestaInventario` | sede → todas (al arrancar) | existencias | Reconstruye el inventario global |

Garantías:

- Las reservas son idempotentes: un mensaje repetido no reserva dos veces.
- Si una sede no responde en `TiempoEsperaReservaSegundos`, el pedido completo se cancela y se liberan todas las reservas.
- Una reserva que nunca se confirma expira a los `ExpiracionReservaSegundos`.
- Los mensajes mal formados se registran y se descartan sin detener la sede.

## 7. Pruebas

```
dotnet test Tests/Tests.csproj
```

Las pruebas con la red en memoria corren siempre. Las dos pruebas con RabbitMQ real solo se ejecutan si se define
la variable de entorno con la dirección de RabbitMQ:

```
$env:CONVITEC_RABBIT = "localhost"
dotnet test Tests/Tests.csproj
```

Opcionales: `CONVITEC_RABBIT_USER` y `CONVITEC_RABBIT_PASS` (por defecto `guest`/`guest`).

## 8. Problemas frecuentes

| Síntoma | Causa y solución |
|---|---|
| `failed to connect to the docker API` | Docker Desktop no está abierto: abrirlo y esperar «Engine running». |
| La sede reintenta conectarse | RabbitMQ aún arrancando (esperar 30 s) o `Host`/`Usuario`/`Contrasena` incorrectos. |
| `ACCESS_REFUSED` desde otra computadora | `guest` solo funciona en local: crear un usuario propio (sección 5). |
| `TcpTestSucceeded : False` | Firewall sin el puerto 5672 abierto, IP incorrecta o redes distintas. |
| Pedido cancelado «no respondió a tiempo» | La otra sede no está corriendo o no está conectada a RabbitMQ. |
| `dotnet run` dice que falta `Mensajeria:SedeLocal` | Olvidó el parámetro `--Mensajeria:SedeLocal=<código>`. |
