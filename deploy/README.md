# Despliegue

Recetas se publica con **`srv`** (skill `servidor`) en **agfserver-angel**, detrás del túnel de
Cloudflare `angelgf.com.es`. Todo lo que el servidor necesita saber está en `srv.json`, en la raíz
del repositorio.

```
Internet → Cloudflare → cloudflared → nginx :80 ─┬→ /apps/recetas/current/web  (estático)
                                                  └→ Kestrel :54009            (API)
```

| Pieza | Valor |
|---|---|
| Web | `https://recetas.angelgf.com.es` (Blazor WebAssembly) |
| API | `https://recetas-api.angelgf.com.es` (salud en `/salud`) |
| Puerto de Kestrel | `54009`, solo loopback (`api.puerto` en `srv.json`) |
| Usuario del servicio | `webapps` |
| Directorio base | `/apps/recetas`: `current`, `releases/`, `fotos/` |
| Base de datos | `recetas`, autenticación `peer` por socket Unix |
| Unidad de systemd | `recetas-api.service`, la genera `srv configurar` |
| Sitio de nginx | `deploy/nginx-recetas.conf`, que `srv configurar` copia tal cual |

## Publicar

Con todo en un commit (srv no publica con cambios sin confirmar):

```bash
srv estado              # release activa, commit y salud
srv subir               # ensayo: compila, empaqueta y dice qué cambia
srv subir --publicar    # sube, migra con el bundle de EF, cambia current y espera a /salud
srv volver              # ensayo de volver a la release anterior; con --publicar, de verdad
srv logs api            # journal de recetas-api
```

`srv subir --publicar` migra la base antes de cambiar de release y, si `/salud` no contesta, vuelve
sola a la anterior. Se conservan 5 releases.

- **La web llama a la API de `wwwroot/appsettings.Production.json`.** Blazor WASM es estático: la
  URL no se puede inyectar al arrancar. `appsettings.json` apunta a `localhost:5199` para
  desarrollo; al publicar, el entorno es `Production` y ese fichero manda. Es la única excepción
  a la regla de `.gitignore` que deja fuera los `appsettings.Production.json`: no lleva secretos,
  porque lo descarga cualquier navegador.
- **El sitio de nginx es propio** (`nginx` en `srv.json`), no la plantilla de srv, porque lleva la
  política de seguridad de contenido, el cacheo de `_framework/` e `index.html`, 10 MB para las
  fotos y la API sin caché. Si cambia el puerto de la API, hay que cambiarlo en los dos sitios.
- **`appsettings.Development.json` y la plantilla `Example` no se publican**
  (`CopyToPublishDirectory="Never"` en `Recetas.Api.csproj`, 045; srv además quita los
  `appsettings.Development.json` del paquete).
- La API se publica para `linux-x64`: el paquete lleva solo las librerías nativas de Linux de
  PaddleOCR y OpenCV, no las de Windows.
- **ImageSharp necesita la licencia de `sixlabors.lic`** (Community, gratuita), en la raíz y
  apuntada desde `Directory.Build.props`. Sin ella, desde ImageSharp 3.2.0 la compilación en
  Release falla (`No Six Labors license found`), y con ella el CI y `srv subir`; en Debug solo
  avisa. **Caduca el 2027-11-15** y solo se renueva en sus últimos 90 días (desde el 2027-08-17),
  en https://licensing.sixlabors.com/. Six Labors permite subirla a un repo público. No viaja en
  el paquete.

## Configuración de producción: `srv secreto`

La API lee su configuración de producción de variables de entorno, en `/etc/recetas/app.env`
(de root, 600). Las pone Angel en su terminal, una a una, con `srv secreto <NOMBRE>`; para ver
qué hay, `srv secreto --nombres` (solo nombres, nunca valores).

| Variable | Qué es |
|---|---|
| `ConnectionStrings__Recetas` | Cadena de conexión, sin contraseña (`peer`). La usan la API y las migraciones |
| `Jwt__ClaveDeFirma` | Clave de firma del JWT, 32 caracteres o más |
| `Jwt__Emisor`, `Jwt__Audiencia` | `recetas` por defecto en el código |
| `Correo__UsarBrevo`, `Correo__ClaveDeApi` | Envío real por Brevo y su clave |
| `Correo__CorreoRemitente`, `Correo__NombreRemitente`, `Correo__BaseDeLaWeb` | Remitente y base https de los enlaces |
| `Moderacion__CorreoDelResponsable` | Correo de la cuenta que modera |
| `Sugerencias__UsarServicioReal`, `Sugerencias__UrlBase`, `Sugerencias__Aplicacion` | Buzón de GestorSugerencias (032) |
| `Cors__Origenes__0` | `https://recetas.angelgf.com.es` |
| `Fotos__Directorio` | `/apps/recetas/fotos`, el dato `fotos` de `srv.json` |

