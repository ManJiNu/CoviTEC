// Frontend de ConviTEC: cada sede sirve esta página y la usa para hablar con su propio backend (misma dirección).
// Todo el texto que viene del servidor se inserta con textContent, nunca como HTML.

const NOMBRES_SEDE = { Liberia: 'Liberia', Alajuela: 'Alajuela', SanJose: 'San José', Limon: 'Limón' };

// Ciudades del grafo (Data/rutas.json). Se muestran como sugerencias; el servidor valida la ruta.
const DESTINOS = ['Liberia', 'Cañas', 'Puntarenas', 'Orotina', 'Alajuela', 'San José', 'Heredia', 'Cartago',
                  'Paraíso', 'Turrialba', 'Guápiles', 'Siquirres', 'Limón'];

let productos = []; // [{ codigo, nombre, categoria, descripcion, cantidad, disponible, precio }]

const $ = (id) => document.getElementById(id);

function el(etiqueta, clase, texto) {
  const e = document.createElement(etiqueta);
  if (clase) e.className = clase;
  if (texto !== undefined) e.textContent = texto;
  return e;
}

function colones(valor) {
  return '₡' + Number(valor).toLocaleString('es-CR', { maximumFractionDigits: 0 });
}

function fecha(texto) {
  const d = new Date(texto);
  return isNaN(d) ? '' : d.toLocaleString('es-CR', { dateStyle: 'short', timeStyle: 'short' });
}

async function pedirJson(url, opciones) {
  const respuesta = await fetch(url, opciones);
  let cuerpo = null;
  try { cuerpo = await respuesta.json(); } catch { /* sin cuerpo */ }
  return { ok: respuesta.ok, estado: respuesta.status, cuerpo };
}

// ---------- Navegación ----------

function mostrarVista(nombre) {
  document.querySelectorAll('.vista').forEach((v) => v.classList.toggle('visible', v.id === 'vista-' + nombre));
  document.querySelectorAll('#pestanas button').forEach((b) => b.classList.toggle('activa', b.dataset.vista === nombre));
  if (nombre === 'inventario') cargarInventario();
  if (nombre === 'catalogo') cargarCatalogo();
  if (nombre === 'pendientes') cargarPedidos('pendientes', 'lista-pendientes', 'No hay pedidos pendientes de entrega.');
  if (nombre === 'historial') cargarPedidos('historial', 'lista-historial', 'Todavía no se ha registrado ningún pedido.');
  if (nombre === 'entregas') cargarEntregas();
  if (nombre === 'ventas') cargarVentas();
}

document.querySelectorAll('#pestanas button').forEach((b) => b.addEventListener('click', () => mostrarVista(b.dataset.vista)));

// ---------- Nuevo pedido ----------

function crearLinea() {
  const fila = el('div', 'linea');

  const selector = el('select');
  for (const p of productos) {
    const opcion = el('option', '', `${p.codigo} - ${p.nombre || 'Producto'} - ${colones(p.precio)}`);
    opcion.value = p.codigo;
    selector.appendChild(opcion);
  }

  const cantidad = el('input');
  cantidad.type = 'number';
  cantidad.min = '1';
  cantidad.value = '1';
  cantidad.setAttribute('aria-label', 'Cantidad');

  const subtotal = el('span', 'subtotal');
  const quitar = el('button', 'quitar', '×');
  quitar.type = 'button';
  quitar.title = 'Quitar producto';

  const recalcular = () => { actualizarSubtotal(fila); actualizarTotal(); };
  selector.addEventListener('change', recalcular);
  cantidad.addEventListener('input', recalcular);
  quitar.addEventListener('click', () => {
    if ($('lineas').children.length > 1) { fila.remove(); actualizarTotal(); }
  });

  fila.append(selector, cantidad, subtotal, quitar);
  fila.selector = selector; fila.cantidad = cantidad; fila.subtotal = subtotal;
  $('lineas').appendChild(fila);
  recalcular();
}

function actualizarSubtotal(fila) {
  const producto = productos.find((p) => p.codigo === fila.selector.value);
  const n = parseInt(fila.cantidad.value, 10);
  fila.subtotal.textContent = producto && n > 0 ? colones(producto.precio * n) : '';
}

