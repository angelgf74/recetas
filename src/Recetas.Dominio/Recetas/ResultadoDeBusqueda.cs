namespace Recetas.Dominio.Recetas;

/// <summary>
/// Una receta encontrada, junto con lo que dice esta búsqueda en concreto sobre
/// ella (038). No es un atributo de <see cref="Receta"/>: depende de qué se haya
/// escrito en "Lo que tienes", no de la receta misma.
/// </summary>
/// <param name="IngredientesQueFaltan">
/// Cuántos ingredientes de la receta no están en <see cref="CriteriosDeBusqueda.Tengo"/>.
/// <c>null</c> cuando no se ha usado ese campo: no hay nada que contar.
/// </param>
/// <param name="IngredientesTotales">
/// Cuántos ingredientes lleva la receta en total. Junto con
/// <paramref name="IngredientesQueFaltan"/> arma el "te faltan N de M" de la
/// interfaz. También <c>null</c> cuando no se ha usado "Lo que tienes".
/// </param>
public sealed record ResultadoDeBusqueda(Receta Receta, int? IngredientesQueFaltan, int? IngredientesTotales);
