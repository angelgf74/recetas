# 039 · Tiempo de preparación buscable

**Estado:** hecha

## Qué hace

Una receta puede decir cuántos minutos lleva prepararla —campo opcional,
como las raciones (010)—. La búsqueda suma un criterio "Listo en máximo N
minutos", que descarta las recetas más lentas que eso. El tiempo se
muestra en la ficha y en cada resultado de búsqueda.

## Por qué

`mission.md` pone la búsqueda como función central: "encontrar la receta
correcta, no acumular". El tiempo disponible es, con lo que hay en la
despensa (038), el otro criterio real con el que alguien decide qué
cocinar hoy — "tengo media hora" es una pregunta tan legítima como "tengo
tomate". No es planificar menús: sigue siendo una búsqueda puntual, no un
calendario.

## Opcional, sin valor por defecto

Mismo argumento que la 010 con las raciones: las recetas que ya existen no
dicen cuánto tardan, y ponerles un valor inventado sería peor que no decir
nada. Sin el dato, esa receta simplemente no entra en una búsqueda por
tiempo — no se le asigna ni "rápida" ni "lenta" por defecto.

## El filtro es un techo, no un rango

Se pide "como mucho N minutos", no un mínimo y un máximo. Es como se
plantea la pregunta real ("¿qué hago en menos de media hora?"); un rango
con dos extremos opcionales añadiría un campo más al formulario para un
caso de uso que nadie ha pedido. Una receta **sin** tiempo declarado no
puede confirmar que cumple el techo, así que no entra en el resultado
mientras el filtro esté puesto — igual que "Ingredientes" (006) descarta lo
que no puede confirmar que los lleva.

## A diferencia de "Raciones", sí se muestra en los listados

`Raciones` no entra en `ResumenDeReceta` (el listado no lo necesitaba).
Aquí sí: es la propia columna de la receta, sin ninguna consulta ni
relación de más que traer —a diferencia de "Ingredientes", que si se
mostrara en un listado multiplicaría las filas leídas—, y sin verlo en
cada resultado el filtro nuevo no se explica por sí solo: alguien busca
"máximo 30 minutos" y necesita ver cuánto tarda cada receta encontrada
para que el orden y el filtro tengan sentido.

## Criterios de aceptación

- [x] Crear o editar una receta admite un tiempo de preparación opcional,
      en minutos. Cubierto por `TiempoDePreparacionTests` (crear, editar,
      quitarlo).
- [x] Fuera de rango, `400` — igual que las raciones fuera de rango.
      Cubierto por `Crear_FueraDeRango_Responde400` (0, -1, 601) y por
      `TiempoMaximoInvalido_Responde400` en la búsqueda.
- [x] La ficha muestra el tiempo cuando la receta lo declara. Cubierto por
      `Crear_ConTiempoValido_LoGuardaYLaFichaLoDevuelve`.
- [x] La búsqueda admite un tope de minutos; las recetas con un tiempo
      mayor no aparecen. Cubierto por `TiempoMaximo_DescartaLoMasLento`.
- [x] Una receta sin tiempo declarado no aparece cuando el filtro está
      puesto, aunque por lo demás cumpliera todo. Cubierto por
      `TiempoMaximo_DescartaLoQueNoDeclaraTiempo`.
- [x] Sin el filtro de tiempo, la búsqueda no cambia: mismos resultados,
      mismo orden que hoy. Cubierto por `SinTiempoMaximo_MismoComportamientoQueHoy`
      y por las pruebas preexistentes de `BusquedaTests`, ninguna tocada.
- [x] Cada resultado de búsqueda —y del recetario y de favoritos— trae el
      tiempo de preparación si la receta lo tiene. Cubierto por
      `ElResultado_TraeElTiempoDePreparacion` y `ElRecetario_TambienLoTrae`.
- [x] Se combina con el resto de criterios (006/038) sin conflicto.
      Cubierto por `TiempoMaximo_SeCombinaConIngredienteYTengo`, con
      sabotaje verificado en el filtro (`<=` invertido a `>=`).

**No probado a mano en un navegador o en Android**: la cobertura de
integración ejercita exactamente el mismo camino HTTP que usan los tres
clientes (37 pruebas en `BusquedaTests`/`TiempoDePreparacionTests`, más
`CoherenciaDeContratosTests` y `TiempoDePreparacionDeRecetaTests` en el
dominio), y los cambios de interfaz siguen el mismo patrón visual que
"Raciones", verificado por lectura y por que compila sin avisos en los
tres proyectos.

## Fuera de alcance

- **Rango con mínimo y máximo.** Ver "El filtro es un techo, no un
  rango".
- **Rellenarlo al importar (011/027/033).** `schema.org/Recipe` tiene
  `prepTime`/`totalTime` en formato ISO 8601 (`PT30M`), pero el roadmap no
  lo pide y añadir un analizador de duraciones a los tres lectores es una
  feature aparte, no una línea suelta de esta.
- **Tiempo total vs. tiempo activo** (preparación frente a horno/nevera
  sin intervención). Un único campo, como todo lo demás en este producto:
  simple antes que exhaustivo.