function actualizarTotal() {
  let total = 0;
  for (const fila of $('lineas').children) {
    const producto = productos.find((p) => p.codigo === fila.selector.value);
    const n = parseInt(fila.cantidad.value, 10);
    if (producto && n > 0) total += producto.precio * n;
  }
  $('total').textContent = colones(total);
}

function mostrarResultado(aceptado, titulo, detalle) {
  const caja = $('resultado');
  caja.className = 'resultado ' + (aceptado ? 'ok' : 'error');
  caja.replaceChildren(el('strong', '', titulo));
  if (detalle) caja.appendChild(el('div', '', detalle));
}

$('agregar-linea').addEventListener('click', crearLinea);

$('form-pedido').addEventListener('submit', async (evento) => {
  evento.preventDefault();
  const lineas = [];
  for (const fila of $('lineas').children) {
    const cantidad = parseInt(fila.cantidad.value, 10);
    if (!(cantidad > 0)) { mostrarResultado(false, 'Cantidad inválida', 'Cada producto debe tener una cantidad mayor que cero.'); return; }
    lineas.push({ codigo: fila.selector.value, cantidad });
  }
  const destino = $('destino').value.trim();
  if (!destino) { mostrarResultado(false, 'Falta el punto de entrega', ''); return; }

  const boton = $('enviar');
  boton.disabled = true;
  try {
    const r = await pedirJson('/api/pedidos', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ destino, lineas })
    });
    if (!r.cuerpo) { mostrarResultado(false, 'Respuesta inesperada del servidor', 'Código ' + r.estado); return; }
    if (r.cuerpo.aceptado) {
      const p = r.cuerpo.pedido;
      const sedes = (p.sedesParticipantes || []).map((s) => NOMBRES_SEDE[s] || s).join(', ');
      mostrarResultado(true, `Pedido aceptado (${p.id})`,
        `Total ${colones(p.montoTotal)}. Entrega en ${p.destino}. Sedes participantes: ${sedes}.`);
      cargarProductos();
    } else {
      mostrarResultado(false, 'Pedido no aceptado', r.cuerpo.motivo);
    }
  } catch {
    mostrarResultado(false, 'No se pudo contactar con la sede', 'Verifique que el servidor esté en ejecución.');
  } finally {
    boton.disabled = false;
  }
});

// ---------- Consultas ----------

function tabla(contenedor, columnas, filas) {
  contenedor.replaceChildren();
  const cabecera = el('tr');
  for (const c of columnas) cabecera.appendChild(el('th', c.num ? 'num' : '', c.titulo));
  contenedor.appendChild(cabecera);
  for (const fila of filas) {
    const tr = el('tr');
    columnas.forEach((c, i) => tr.appendChild(el('td', c.num ? 'num' : '', fila[i])));
    contenedor.appendChild(tr);
  }
}

async function cargarProductos() {
  const r = await pedirJson('/api/inventario');
  if (r.ok) productos = r.cuerpo;
}

async function cargarInventario() {
  await cargarProductos();
  tabla($('tabla-inventario'),
    [{ titulo: 'Código' }, { titulo: 'Producto' }, { titulo: 'Categoría' }, { titulo: 'Precio', num: true },
     { titulo: 'Existencias', num: true }, { titulo: 'Disponible', num: true }],
    productos.map((p) => [p.codigo, p.nombre, p.categoria, colones(p.precio), p.cantidad, p.disponible]));

  const selector = $('agregar-codigo');
  const elegido = selector.value;
  selector.replaceChildren();
  for (const p of productos) {
    const o = el('option', '', `${p.codigo} - ${p.nombre}`);
    o.value = p.codigo;
    selector.appendChild(o);
  }
  if (elegido) selector.value = elegido;
}

$('form-agregar').addEventListener('submit', async (evento) => {
  evento.preventDefault();
  const caja = $('resultado-agregar');
  const cantidad = parseInt($('agregar-cantidad').value, 10);
  const codigo = $('agregar-codigo').value;
  if (!codigo || !(cantidad > 0)) {
    caja.className = 'resultado error';
    caja.textContent = 'Elija un producto y una cantidad mayor que cero.';
    return;
  }
  const boton = $('btn-agregar');
  boton.disabled = true;
  try {
    const r = await pedirJson('/api/inventario/agregar', {
      method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ codigo, cantidad })
    });
    const ok = r.ok && r.cuerpo && r.cuerpo.ok;
    caja.className = 'resultado ' + (ok ? 'ok' : 'error');
    caja.textContent = ok ? `Se agregaron ${cantidad} unidades de ${codigo}.` : ((r.cuerpo && r.cuerpo.motivo) || 'No se pudo agregar.');
    if (ok) await cargarInventario();
  } catch {
    caja.className = 'resultado error';
    caja.textContent = 'No se pudo conectar con la sede.';
  } finally {
    boton.disabled = false;
  }
});

