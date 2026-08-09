# 032 · Enviar sugerencias — Plan

## Enfoque

Calco exacto del correo transaccional (Brevo): un puerto en el dominio,
dos adaptadores (uno real por HTTP, uno de consola para desarrollo), y un
caso de uso en `Aplicacion` que resuelve el correo del usuario y traduce
el fallo en un resultado, no en una excepción que suba hasta el endpoint.

## Implementación

1. **`Recetas.Dominio.Puertos.IEnviadorDeSugerencias`** —
   `Task EnviarAsync(CorreoElectronico correo, string texto, CancellationToken)`.
   Lanza si falla, igual que `IEnviadorDeCorreo`.
2. **`Recetas.Contratos.Sugerencias.PeticionDeSugerencia`** —
   `[Required, MaxLength(2000)] string Texto`.
3. **`Recetas.Aplicacion.Sugerencias.EnviarSugerencia`** — resuelve el
   usuario por id, llama al enviador, atrapa el fallo y devuelve
   `ResultadoDeSugerencia.Correcto` o `.NoSePudoEnviar`. A diferencia de
   `GestionDeDenuncias`, **no hay nada que guardar antes**: no hay "ya
   está hecho aunque el aviso falle" posible aquí.
4. **`Recetas.Infraestructura.Sugerencias`**:
   - `OpcionesDeSugerencias` — `UrlBase` (por defecto la real),
     `Aplicacion` (por defecto `"Recetas"`), `ClaveDeApi` (opcional).
   - `EnviadorDeSugerenciasHttp` — `POST api/Sugerencias` con
     `{ aplicacion, email, texto }`. Si `ClaveDeApi` no está vacía, se
     manda como cabecera `api-key` (mismo nombre que ya usa Brevo); si
     está vacía, no se manda ninguna, que es lo que pide el contrato
     publicado hoy.
   - `EnviadorDeSugerenciasDeConsola` — registra en el log, no envía
     nada. Por defecto en desarrollo, mismo criterio que `UsarBrevo`.
5. **`Recetas.Api.Endpoints.SugerenciasEndpoints`** — `POST /sugerencias`,
   `RequireAuthorization`, límite de frecuencia propio
   (`LimitesDePeticiones.Sugerencia`). `204` en éxito; `502` con mensaje
   claro si `NoSePudoEnviar` — es un fallo de un servicio dependiente, no
   del propio servidor.
6. **Web** — `ClienteDeApi.EnviarSugerenciaAsync(texto)`; sección nueva
   en `MiCuenta.razor`, junto a cambiar la contraseña y exportar los
   datos.
7. **Android** — `ClienteDeApi.enviarSugerencia(texto)`,
   `AppViewModel.enviarSugerencia(texto)`; sección nueva en
   `PantallaDeAjustes`, mismo patrón que "Cambiar mi contraseña" (028).

## Decisiones

- **El correo lo resuelve el servidor, nunca el cliente.** Mismo criterio
  que el resto de la API: el cliente no dice quién es, lo dice el token.
- **El fallo del envío se le devuelve al usuario.** Ver spec, "la
  asimetría con las denuncias". No hay nada que guardar aquí, así que
  tragarse el error perdería la sugerencia sin que nadie se enterase.
- **Sin cabecera de autenticación por defecto contra el gestor de
  sugerencias**, porque el OpenAPI publicado no la exige. `ClaveDeApi`
  queda lista pero vacía, para no bloquear la feature en algo que no se
  puede confirmar sin desplegar y probar contra el servicio real.
- **Sin `tipo`.** El campo existe en el contrato pero sin nombres de
  valor confirmados; mandar un número adivinado sería peor que no
  mandarlo.

## Riesgos

- **El gestor de sugerencias exige en producción algo que el contrato
  publicado no refleja** (una cabecera, un formato distinto). Mitigado
  parcialmente por `ClaveDeApi` opcional; si hiciera falta algo más, se
  ajusta en `EnviadorDeSugerenciasHttp`, una pieza aislada.
- **Límite de frecuencia mal calibrado.** Mismo patrón que `Denuncia`
  (10 por hora): generoso para un uso normal, estrecho para abuso.
