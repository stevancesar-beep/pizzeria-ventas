// Pantalla de la pizzería. Habla con la API usando el token del login.
"use strict";

const $ = (id) => document.getElementById(id);
const soles = (n) => "S/ " + Number(n).toFixed(2);
const ESTADOS = {
  Recibido: "Recibido", EnPreparacion: "En preparación", Listo: "Listo",
  EnCamino: "En camino", Entregado: "Entregado", Cancelado: "Cancelado"
};

let sesion = JSON.parse(sessionStorage.getItem("sesion") || "null");
let menu = [];

// Escapar texto antes de ponerlo en HTML (evita XSS con nombres o direcciones).
function esc(texto) {
  const div = document.createElement("div");
  div.textContent = texto ?? "";
  return div.innerHTML;
}

async function api(metodo, ruta, cuerpo) {
  const opciones = { method: metodo, headers: {} };
  if (sesion) opciones.headers["Authorization"] = "Bearer " + sesion.token;
  if (cuerpo !== undefined) {
    opciones.headers["Content-Type"] = "application/json";
    opciones.body = JSON.stringify(cuerpo);
  }
  const resp = await fetch(ruta, opciones);
  if (resp.status === 401 && ruta !== "/api/auth/login") {
    cerrarSesionLocal();
    throw new Error("La sesión venció. Vuelva a ingresar.");
  }
  const datos = await resp.json().catch(() => ({}));
  if (!resp.ok) throw new Error(datos.mensaje || "Error " + resp.status);
  return datos;
}

function avisar(texto, mal = false) {
  const aviso = $("aviso");
  aviso.textContent = texto;
  aviso.classList.toggle("mal", mal);
  aviso.classList.remove("oculto");
  clearTimeout(avisar.t);
  avisar.t = setTimeout(() => aviso.classList.add("oculto"), 4000);
}

// ---------- Login ----------
$("form-login").addEventListener("submit", async (e) => {
  e.preventDefault();
  $("login-error").textContent = "";
  try {
    const r = await api("POST", "/api/auth/login", {
      usuario: $("login-usuario").value.trim(),
      contrasena: $("login-clave").value
    });
    sesion = { token: r.token, rol: r.rol, usuario: r.usuario };
    sessionStorage.setItem("sesion", JSON.stringify(sesion));
    $("login-clave").value = "";
    entrar();
  } catch (err) {
    $("login-error").textContent = err.message;
  }
});

$("btn-salir").addEventListener("click", async () => {
  try { await api("POST", "/api/auth/logout"); } catch { /* ya vencida */ }
  cerrarSesionLocal();
});

function cerrarSesionLocal() {
  sesion = null;
  sessionStorage.removeItem("sesion");
  $("vista-app").classList.add("oculto");
  $("vista-login").classList.remove("oculto");
}

async function entrar() {
  $("vista-login").classList.add("oculto");
  $("vista-app").classList.remove("oculto");
  document.body.className = "rol-" + sesion.rol;
  $("usuario-actual").textContent = sesion.usuario + " (" + sesion.rol + ")";
  await cargarMenu();
  mostrar("pedido");
}

// ---------- Navegación ----------
$("pestanas").addEventListener("click", (e) => {
  const boton = e.target.closest("button[data-vista]");
  if (boton) mostrar(boton.dataset.vista);
});

function mostrar(vista) {
  document.querySelectorAll(".vista").forEach((s) => s.classList.add("oculto"));
  $("vista-" + vista).classList.remove("oculto");
  document.querySelectorAll("#pestanas button").forEach((b) => b.classList.toggle("activa", b.dataset.vista === vista));
  const cargas = { pedido: cotizar, cocina: cargarPedidos, menu: cargarTablaMenu, clientes: cargarClientes, reportes: cargarReportes };
  cargas[vista]().catch((err) => avisar(err.message, true));
}

// ---------- Nuevo pedido ----------
async function cargarMenu() {
  menu = await api("GET", "/api/menu");
  $("p-pizza").innerHTML = menu
    .map((p) => `<option value="${p.id}">${esc(p.nombre)}${p.recargo > 0 ? " (+" + soles(p.recargo) + ")" : ""}</option>`)
    .join("");
}

function leerPedido() {
  return {
    cliente: $("p-cliente").value.trim(),
    telefono: $("p-telefono").value.trim(),
    direccion: $("p-direccion").value.trim(),
    pizzaId: Number($("p-pizza").value),
    cantidadPizzas: Number($("p-cantidad").value),
    tamano: $("p-tamano").value,
    tipoPedido: $("p-tipo").value,
    distanciaKm: Number($("p-distancia").value),
    medioDePago: $("p-pago").value
  };
}