> **`Moderacion__CorreoDelResponsable` tiene que ser el correo de una cuenta real de la
> aplicación.** Es quien recibe las denuncias y el único que puede retirar recetas publicadas
> ajenas, y se reconoce comparando ese valor con el correo del token. Si no coincide con ninguna
> cuenta, las denuncias llegan igual pero nadie puede actuar sobre ellas. La API arranca sin este
> valor: el fallo no se nota hasta que hay algo que moderar.

> **Cambiar `Jwt__ClaveDeFirma` invalida todas las sesiones abiertas.** No es grave —los usuarios
> vuelven a iniciar sesión—, pero conviene saberlo antes de regenerarla sin querer.

> Las variables de entorno de .NET usan `__` (dos guiones bajos) donde la configuración usa `:`.
> Y los arrays se indexan: `Cors__Origenes__0`.

`srv secreto` pregunta si reiniciar el servicio para que lea el valor nuevo.

## Correo (Brevo)

Sin esto el alta de usuarios **se rompe en silencio**: los mensajes salen pero acaban en spam, y el
usuario nunca recibe el enlace.

- Autenticar el dominio remitente en Brevo: añadir los registros **SPF y DKIM** que indique su
  panel al DNS de `angelgf.com.es` en Cloudflare.
- Verificar el remitente `no-responder@angelgf.com.es`.
- Comprobar el límite diario del plan contratado: agotarlo deja el registro inutilizable.

## Copia de seguridad: son DOS piezas

El volcado de PostgreSQL **no incluye las fotos**: los binarios viven en `/apps/recetas/fotos` y la
base de datos solo guarda la referencia. Una copia que cubra solo la base de datos restauraría las
recetas con las imágenes rotas.

**La base de datos ya está cubierta** por `/opt/scripts/pgbackup.sh`, que recorre todas las bases
del servidor y rota siete días.

**Las fotos las cubre `backup-ficheros.sh`**, en esta misma carpeta. Instalarlo:

```bash
sudo cp deploy/backup-ficheros.sh /opt/scripts/
sudo chmod +x /opt/scripts/backup-ficheros.sh
```

Y en el cron de root, media hora después del de PostgreSQL para no solaparlos:

```
30 2 * * * /opt/scripts/backup-ficheros.sh >> /var/log/backup-ficheros.log 2>&1
```

Sigue la convención de `pgbackup.sh` —un archivo por día de la semana, rotación de siete— y deja
las copias en `/var/backups/ficheros`, con permisos `700` en el directorio y `600` en los archivos:
llevan las fotos de los usuarios dentro.

Hace tres cosas que el de PostgreSQL no hace, y que conviene mantener:

- **Escribe en un `.parcial` y renombra al terminar.** Si el proceso muere a medias, queda un
  archivo con nombre evidente y **no se ha destruido la copia buena** de la semana anterior.
- **Comprueba que el archivo se puede leer** (`tar -tzf`) antes de darlo por bueno. Un disco lleno
  produce un `.tar.gz` corrupto que si no, nadie descubre hasta el día que hace falta.
- **Comprueba el espacio libre** antes de empezar. Una copia que llena el disco tumba la aplicación
  que pretendía proteger.

Que `tar` devuelva `1` no es un fallo: significa que un archivo cambió mientras se leía, normal con
la aplicación en marcha. Se registra como aviso.

`srv configurar` deja `/apps/recetas/fotos` de `webapps` con modo 2770: el cron de root la sigue
leyendo, y nginx no la necesita (las fotos las sirve la API, con autenticación).

#### Fuera del servidor

Una copia en el mismo disco que los datos cubre un borrado accidental, no que la máquina se muera.
Las dos piezas se sincronizan con OneDrive por `rclone`, cada una en su línea del cron de root:

```
37 2 * * * rclone sync /var/backups/postgresql onedrive:/Backups/postgresql --config /home/angel/.config/rclone/rclone.conf --log-file=/var/log/rclone_backup_2.log
45 2 * * * rclone sync /var/backups/ficheros   onedrive:/Backups/ficheros   --config /home/angel/.config/rclone/rclone.conf --log-file=/var/log/rclone_backup_ficheros.log
```

Tres detalles que no son casuales:

- **`--config` explícito.** El cron corre como root, y `rclone` buscaría su configuración en
  `/root/.config`, donde no está: la cuenta está autorizada en el perfil de `angel`. Sin esa
  opción, `rclone` arranca con los valores por defecto y no encuentra ningún remoto.
- **Las 2:45.** La copia de ficheros termina a las 2:30 y la sincronización de PostgreSQL arranca a
  las 2:37. Dos `rclone` simultáneos contra la misma cuenta pueden estorbarse al refrescar el
  testigo de acceso.
- **`sync`, no `copy`.** Refleja el origen, así que la rotación de siete días se mantiene también en
  OneDrive en vez de acumular archivos para siempre.

  **El precio de `sync` es que borra en destino lo que no esté en origen.** Si un día la copia
  local fallara y dejara el directorio vacío, la sincronización se llevaría por delante la copia
  remota. Por eso `backup-ficheros.sh` descarta los archivos incompletos en lugar de dejarlos a
  medias, y no toca la copia del día anterior hasta tener la nueva verificada.