async function cargarCatalogo() {
  const r = await pedirJson('/api/catalogo-global');
  if (!r.ok) return;
  const sedes = r.cuerpo.sedes;
  const columnas = [{ titulo: 'Código' }, { titulo: 'Producto' }, { titulo: 'Categoría' }, { titulo: 'Precio', num: true }]
    .concat(sedes.map((s) => ({ titulo: NOMBRES_SEDE[s] || s, num: true })));
  tabla($('tabla-catalogo'), columnas, r.cuerpo.productos.map((p) =>
    [p.codigo, p.nombre, p.categoria, colones(p.precio)].concat(sedes.map((s) => {
      const e = p.existencias.find((x) => x.sede === s);
      return e ? e.cantidad : 0;
    }))));
}

function tarjetaPedido(p) {
  const caja = el('div', 'pedido');
  const cab = el('div', 'pedido-cabecera');
  cab.append(el('span', 'pedido-id', p.id), el('span', 'etiqueta ' + p.estado, p.estado));
  caja.appendChild(cab);
  caja.appendChild(el('small', '', `${fecha(p.fecha)} · Destino: ${p.destino || '-'} · Total ${colones(p.montoTotal)}`));
  if (p.items && p.items.length) {
    const t = el('table');
    tabla(t, [{ titulo: 'Producto' }, { titulo: 'Cantidad', num: true }, { titulo: 'Precio', num: true }, { titulo: 'Sede de origen' }],
      p.items.map((i) => [i.codigo, i.cantidad, colones(i.precioUnitario), NOMBRES_SEDE[i.sedeOrigen] || i.sedeOrigen]));
    caja.appendChild(t);
  }
  if (p.motivo) caja.appendChild(el('div', 'motivo', p.motivo));
  return caja;
}

async function cargarPedidos(ruta, contenedor, mensajeVacio) {
  const destino = $(contenedor);
  const r = await pedirJson('/api/' + ruta);
  destino.replaceChildren();
  if (!r.ok || !r.cuerpo.length) { destino.appendChild(el('p', 'vacio', mensajeVacio)); return; }
  // Más recientes primero
  for (const p of [...r.cuerpo].reverse()) destino.appendChild(tarjetaPedido(p));
}

// ---------- Entregas (Dijkstra) ----------

function dato(titulo, valor) {
  const caja = el('div', 'dato');
  caja.append(el('span', '', titulo), el('strong', '', valor));
  return caja;
}

async function cargarEntregas() {
  const [e, rec] = await Promise.all([pedirJson('/api/entregas/estado'), pedirJson('/api/recorridos')]);
  if (e.ok) {
    const { estado, candidatos } = e.cuerpo;
    $('resumen-entregas').replaceChildren(
      dato('Ubicación actual', estado.ubicacion),
      dato('Tiempo acumulado', estado.minutosAcumulados + ' min'),
      dato('Pedidos pendientes', String(estado.pendientes)),
      dato('Recorrido', estado.enCurso ? 'En curso' : 'Sin iniciar'));
    tabla($('tabla-candidatos'),
      [{ titulo: 'Destino' }, { titulo: 'Pedidos', num: true }, { titulo: 'Tiempo (min)', num: true }, { titulo: 'Camino' }],
      candidatos.map((c) => [c.destino, c.pedidos, c.minutos, c.camino.join(' → ')]));
    // Resalta el destino más cercano, que es el que se entregará.
    const filas = $('tabla-candidatos').querySelectorAll('tr');
    let mejor = -1;
    candidatos.forEach((c, i) => { if (mejor < 0 || c.minutos < candidatos[mejor].minutos) mejor = i; });
    if (mejor >= 0) filas[mejor + 1].className = 'mejor';
    $('sin-destinos').classList.toggle('oculto', candidatos.length > 0);
    $('btn-siguiente').disabled = !candidatos.length;
    $('btn-recorrido').disabled = !candidatos.length;
  }
  if (rec.ok) {
    tabla($('tabla-recorridos'),
      [{ titulo: 'Fecha' }, { titulo: 'Pedidos', num: true }, { titulo: 'Tiempo total (min)', num: true }, { titulo: 'Paradas' }],
      [...rec.cuerpo].reverse().map((r) => [fecha(r.fecha), r.pedidosEntregados, r.minutos, r.paradas.join(' → ')]));
  }
}

