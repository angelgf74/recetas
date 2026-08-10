# 035 · Cerrar sesiones al cambiar la contraseña

**Estado:** hecha

## Qué hace

Cambiar la contraseña (023) o restablecerla por correo (008) **cierra todas
las sesiones abiertas** en cualquier dispositivo: cualquier JWT emitido antes
del cambio deja de valer en la siguiente petición que haga. Lo mismo si la
cuenta se borra (016) — ese cierre ya ocurría de hecho, pero ahora es una
garantía, no una casualidad de que el usuario ya no exista.

Además, desde "Mi cuenta" (web) y "Ajustes" (Android) hay un botón **"Cerrar
todas las sesiones"** que hace lo mismo sin tocar la contraseña: útil si se
sospecha que otro dispositivo (un móvil prestado, un ordenador compartido)
sigue con la sesión abierta.

## Por qué

Estaba anotado como limitación conocida desde la propia 008: *"Restablecer
la contraseña no cierra las sesiones abiertas. Un JWT emitido antes del
cambio sigue valiendo hasta siete días"* (`tech-stack.md`, y repetido en el
"Fuera de alcance" de la 023). No era un descuido: la 002 eligió JWT **sin
estado** a propósito, y cerrar sesiones exige justo lo contrario —comprobar
algo en la base de datos en cada petición—. Se dejó anotado para decidirlo
aparte, no arreglarlo de pasada. Esta feature toma esa decisión.

El caso que de verdad importa: alguien cambia la contraseña **porque
sospecha que otra persona la tiene**. Sin esto, esa otra persona sigue
dentro con el JWT viejo hasta que caduque —hasta siete días—, y cambiar la
contraseña no ha servido de nada frente a ese ataque concreto.

## La decisión de arquitectura

**Versión de credenciales**, no lista de revocación por token. `Usuario`
suma un contador (`VersionDeCredenciales`), metido en el JWT como claim al
emitirlo. En cada petición autenticada, un `JwtBearerEvents.OnTokenValidated`
compara ese claim contra el valor actual en la base de datos —una consulta
indexada por `Id`, no el `Usuario` completo— y falla la autenticación
(`401`) si no coincide.

- **Se prefirió a una tabla de tokens revocados** porque no hace falta
  revocar un token suelto: el caso que importa es "todos los de esta
  cuenta", no "este de aquí". Una tabla de revocación además exige
  purgarla por caducidad y es más almacenamiento para resolver un problema
  más pequeño que el que hay.
- **Vuelve a poner una consulta en el camino de cada petición
  autenticada**, justo lo que la 002 evitó al elegir JWT sin estado. Es una
  decisión de arquitectura consciente, no un descuido: la consulta es
  barata (una fila por `Id`, con índice de clave primaria) y el coste de
  seguir sin poder cerrar una sesión robada es mayor que el de esa
  consulta.
- **Cierra también el hueco de la baja** (016): hoy, borrar la cuenta deja
  el JWT firmado y válido hasta que caduca, aunque ya no quede ninguna fila
  que leer con él; casi todos los endpoints ya fallan porque necesitan al
  usuario para algo, pero no por diseño. Con la comprobación en cada
  petición, un usuario borrado falla siempre, por la misma vía y a
  propósito.

## Efecto del despliegue: cierra las sesiones existentes una vez

Los JWT ya emitidos **antes de desplegar esta feature** no llevan el claim
nuevo. La primera petición de cada uno de ellos, tras el despliegue, falla
igual que si la versión no coincidiera: **todo el mundo tiene que volver a
iniciar sesión una vez**, el día del despliegue. Es un efecto secundario
aceptado, no un fallo: fallar cerrado (token sin el claim → inválido) es
la opción segura, la alternativa sería tratar "sin claim" como "válido
siempre", que reintroduciría el mismo hueco que esta feature cierra.

## Fuera de alcance

- **Tokens de refresco.** El backlog los mencionaba junto a esto; se
  decide aparte, y no cambia nada de esta feature: el JWT sigue durando lo
  mismo (7 días).
- **Revocar un dispositivo suelto**, dejando el resto con sesión abierta.
  Solo "todos a la vez". Ver la decisión de arquitectura.
- **Avisar por correo** de que se han cerrado las sesiones. `CambiarContrasena`
  (023) ya avisa de que la contraseña cambió; no hay un aviso aparte para el
  botón manual, que es una acción explícita del propio usuario en su propia
  sesión.

## Criterios de aceptación

- [x] Cambiar la contraseña (023) invalida cualquier JWT emitido antes: una
      petición posterior con el token viejo responde `401`. Cubierto por
      `CambiarContrasena_InvalidaElTokenAnterior`, con sabotaje verificado.
- [x] Restablecer la contraseña por correo (008) hace lo mismo. Cubierto
      por `RestablecerContrasena_InvalidaElTokenAnterior`.
- [x] El JWT recién emitido tras el cambio sigue funcionando. Cubierto por
      `DespuesDeCambiar_UnTokenNuevoSigueValiendo`.
- [x] El botón "Cerrar todas las sesiones" invalida el JWT actual también.
      Cubierto por `CerrarTodasLasSesiones_InvalidaElPropioToken`, con
      sabotaje verificado.
- [x] Un usuario borrado (016) no puede seguir usando un JWT emitido antes
      de borrarse. Cubierto por `UsuarioBorrado_NoPuedeSeguirUsandoSuToken`,
      con sabotaje verificado.
- [x] Una petición sin token, o con un token cuya firma o caducidad no
      valen, sigue respondiendo `401` exactamente igual que hoy. Cubierto
      por la suite completa de integración en verde (ninguna prueba
      existente de autenticación cambió de resultado).
- [x] Iniciar sesión y usar la aplicación con normalidad no cambia. Cubierto
      por que el resto de `Recetas.Api.Tests` (193 pruebas) sigue en verde
      sin haberlo tocado.
- [x] Un JWT sin el claim nuevo —los emitidos antes del despliegue— no
      vale. Cubierto por `UnTokenSinLaVersionDeCredenciales_NoVale`, con
      sabotaje verificado.

**No probado a mano en un navegador.** La cobertura queda en la suite de
integración (que ejercita exactamente el mismo camino HTTP que usa la web:
cambiar la contraseña, cerrar todas las sesiones, y comprobar el `401`
siguiente) y en la lectura del código de `MiCuenta.razor` y
`PantallaDeAjustes.kt`, que siguen el mismo patrón exacto que otras
secciones de esas pantallas.