> **Lo que sube a OneDrive son fotos de las casas de los usuarios.** Va sin cifrar, en una cuenta
> personal. Si algún día eso deja de ser suficiente, `rclone` tiene un remoto `crypt` que cifra en
> origen y no cambia nada más del procedimiento.

#### Restaurar

```bash
sudo -u webapps psql recetas < Copia_recetas_N.sql
sudo tar -xzf Copia_ficheros_recetas_N.tar.gz -C /apps/recetas
sudo chown -R webapps:webapps /apps/recetas/fotos
```

**Probado el 7 de agosto de 2026**: copia de las 14 fotos de producción, restaurada en un
directorio limpio y comparada con `diff -r` contra el original. Idénticas, miniaturas incluidas.

**Y el 8 de agosto, el ciclo completo pasando por OneDrive:**

```bash
sudo rclone copy onedrive:/Backups/ficheros/Copia_ficheros_recetas_6.tar.gz /tmp/desde-onedrive/ \
    --config /home/angel/.config/rclone/rclone.conf
sudo rm -rf /tmp/verifica && sudo mkdir -p /tmp/verifica
sudo tar -xzf /tmp/desde-onedrive/Copia_ficheros_recetas_6.tar.gz -C /tmp/verifica
sudo diff -r /apps/recetas/fotos /tmp/verifica/fotos && echo "IDENTICAS"
sudo rm -rf /tmp/desde-onedrive /tmp/verifica
```

Una copia que no se ha restaurado nunca no es una copia, y una copia remota que nunca se ha bajado
tampoco. **Conviene repetir esta comprobación de vez en cuando**: lo que se estropea en silencio no
suele ser el script, sino el testigo de acceso a OneDrive, que caduca sin avisar a nadie.

## La IP real del cliente

Cloudflare → cloudflared → nginx → Kestrel: **todos los saltos son locales**, así que sin cabeceras
de reenvío cada petición llegaría a la API como `127.0.0.1` y el limitador metería a todos los
usuarios en el mismo cubo. Bastaría un visitante activo para dejar a los demás sin alta y sin
inicio de sesión.

Lo resuelven dos piezas que hay que mantener juntas: nginx **sobrescribe** `X-Forwarded-For` con
`$srv_ip_real` (la cabecera `Cf-Connecting-Ip`, del `srv.conf` que instala `srv servidor
preparar`) —no lo acumula, o un cliente podría inyectar entradas falsas— y la API confía en un
único salto, solo desde loopback. El log de nginx guarda también la IP real (034): formato
`srv_combined`.

**Comprobado el 9 de agosto de 2026 en producción.** La prueba, por si hay que repetirla tras tocar
nginx o el túnel:

```bash
# 1. Agotar el límite desde fuera: 10 permitidos, el 11 debe dar 429.
for i in $(seq 1 11); do
  curl -s -o /dev/null -w "%{http_code}\n" -X POST https://recetas-api.angelgf.com.es/sesiones \
    -H 'Content-Type: application/json' \
    -d '{"correo":"sonda@ejemplo.com","contrasena":"credencial-falsa-1234"}'
done

# 2. Y acto seguido, desde el servidor y directo a Kestrel:
curl -s -o /dev/null -w "%{http_code}\n" -X POST http://127.0.0.1:54009/sesiones \
  -H 'Content-Type: application/json' \
  -d '{"correo":"sonda@ejemplo.com","contrasena":"credencial-falsa-1234"}'
```

**`401` en el segundo paso significa que funciona**: los cubos son distintos. Un `429` significaría
que el tráfico externo se está identificando como local, es decir, que las cabeceras no llegan.

## Vigilancia

`GET /salud` responde `200` solo si **la base de datos responde y el disco de las fotos acepta
escrituras con espacio suficiente**; si algo falla, `503` y el cuerpo dice qué pieza. `srv subir`
y `srv configurar` esperan a que conteste antes de dar una release por buena. Está pensado también
para una sonda externa: apunta un monitor —UptimeRobot, Better Stack o equivalente— a
`https://recetas-api.angelgf.com.es/salud` cada pocos minutos.

**Externo, no en el servidor.** Un vigilante que vive en la máquina que vigila se cae con ella, que
es justo cuando hace falta.

El umbral de espacio libre es `Fotos:MinimoDeEspacioLibreEnMb`, 200 MB por defecto. Ese disco lo
comparten las fotos y las copias de seguridad de todas las aplicaciones del servidor.

## Volver atrás

`srv volver` (ensayo) dice a qué release volvería y avisa si alguna posterior migró la base.

> **Las migraciones no se revierten solas.** Si la release fallida cambió el esquema, volver al
> código anterior no deshace ese cambio. Mientras las migraciones sean aditivas no hay problema;
> una que borre o renombre columnas exige un plan de vuelta atrás propio.