function pasoEntrega(r) {
  const caja = el('div', 'paso' + (r.finalizado ? ' fin' : '') + (!r.huboEntrega ? ' aviso' : ''), r.mensaje);
  if (r.huboEntrega) {
    caja.appendChild(el('small', '', `Camino: ${r.camino.join(' → ')} · Pedidos: ${r.pedidosEntregados.join(', ')} · Acumulado: ${r.minutosAcumulados} min`));
  }
  return caja;
}

async function ejecutarEntrega(url, esLista) {
  $('btn-siguiente').disabled = true;
  $('btn-recorrido').disabled = true;
  try {
    const r = await pedirJson(url, { method: 'POST' });
    const pasos = esLista ? r.cuerpo : [r.cuerpo];
    for (const p of pasos) $('bitacora-entregas').prepend(pasoEntrega(p));
  } catch {
    $('bitacora-entregas').prepend(el('div', 'paso aviso', 'No se pudo contactar con la sede.'));
  }
  await cargarEntregas();
}

$('btn-siguiente').addEventListener('click', () => ejecutarEntrega('/api/entregas/siguiente', false));
$('btn-recorrido').addEventListener('click', () => ejecutarEntrega('/api/entregas/recorrido', true));

// ---------- Ventas y estadísticas ----------

async function cargarVentas() {
  const [ventas, estrella, peores] = await Promise.all([
    pedirJson('/api/ventas'), pedirJson('/api/producto-estrella'), pedirJson('/api/peores-pedidos')]);

  const caja = $('estrella');
  caja.replaceChildren();
  if (estrella.ok && estrella.cuerpo.estrella) {
    const e = estrella.cuerpo.estrella;
    caja.append('Producto estrella: ', el('strong', '', e.codigo),
      ` con ${colones(e.ingresos)} en ingresos (${e.unidades} unidades vendidas).`);
    tabla($('tabla-ranking'),
      [{ titulo: 'Producto' }, { titulo: 'Unidades', num: true }, { titulo: 'Ingresos', num: true }],
      estrella.cuerpo.ranking.map((p) => [p.codigo, p.unidades, colones(p.ingresos)]));
  } else {
    caja.textContent = 'Todavía no hay ventas: un pedido cuenta como venta cuando se entrega.';
    $('tabla-ranking').replaceChildren();
  }

  if (ventas.ok) {
    const filas = [];
    for (const p of [...ventas.cuerpo].reverse()) {
      for (const i of p.items) {
        filas.push([fecha(p.fechaEntrega), p.id, i.codigo, i.cantidad, colones(i.precioUnitario),
                    colones(i.cantidad * i.precioUnitario), colones(p.montoTotal)]);
      }
    }
    tabla($('tabla-ventas'),
      [{ titulo: 'Fecha' }, { titulo: 'Pedido' }, { titulo: 'Producto' }, { titulo: 'Cantidad', num: true },
       { titulo: 'Precio unitario', num: true }, { titulo: 'Subtotal', num: true }, { titulo: 'Total del pedido', num: true }],
      filas);
  }

  if (peores.ok) {
    tabla($('tabla-peores'),
      [{ titulo: 'Pedido' }, { titulo: 'Destino' }, { titulo: 'Monto', num: true }, { titulo: 'Traslado (min)', num: true },
       { titulo: 'Rendimiento (₡/min)', num: true }],
      peores.cuerpo.slice(0, 5).map((p) => [p.id, p.destino, colones(p.monto), p.tiempoTrasladoMin, colones(p.rendimiento)]));
  }
}

// ---------- Arranque ----------

async function iniciar() {
  const lista = $('lista-destinos');
  for (const d of DESTINOS) { const o = el('option'); o.value = d; lista.appendChild(o); }

  const sede = await pedirJson('/api/sede');
  if (sede.ok) $('nombre-sede').textContent = NOMBRES_SEDE[sede.cuerpo.sede] || sede.cuerpo.sede;
  else $('nombre-sede').textContent = 'sin conexión';

  await cargarProductos();
  crearLinea();
}

iniciar();