async function cotizar() {
  $("datos-delivery").classList.toggle("oculto", $("p-tipo").value !== "delivery");
  try {
    const r = await api("POST", "/api/pedidos/cotizar", leerPedido());
    $("r-subtotal").textContent = soles(r.datos.subtotal);
    $("r-envio").textContent = soles(r.datos.costoEnvio);
    $("r-total").textContent = soles(r.datos.total);
    $("r-mensaje").textContent = "";
  } catch (err) {
    ["r-subtotal", "r-envio", "r-total"].forEach((id) => ($(id).textContent = "—"));
    $("r-mensaje").textContent = err.message;
  }
}

document.querySelectorAll("#form-pedido input, #form-pedido select")
  .forEach((el) => el.addEventListener("input", () => cotizar()));

$("btn-buscar-cliente").addEventListener("click", async () => {
  try {
    const c = await api("GET", "/api/clientes/" + encodeURIComponent($("p-telefono").value.trim()));
    $("p-cliente").value = c.nombre;
    $("p-direccion").value = c.direccion;
    cotizar();
  } catch (err) {
    avisar(err.message, true);
  }
});

$("form-pedido").addEventListener("submit", async (e) => {
  e.preventDefault();
  $("pedido-error").textContent = "";
  try {
    const r = await api("POST", "/api/pedidos", leerPedido());
    avisar(`Pedido #${r.datos.id} registrado · ${soles(r.datos.total)}`);
    $("p-cliente").value = "";
    $("p-cantidad").value = 1;
    cotizar();
  } catch (err) {
    $("pedido-error").textContent = err.message;
  }
});

// ---------- Pedidos / cocina ----------
function accionesPara(p) {
  const b = [];
  if (p.estado === "Recibido") b.push(["estado", "EnPreparacion", "A preparación"]);
  if (p.estado === "EnPreparacion") b.push(["estado", "Listo", "Listo"]);
  if (p.estado === "Listo" && p.tipoPedido === "local") b.push(["estado", "Entregado", "Entregar"]);
  if (p.estado === "Listo" && p.tipoPedido === "delivery") b.push(["asignar", "", "Asignar repartidor"]);
  if (p.estado === "EnCamino") b.push(["entregar", "", "Entregado"]);
  if (p.estado === "Recibido" || p.estado === "EnPreparacion") b.push(["cancelar", "", "Cancelar"]);
  return b.map(([accion, valor, texto]) =>
    `<button class="secundario" data-id="${p.id}" data-accion="${accion}" data-valor="${valor}">${texto}</button>`).join("");
}

async function cargarPedidos() {
  const activos = $("solo-activos").checked;
  const pedidos = await api("GET", "/api/pedidos" + (activos ? "?activos=true" : ""));
  $("pedidos-vacio").classList.toggle("oculto", pedidos.length > 0);
  $("tabla-pedidos").innerHTML = pedidos.map((p) => `
    <tr>
      <td>${p.id}</td>
      <td>${new Date(p.fecha).toLocaleTimeString("es-PE", { hour: "2-digit", minute: "2-digit" })}</td>
      <td>${esc(p.cliente) || "—"}${p.direccion ? "<br><small>" + esc(p.direccion) + "</small>" : ""}</td>
      <td>${p.cantidadPizzas} × ${esc(p.sabor)} ${esc(p.tamano)}</td>
      <td>${p.tipoPedido === "delivery" ? "🛵 Delivery" : "🏠 Local"}</td>
      <td>${soles(p.total)}</td>
      <td><span class="etiqueta e-${p.estado}">${ESTADOS[p.estado]}</span></td>
      <td><div class="acciones">${accionesPara(p)}</div></td>
    </tr>`).join("");

  const repartidores = await api("GET", "/api/repartidores");
  $("lista-repartidores").innerHTML = repartidores
    .map((r) => `<li>${esc(r.nombre)} · ${r.pedidosEnRuta} en ruta${r.activo ? "" : " (inactivo)"}</li>`).join("");
}

$("solo-activos").addEventListener("change", () => cargarPedidos().catch((err) => avisar(err.message, true)));

