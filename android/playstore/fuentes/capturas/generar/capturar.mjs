// Recorre la app en el emulador y deja las pantallas sin titular en crudas/ (1080x2424).
//
// Uso:  RECETAS_DEMO_CONTRASENA=... node capturar.mjs            (recorrido entero)
//       node capturar.mjs textos | tocar "Texto" | captura <nombre>   (para tantear a mano)
//
// Necesita el emulador arrancado con la compilación de depuración -PapiLocal instalada,
// la API local en marcha y la cuenta sembrada con sembrar.mjs. Lo prepara todo LEEME.md.
import { execFileSync } from 'node:child_process';
import { mkdirSync, writeFileSync } from 'node:fs';
import { dirname } from 'node:path';
import { fileURLToPath } from 'node:url';

const AQUI = dirname(fileURLToPath(import.meta.url)).replaceAll('\\', '/');
const EMULADOR = process.env.RECETAS_DEMO_EMULADOR ?? 'emulator-5554';
const CORREO = process.env.RECETAS_DEMO_CORREO ?? 'cocina@recetas.example';
const PAQUETE = 'com.angelgf.recetas';
// Git Bash convierte en rutas de Windows los argumentos que empiezan por «/».
const ENTORNO = { ...process.env, MSYS_NO_PATHCONV: '1', MSYS2_ARG_CONV_EXCL: '*' };

const adb = (...args) => execFileSync('adb', ['-s', EMULADOR, ...args], { env: ENTORNO, maxBuffer: 64 * 1024 * 1024 });
const shell = (...args) => adb('shell', ...args).toString();
const esperar = (ms) => new Promise((hecho) => setTimeout(hecho, ms));

/** Nodos de la pantalla con texto o descripción, con su centro. */
function nodos() {
  const xml = adb('exec-out', 'uiautomator', 'dump', '/dev/tty').toString();
  return [...xml.matchAll(/<node [^>]*>/g)].map(([n]) => {
    const dato = (clave) => n.match(new RegExp(` ${clave}="([^"]*)"`))?.[1] ?? '';
    const [, x1, y1, x2, y2] = dato('bounds').match(/\[(\d+),(\d+)\]\[(\d+),(\d+)\]/).map(Number);
    return { texto: dato('text') || dato('content-desc'), clase: dato('class'), x: (x1 + x2) >> 1, y: (y1 + y2) >> 1, y1, y2 };
  }).filter((n) => n.texto || n.clase.endsWith('EditText'));
}

async function buscar(texto, { intentos = 12, exacto = true, ultimo = false } = {}) {
  for (let i = 0; i < intentos; i++) {
    const hallados = nodos().filter((n) => (exacto ? n.texto === texto : n.texto.includes(texto)));
    const nodo = ultimo ? hallados.at(-1) : hallados[0];
    if (nodo) return nodo;
    await esperar(700);
  }
  throw new Error(`No aparece «${texto}» en pantalla.`);
}

async function tocar(texto, opciones) {
  const nodo = await buscar(texto, opciones);
  shell('input', 'tap', String(nodo.x), String(nodo.y));
  await esperar(900);
}

function escribir(texto) {
  shell('input', 'text', texto.replaceAll(' ', '%s'));
}

const deslizar = (y1, y2, ms = 600) => shell('input', 'swipe', '540', String(y1), '540', String(y2), String(ms));
const atras = () => shell('input', 'keyevent', 'KEYCODE_BACK');

async function captura(nombre) {
  await esperar(1200);
  mkdirSync(`${AQUI}/crudas`, { recursive: true });
  writeFileSync(`${AQUI}/crudas/${nombre}.png`, adb('exec-out', 'screencap', '-p'));
  console.log('captura', nombre);
}

async function entrar() {
  shell('am', 'force-stop', PAQUETE);
  shell('am', 'start', '-n', `${PAQUETE}/.MainActivity`);
  await esperar(3500);
  if (!nodos().some((n) => n.texto === 'Entrar')) return;
  const contrasena = process.env.RECETAS_DEMO_CONTRASENA;
  if (!contrasena) throw new Error('Falta RECETAS_DEMO_CONTRASENA para iniciar sesión.');
  const campos = nodos().filter((n) => n.clase.endsWith('EditText'));
  shell('input', 'tap', String(campos[0].x), String(campos[0].y));
  escribir(CORREO);
  shell('input', 'tap', String(campos[1].x), String(campos[1].y));
  escribir(contrasena);
  atras(); // esconde el teclado
  await tocar('Entrar');
  await buscar('Mi recetario');
}

async function recorrido() {
  await entrar();
  await buscar('Lentejas estofadas');
  await captura('1-recetario');

  await tocar('Lentejas estofadas');
  await buscar('Ingredientes', { exacto: false });
  await captura('2-ficha');

  // Ingredientes arriba y dos raciones más, para que se vea el ajuste de cantidades.
  // El deslizamiento no acaba siempre en el mismo sitio (inercia): se corrige hasta dejarlo arriba.
  for (let i = 0; i < 4; i++) {
    const ingredientes = await buscar('Ingredientes');
    if (Math.abs(ingredientes.y - 390) < 25) break;
    deslizar(ingredientes.y, 390, 1800);
    await esperar(900);
  }
  await tocar('+');
  await tocar('+');
  await captura('3-raciones');
  await tocar('‹ Volver', { exacto: false });

  // Búsqueda por ingrediente. El botón «Buscar» es el último nodo con ese texto: el primero es el título.
  await tocar('Buscar');
  await tocar('Ingredientes, separados por comas');
  escribir('huevo');
  atras(); // esconde el teclado; sin teclado, «atrás» cerraría la app
  await esperar(800);
  await tocar('Buscar', { ultimo: true });
  await buscar('Tarta de queso al horno');
  await captura('4-busqueda');
  await tocar('‹ Volver', { exacto: false });
  await buscar('Mi recetario');

  await tocar('Favoritas');
  await buscar('Torrijas');
  await captura('5-favoritas');
  await tocar('‹ Volver', { exacto: false });

  await tocar('Nueva');
  await buscar('¿La has visto en una web?', { exacto: false });
  await captura('6-nueva');
  await tocar('‹ Volver', { exacto: false });
}

const [orden, argumento] = process.argv.slice(2);
if (orden === 'textos') console.log(nodos().map((n) => `${String(n.y).padStart(5)}  ${n.clase.split('.').pop().padEnd(10)} ${n.texto}`).join('\n'));
else if (orden === 'tocar') await tocar(argumento);
else if (orden === 'captura') await captura(argumento);
else if (orden === 'entrar') await entrar();
else await recorrido();
