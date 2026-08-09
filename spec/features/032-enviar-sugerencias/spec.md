# 032 · Enviar sugerencias

**Estado:** hecha

## Qué hace

Desde la web y desde Android, con la sesión iniciada, se puede escribir una
sugerencia y enviarla. Llega al gestor de sugerencias externo
(`gestorsugerencias-api.angelgf.com.es`), el mismo que ya usan otras
aplicaciones de este mismo autor, con el correo de la cuenta para poder
responder.

## Por qué

Hoy no hay ningún canal para que quien usa el producto proponga algo. El
backlog lo dejó anotado con tres decisiones sin tomar; esta feature las
resuelve antes de escribir código.

## Las tres decisiones que el backlog dejó pendientes

- **Quién llama.** La API de Recetas, no el cliente directamente. Mismo
  patrón que ya existe con Brevo para el correo: ninguna llamada saliente
  sale del navegador ni del móvil. Evita CORS en el gestor de sugerencias
  y dos sitios distintos decidiendo qué hacer si está caído.
- **Qué se envía.** Texto de la sugerencia y el correo de la cuenta, para
  poder responder. El correo lo saca el servidor del usuario autenticado
  —nunca del cuerpo de la petición—, igual que el resto de endpoints que
  no confían en que el cliente diga quién es. Entra un tercero nuevo en
  la política de privacidad, igual que Brevo.
- **Cómo se autentica.** El endpoint de Recetas exige JWT, como todo salvo
  registro e inicio de sesión: un buzón abierto es spam ajeno. Contra el
  gestor de sugerencias, el contrato publicado
  (`gestorsugerencias-api.angelgf.com.es/openapi/v1.json`) no exige nada
  para `POST /api/Sugerencias` —sin `securitySchemes` en el documento—,
  así que no se manda ninguna cabecera. Queda una clave opcional en
  configuración por si el servicio real la exige aunque el contrato
  publicado no la refleje: activarla es una línea, no un despliegue.

## El contrato externo (confirmado contra el OpenAPI publicado)

`POST /api/Sugerencias`, cuerpo JSON:

```json
{ "aplicacion": "Recetas", "email": "...", "texto": "...", "tipo": 1 }
```

`aplicacion`, `email` y `texto` son obligatorios (máx. 200, 200 y 2000
caracteres). `tipo` es opcional; se omite del todo si no se elige, en vez
de mandar `null`.

**Los valores de `tipo` no salen del OpenAPI** —ese documento solo dice
que es un entero, sin nombres de valor—, sino del propio formulario
público del gestor de sugerencias, que los lista en este orden:

| Valor  | Nombre               |
|--------|-----------------------|
| `0`    | Mejora                |
| `1`    | Nueva funcionalidad    |
| `2`    | Reporte de error       |
| `3`    | Pregunta de soporte    |
| `4`    | Otra consulta          |

Es una inferencia razonable —un desplegable de un enumerado casi siempre
sigue su orden de declaración— pero no una confirmación del contrato en
sí: si el gestor cambiara ese enumerado, esto se desincronizaría sin
ningún aviso. Queda anotado en `TipoDeSugerencia.cs`.

## Una asimetría con las denuncias que hay que tener presente

La 015 guarda la denuncia **antes** de avisar por correo, así que si el
aviso falla la denuncia sigue existiendo: el fallo se registra y no se le
cuenta al usuario. Una sugerencia **no se guarda en ningún sitio de este
proyecto** —se relaya, nada más—, así que si el envío falla no queda
ningún rastro. Por eso aquí el fallo **sí** se le devuelve al usuario, con
un mensaje que invita a reintentarlo: tragárselo como en la 015 dejaría
sugerencias perdidas sin que nadie se enterara, ni el usuario ni el
proyecto.

## Criterios de aceptación

- [x] `POST /sugerencias` exige sesión iniciada. Cubierto por
      `SinSesion_Responde401`.
- [x] Con texto vacío o de más de 2000 caracteres, `400`. Cubierto por
      `TextoVacio_Responde400` y `TextoDemasiadoLargo_Responde400`.
- [x] En éxito, `204` y el gestor de sugerencias recibe `aplicacion`,
      `email` (el de la cuenta) y `texto`. Cubierto por
      `Correcto_Responde204YLlegaConElCorreoDeLaCuenta` y
      `ElCorreoLoDecideElServidor_NoElCuerpoDeLaPeticion`.
- [x] Si el gestor de sugerencias falla o no responde, la petición
      responde con un error claro, no un `204` que no fue tal. Cubierto
      por `FalloDelGestorExterno_Responde502YNoOculta400`, con sabotaje
      verificado: forzado a devolver `204` en ese caso, el test cae;
      revertido, vuelve a pasar.
- [x] Límite de frecuencia propio, igual que denunciar o cambiar la
      contraseña (`LimitesDePeticiones.Sugerencia`, 10 por hora).
- [x] La web ofrece enviar una sugerencia desde "Mi cuenta".
- [x] Android ofrece lo mismo desde Ajustes, junto a lo demás que ya vive
      ahí.
- [x] Web y Android ofrecen elegir el tipo (desplegable, "Mejora" por
      defecto); el servidor lo traduce a texto→enumerado→entero, igual
      que ya hace con el tipo de plato o el motivo de denuncia, y
      rechaza con `400` uno que no exista. Cubierto por
      `ConTipo_LoTraduceYLoManda`, `SinTipo_LoManda_Null` y
      `TipoInexistente_Responde400`; sabotaje verificado en el camino de
      validación.

**No comprobado a mano en un navegador**: la página de Blazor WASM no
respondió a la captura de pantalla del automatismo tras varios intentos
(quedó "ocupada" para el inyector de script, probablemente por el aviso
de mantener la pantalla encendida u otro trabajo en segundo plano). Se
paró ahí en vez de insistir en bucle; la cobertura de esta parte queda en
la lectura del código (mismo patrón exacto que "Cambiar mi contraseña",
que tampoco tiene test de interfaz) y en que compila sin avisos.

## Fuera de alcance

- **Ver las sugerencias enviadas.** El gestor de sugerencias tiene su
  propia API de lectura (`GET /api/Sugerencias`) y su propio panel; este
  producto no construye una vista de eso.
- **Adjuntar capturas de pantalla.** El contrato del gestor no tiene
  ningún campo para archivos.