$("tabla-pedidos").addEventListener("click", async (e) => {
  const boton = e.target.closest("button[data-accion]");
  if (!boton) return;
  const { id, accion, valor } = boton.dataset;
  try {
    let r;
    if (accion === "estado") r = await api("PUT", `/api/pedidos/${id}/estado`, { estado: valor });
    if (accion === "asignar") r = await api("POST", `/api/pedidos/${id}/asignar`);
    if (accion === "entregar") r = await api("POST", `/api/pedidos/${id}/entregar`);
    if (accion === "cancelar") {
      const motivo = prompt("Motivo de la cancelación:");
      if (motivo === null) return;
      r = await api("POST", `/api/pedidos/${id}/cancelar`, { motivo });
    }
    avisar(r.mensaje);
    await cargarPedidos();
  } catch (err) {
    avisar(err.message, true);
  }
});

// ---------- Menú ----------
async function cargarTablaMenu() {
  const pizzas = sesion.rol === "admin" ? await api("GET", "/api/menu/todas") : await api("GET", "/api/menu");
  $("tabla-menu").innerHTML = pizzas.map((p) => `
    <tr>
      <td>${esc(p.nombre)}</td>
      <td>${esc(p.descripcion)}</td>
      <td>${soles(p.recargo)}</td>
      <td>${p.disponible ? "Disponible" : "Agotada"}</td>
      <td class="solo-admin"><button class="secundario" data-id="${p.id}" data-disponible="${!p.disponible}">
        ${p.disponible ? "Marcar agotada" : "Reponer"}</button></td>
    </tr>`).join("");
}

$("tabla-menu").addEventListener("click", async (e) => {
  const boton = e.target.closest("button[data-id]");
  if (!boton) return;
  try {
    const r = await api("PUT", `/api/menu/${boton.dataset.id}/disponible`, { disponible: boton.dataset.disponible === "true" });
    avisar(r.mensaje);
    await cargarTablaMenu();
    await cargarMenu();
  } catch (err) {
    avisar(err.message, true);
  }
});

$("form-pizza").addEventListener("submit", async (e) => {
  e.preventDefault();
  $("menu-error").textContent = "";
  try {
    const r = await api("POST", "/api/menu", {
      nombre: $("m-nombre").value, descripcion: $("m-descripcion").value, recargo: Number($("m-recargo").value)
    });
    avisar(r.mensaje);
    $("m-nombre").value = ""; $("m-descripcion").value = ""; $("m-recargo").value = 0;
    await cargarTablaMenu();
    await cargarMenu();
  } catch (err) {
    $("menu-error").textContent = err.message;
  }
});

// ---------- Clientes ----------
async function cargarClientes() {
  const clientes = await api("GET", "/api/clientes");
  $("tabla-clientes").innerHTML = clientes
    .map((c) => `<tr><td>${esc(c.nombre)}</td><td>${esc(c.telefono)}</td><td>${esc(c.direccion) || "—"}</td></tr>`).join("");
}

$("form-cliente").addEventListener("submit", async (e) => {
  e.preventDefault();
  $("cliente-error").textContent = "";
  try {
    const r = await api("POST", "/api/clientes", {
      nombre: $("c-nombre").value, telefono: $("c-telefono").value.trim(), direccion: $("c-direccion").value
    });
    avisar(r.mensaje);
    ["c-nombre", "c-telefono", "c-direccion"].forEach((id) => ($(id).value = ""));
    await cargarClientes();
  } catch (err) {
    $("cliente-error").textContent = err.message;
  }
});

// ---------- Reportes ----------
async function cargarReportes() {
  const r = await api("GET", "/api/reportes/ventas");
  $("k-hoy").textContent = soles(r.totalHoy);
  $("k-ticket").textContent = soles(r.ticketPromedio);
  $("k-pizzas").textContent = r.pizzasVendidas;
  $("k-cancelados").textContent = r.cancelados;

  const maximo = Math.max(r.porTipo.local, r.porTipo.delivery, 1);
  $("barras-tipo").innerHTML = ["local", "delivery"].map((t) => `
    <div class="barra-fila">
      <span>${t === "local" ? "Local" : "Delivery"}</span>
      <div class="barra-fondo"><div class="barra-valor" data-ancho="${(r.porTipo[t] / maximo) * 100}"></div></div>
      <strong>${soles(r.porTipo[t])}</strong>
    </div>`).join("");
  // El ancho se pone desde JS (CSSOM) porque la política CSP no permite estilos en línea.
  document.querySelectorAll(".barra-valor").forEach((b) => (b.style.width = b.dataset.ancho + "%"));

  $("lista-sabores").innerHTML = r.saboresMasVendidos.length
    ? r.saboresMasVendidos.map((s) => `<li>${esc(s.sabor)} · ${s.cantidad} pizzas</li>`).join("")
    : "<li>Aún no hay ventas</li>";
}

// Si ya había sesión en esta pestaña, entrar directo.
if (sesion) entrar().catch(() => cerrarSesionLocal());
