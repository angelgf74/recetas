// Monta las capturas de la ficha (titular arriba, pantalla de la app debajo) a 1080x2160,
// la proporción 2:1 que Play admite como máximo.
// Las pantallas sin titular están en crudas/ (1080x2424, de capturar.mjs).
// Uso: node componer.mjs   (deja el resultado en ../../../listing/es-ES/images/phoneScreenshots/)
import { execFileSync } from 'node:child_process';
import { mkdirSync, writeFileSync, rmSync } from 'node:fs';
import { dirname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const AQUI = dirname(fileURLToPath(import.meta.url)).replaceAll('\\', '/');
const SALIDA = resolve(AQUI, '../../../listing/es-ES/images/phoneScreenshots').replaceAll('\\', '/');
const TMP = `${AQUI}/tmp`;
const CHROME = 'C:/Program Files/Google/Chrome/Application/chrome.exe';

// En el orden de la ficha: [pantalla de crudas/, titular, subtítulo].
const CAPTURAS = [
  ['1-recetario', 'Tu recetario, siempre a mano', 'Todas tus recetas, cada una con su foto'],
  ['2-ficha', 'Cada receta, bien ordenada', 'Ingredientes, pasos, fotos y etiquetas'],
  ['3-raciones', 'Ajusta las raciones', 'Las cantidades se recalculan solas'],
  ['4-busqueda', 'Busca por ingredientes', 'Decide qué cocinar con lo que tienes'],
  ['6-nueva', 'Importa de una web o de una foto', 'El formulario se rellena y tú revisas'],
  ['5-favoritas', 'Tus favoritas, aparte', 'Privadas: solo las ves tú'],
];

// La captura va a 860 px de ancho. Se le quita la barra de estado (142 px) y se enseñan
// los 1640 px siguientes del montaje, que dejan fuera la barra de gestos del sistema.
const ANCHO = 860, ALTO = 1640, BARRA_DE_ESTADO = 142;
const escala = ANCHO / 1080;

const pagina = ([pantalla, titulo, sub]) => `<!doctype html><html lang="es"><meta charset="utf-8"><style>
  html, body { margin: 0; width: 1080px; height: 2160px; overflow: hidden; }
  body { background: radial-gradient(1400px 1100px at 50% 0%, #fff7ec 0%, #f6e3cd 55%, #ecc9a6 100%);
         font-family: "Segoe UI", Roboto, Arial, sans-serif; color: #2a211c; display: flex; flex-direction: column; align-items: center; }
  .texto { height: ${2160 - ALTO - 60}px; width: 980px; display: flex; flex-direction: column; justify-content: center; align-items: center; text-align: center; }
  h1 { margin: 0; font-size: 78px; line-height: 1.08; font-weight: 800; letter-spacing: -1px; text-wrap: balance; }
  h1::after { content: ''; display: block; width: 120px; height: 10px; border-radius: 5px; background: #b5541f; margin: 22px auto 0; }
  p { margin: 20px 0 0; font-size: 42px; line-height: 1.15; font-weight: 600; color: #7a5a44; text-wrap: balance; }
  .movil { width: ${ANCHO}px; height: ${ALTO}px; border-radius: 44px; overflow: hidden; background: #fff;
           box-shadow: 0 0 0 4px rgba(42,33,28,.16), 0 30px 80px rgba(120,70,30,.30); }
  .movil img { display: block; width: ${ANCHO}px; margin-top: -${Math.round(BARRA_DE_ESTADO * escala)}px; }
</style><body><div class="texto"><h1>${titulo}</h1><p>${sub}</p></div>
<div class="movil"><img src="file:///${AQUI}/crudas/${pantalla}.png" alt=""></div></body></html>`;

mkdirSync(TMP, { recursive: true });
mkdirSync(SALIDA, { recursive: true });
CAPTURAS.forEach((captura, n) => {
  const html = `${TMP}/${n + 1}.html`;
  writeFileSync(html, pagina(captura));
  execFileSync(CHROME, ['--headless=new', '--disable-gpu', '--hide-scrollbars', '--force-device-scale-factor=1',
    '--window-size=1080,2160', '--allow-file-access-from-files', `--screenshot=${SALIDA}/${n + 1}.png`, `file:///${html}`], { stdio: 'ignore' });
});
rmSync(TMP, { recursive: true, force: true });
console.log('montadas', CAPTURAS.length);
