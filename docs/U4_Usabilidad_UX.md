# Unidad 4 — Usabilidad y experiencia de usuario

Objeto evaluado: la pantalla del cajero (`http://localhost:5080`).

> ⚠️ **La evaluación la haces tú** (y la prueba SUS con personas reales). Abajo hay una evaluación heurística inicial hecha al construir la pantalla, para que la revises, la corrijas con tu propio criterio y agregues capturas.

## A. Evaluación heurística (Nielsen)

Severidad: 0 = no es problema · 1 = cosmético · 2 = menor · 3 = mayor · 4 = catastrófico.

| # | Heurística | Observación | Sev. | Mejora |
|---|---|---|---|---|
| 1 | Visibilidad del estado del sistema | El total se recalcula al instante; cada pedido muestra su estado con una etiqueta de color; aviso verde al registrar. | 0 | — |
| 2 | Relación con el mundo real | Usa el idioma del negocio: "delivery", "Yape", "En camino", "familiar". | 0 | — |
| 3 | Control y libertad del usuario | Se puede cancelar un pedido, pero solo antes de estar Listo; no hay "deshacer" si se avanza un estado por error. | 2 | Botón "deshacer" durante 10 s tras cambiar un estado |
| 4 | Consistencia y estándares | Todos los botones de acción tienen el mismo estilo; errores siempre en rojo debajo del formulario. | 0 | — |
| 5 | Prevención de errores | Cantidad limitada de 1 a 10 y distancia de 0,1 a 8 en los campos; el celular acepta máximo 9 caracteres. Pero se puede escribir texto en el celular. | 1 | Aceptar solo números en el celular |
| 6 | Reconocer antes que recordar | El precio de cada tamaño y el recargo de cada pizza se ven en los desplegables. | 0 | — |
| 7 | Flexibilidad y eficiencia | Buscar cliente por celular rellena nombre y dirección. No hay atajos de teclado. | 2 | Enter en celular = buscar cliente; pedidos frecuentes con un clic |
| 8 | Diseño estético y minimalista | Una sola tarea por pestaña; los datos de entrega solo aparecen si es delivery. | 0 | — |
| 9 | Ayudar a reconocer y recuperarse de errores | Mensajes como "Error: telefono invalido" dicen qué falló pero no cómo corregirlo, y no llevan tildes. | 2 | "El celular debe tener 9 dígitos y empezar con 9" |
| 10 | Ayuda y documentación | Solo hay una línea de ayuda sobre descuentos y envío. | 1 | Ícono "?" con las reglas de precios |

## B. Recorrido cognitivo (walkthrough)

Tarea: *"Registra un delivery de 2 pizzas familiares Pepperoni para Ana Torres, celular 987654321, a 4,5 km, pagando con Yape."*

| Paso | ¿Sabe el usuario qué hacer? | ¿Ve el control? | ¿Entiende la respuesta? | Problema |
|---|---|---|---|---|
| 1. Elegir "Delivery" | Sí | Sí, primer campo | Aparecen los datos de entrega | — |
| 2. Elegir pizza, tamaño, cantidad | Sí | Sí | El total cambia | — |
| 3. Escribir celular y buscar cliente | Puede no saber que existe la búsqueda | El botón está entre dos campos | Rellena nombre y dirección | Botón poco visible |
| 4. Elegir Yape | Sí | Sí | — | — |
| 5. Registrar | Sí | Sí | Aviso "Pedido #N registrado · S/ 104.00" | — |

## C. Prueba con usuarios + cuestionario SUS

1. Buscar **3 a 5 personas** (compañeros, familia).
2. Darles 3 tareas: (1) el delivery de arriba, (2) avanzar ese pedido hasta "En camino", (3) ver cuánto se vendió hoy.
3. Medir tiempo, errores y si lo lograron sin ayuda.
4. Al final, cada persona responde el **SUS** (1 = totalmente en desacuerdo, 5 = totalmente de acuerdo):

| # | Afirmación |
|---|---|
| 1 | Creo que me gustaría usar este sistema con frecuencia. |
| 2 | Encontré el sistema innecesariamente complejo. |
| 3 | Pensé que el sistema era fácil de usar. |
| 4 | Creo que necesitaría ayuda de una persona técnica para usarlo. |
| 5 | Las funciones del sistema estaban bien integradas. |
| 6 | Pensé que había demasiada inconsistencia en el sistema. |
| 7 | Imagino que la mayoría aprendería a usarlo muy rápido. |
| 8 | Encontré el sistema muy engorroso de usar. |
| 9 | Me sentí muy seguro usando el sistema. |
| 10 | Necesité aprender muchas cosas antes de poder usarlo. |

**Cálculo SUS por persona:** impares → (respuesta − 1); pares → (5 − respuesta); sumar los 10 y multiplicar por **2,5**. Resultado de 0 a 100; **68** es el promedio de la industria.

| Persona | P1 | P2 | P3 | P4 | P5 | P6 | P7 | P8 | P9 | P10 | SUS | Tiempo tarea 1 | Errores |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | | | | | | | | | | | | | |
| 2 | | | | | | | | | | | | | |
| 3 | | | | | | | | | | | | | |
| **Promedio** | | | | | | | | | | | | | |

Opcional: **CSAT** (1 a 5, "¿qué tan satisfecho quedaste?") = % de respuestas 4 o 5. **NPS** (0 a 10) = % de 9-10 − % de 0-6.

## D. Mejoras propuestas

Prioriza las de severidad 2 de la tabla A y lo que salga de la prueba con usuarios.
