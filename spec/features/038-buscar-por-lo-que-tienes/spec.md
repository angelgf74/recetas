# 038 · Buscar por lo que tienes

**Estado:** hecha

## Qué hace

Un campo nuevo en la búsqueda, "Lo que tienes", donde se escriben —separados
por comas, igual que "Ingredientes" y "Etiquetas"— los ingredientes que hay
en casa. Los resultados se ordenan por cuántos ingredientes de la receta
**no** están en esa lista: primero las que ya se pueden cocinar tal cual,
luego las que piden una cosa más, y así. Cada resultado dice "Te faltan N de
M" (o "Tienes todo lo que hace falta" cuando N es 0).

No es un filtro: una receta a la que le falta todo sigue apareciendo, solo
que al final. Es una forma de ordenar lo que ya se ve, no de excluir nada.

## Por qué

La búsqueda por ingredientes (006) ya existe, pero exige que la receta
lleve **todos** los que se piden —afinar, no explorar—. El caso real que
falta es el contrario: "tengo esto en la nevera, ¿qué puedo hacer". `mission.md`
lo llama "encontrar antes que acumular"; esto lo lleva al punto en que
importa de verdad: no solo encontrar la receta correcta, sino la que se
puede cocinar **ahora**, sin salir a comprar.

La 006 dejó anotado "ordenar por relevancia" como fuera de alcance, porque
sin un caso de uso real puntuar coincidencias sería adivinar qué pesa más.
Esta feature aporta ese caso de uso concreto —cuántos ingredientes faltan—
y con él, un criterio de orden que no había que inventar.

## Cómo se marca lo que tienes

**Mismo campo de texto libre separado por comas** que ya usan "Ingredientes"
y "Etiquetas", no un catálogo con el que marcar de una lista. No existe hoy
ningún endpoint de catálogo de ingredientes con el que ofrecer
autocompletar o chips, y construirlo sería una feature aparte con su propio
alcance. El texto se compara igual que en el filtro de ingredientes: contra
el nombre normalizado (minúsculas, sin acentos), por subcadena — "tomate"
encuentra una receta que pide "tomates".

## Coincide con el mismo ingrediente que el filtro de "Ingredientes", pero no es lo mismo

Los dos campos conviven en el mismo formulario y se pueden usar juntos:
"Ingredientes" sigue siendo Y-obligatorio (006, sin tocar), "Lo que tienes"
solo ordena. Buscar con los dos a la vez es "de las que llevan
obligatoriamente col, dame primero las que pueda hacer ya con lo que tengo
en la despensa".

## Criterios de aceptación

- [x] Con "Lo que tienes" vacío, la búsqueda se comporta exactamente igual
      que hoy: mismo orden (fecha de modificación), sin el campo nuevo en
      la respuesta. Cubierto por `SinTengo_LosDosCamposNuevosVienenNulos` y
      por las 18 pruebas preexistentes de `BusquedaTests`, sin tocar
      ninguna, en verde.
- [x] Con ingredientes marcados, los resultados salen ordenados por menos
      ingredientes que faltan primero. Cubierto por
      `Tengo_OrdenaPorMenosFaltantesPrimero`, sabotaje verificado.
- [x] Cada resultado, cuando se ha usado "Lo que tienes", trae cuántos le
      faltan y cuántos ingredientes tiene en total. Cubierto por
      `Tengo_DiceCuantosFaltanYElTotal`.
- [x] Una receta a la que le falta todo sigue apareciendo en los
      resultados, la última: no es un filtro. Cubierto en el mismo test de
      orden.
- [x] El filtro Y de "Ingredientes" (006) sigue exigiendo que estén todos,
      sin cambios; los dos campos se combinan cuando se usan a la vez.
      Cubierto por `Tengo_SeCombinaConElFiltroYDeIngredientes`.
- [x] La comparación es por subcadena, igual que "Ingredientes": "tomate"
      cuenta como tenido si la receta pide "tomates". Cubierto por
      `Tengo_PorSubcadena_TomateEncuentraTomates`.
- [x] La paginación (029) sigue funcionando con el orden nuevo: pedir la
      página siguiente no repite ni salta resultados. Cubierto por
      `Tengo_Paginacion_NoRepiteNiSalta`.

**No probado a mano en un navegador o en Android**: la cobertura de
integración ejercita exactamente el mismo camino HTTP que usan los tres
clientes, y los cambios de interfaz (un campo de texto más, un texto de
resultado) siguen el mismo patrón visual que los campos ya existentes de
"Ingredientes"/"Etiquetas", verificado por lectura y por que compila sin
avisos en los tres proyectos (`dotnet build`, `dotnet test`,
`gradlew test`/`assembleDebug`).

## Fuera de alcance

- **Catálogo de ingredientes con autocompletar o chips.** Ver "Cómo se
  marca lo que tienes". Si algún día hace falta, es una feature aparte con
  su propio endpoint.
- **Cantidades.** "Tener un ingrediente" es binario, no importa cuánto:
  decidir si 200 g bastan para una receta que pide 500 g es una feature
  bastante más grande, y el caso de uso real —"¿qué puedo cocinar sin ir a
  comprar?"— no lo necesita para ser útil.
- **Guardar la despensa entre búsquedas.** Cada búsqueda es independiente;
  no hay un "mi despensa" persistente. Si hiciera falta, es la idea
  "Recordar el último filtro de búsqueda" del backlog, no esta.
