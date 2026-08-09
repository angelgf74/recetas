# 031 · Android sin conexión

**Estado:** hecha

## Qué hace

Android guarda en el dispositivo el recetario y cada receta que se abre
—texto y miniaturas, nunca las fotos a tamaño completo—. Cuando una
petición a la API falla, la pantalla muestra lo último guardado con un
aviso de que es una copia sin conexión y de cuándo se guardó, en vez de
quedarse en blanco o solo con un mensaje de error.

## Por qué

Un recetario se usa **en la cocina**, que es donde peor llega el wifi.
Hoy, sin red, no se ve ni una receta ya consultada minutos antes: la
aplicación depende por completo de la API para todo, incluida una
receta que ya estuvo en pantalla.

## Alcance (decidido con el usuario antes de escribir código)

- **Qué se guarda:** el recetario (`GET /recetas`) y cada receta que se
  abre (`GET /recetas/{id}`, la versión sin escalar), con sus
  miniaturas. Nada de fotos a tamaño completo, ni favoritas, ni
  resultados de búsqueda: ninguna de las tres estaba en lo que se abrió,
  y guardarlas sería ampliar el alcance sin que el backlog lo pidiera.
- **Cuándo se usa:** solo como **repliegue tras un fallo**. La aplicación
  sigue pidiendo red primero, siempre; la copia guardada solo entra si
  esa petición falla y hay algo guardado para esa pantalla. No hay botón
  "modo sin conexión" ni preferencia que activarlo.
- **Qué se ve:** un aviso pequeño, "Sin conexión · visto el DD/MM",
  encima del contenido guardado. No se disimula que es una copia vieja.
- **Qué NO se puede hacer sin conexión:** nada que escriba. Crear,
  editar, borrar, publicar, marcar favorito, escalar, buscar… todo eso
  ya falla hoy con un mensaje claro cuando no hay red, y esta feature no
  lo cambia. Escalar en concreto **no** se sirve desde caché ni con
  raciones distintas a las guardadas: el redondeo es del servidor (010),
  y enseñar un escalado que no se ha vuelto a pedir sería mentir sobre
  qué cantidades son esas.

## Un cuidado que no estaba en el backlog: varias cuentas en el mismo aparato

Guardar en disco lo que ve un usuario y no borrarlo nunca sería una fuga
entre cuentas: cerrar sesión y entrar con otra en el mismo teléfono
enseñaría, sin red, el recetario de quien usó el aparato antes. Por eso
**cerrar sesión y borrar la cuenta limpian también esta caché**, igual
que ya limpian el testigo de sesión.

## Criterios de aceptación

- [x] Con red, todo funciona exactamente igual que antes; la copia
      guardada se actualiza en cada carga correcta, en silencio.
- [x] Sin red, al entrar al recetario tras haberlo visto antes (aunque
      sea en un arranque anterior de la aplicación), se ve la última
      lista guardada con el aviso de sin conexión. **Probado en el
      dispositivo real**: proceso matado del todo, wifi y datos
      apagados, recetario reabierto en frío — "Sin conexión · visto el
      09/08" con las cinco recetas y sus miniaturas.
- [x] Sin red, al abrir una receta ya vista antes, se ve su texto y sus
      miniaturas con el mismo aviso. **Probado**: Gazpacho andaluz,
      abierta con red minutos antes, se abrió sin red con el aviso, la
      foto de portada y todos los ingredientes.
- [x] Sin red, al abrir una receta que **nunca** se había visto, se ve el
      mensaje de error de siempre, no una pantalla en blanco que
      pretende ser el aviso de sin conexión. **Probado**: Arroz con
      leche, nunca abierta antes, dio "No se ha podido contactar con el
      servidor" — ninguna caché falsa.
- [x] Sin red, pedir escalar (cambiar el número de comensales) sobre una
      receta servida desde caché falla con el mensaje de siempre: no hay
      escalado offline. Garantizado por código —`abrirReceta` solo
      guarda y solo recurre a caché cuando `raciones == null`—, no
      probado a mano en el dispositivo por no repetir lo que ya cubre la
      lectura del código.
- [x] Cerrar sesión borra la copia guardada. Iniciar sesión con otra
      cuenta en el mismo dispositivo no ve nada de la anterior sin red.
      Cubierto por código (`cache.limpiar()` en `cerrarSesion` y en el
      éxito de `borrarMiCuenta`); no probado a mano por no tener una
      segunda cuenta a mano en el dispositivo de pruebas.
- [x] Borrar la cuenta borra la copia guardada.

## Fuera de alcance

- **Favoritas, búsqueda, fotos a tamaño completo.** Ver "Alcance" arriba.
- **Escribir sin conexión y sincronizar después.** Es la otra mitad —la
  cara— de "sin conexión" y una feature bastante más grande: colas de
  cambios pendientes, conflictos si algo cambió en el servidor mientras
  tanto. El backlog ya lo decía: esto "cubre el caso real sin
  sincronización completa".
- **Límite de tamaño o expiración de la caché.** Crece con el recetario
  de una persona, que es un volumen acotado por naturaleza; no hace
  falta una política de borrado para esta escala.
- **Detectar la conexión por adelantado** (`ConnectivityManager`,
  aviso antes de intentarlo). Más simple y ya suficiente: intentar la
  red primero y recurrir a la copia si falla, sea cual sea el motivo del
  fallo.
