// Siembra la cuenta de demostración de las capturas en la API LOCAL: recetas de
// datos/recetas-de-ejemplo.json con raciones, tiempo y etiquetas, su foto de fotos/ y
// unas cuantas favoritas. Es idempotente: salta las recetas que ya existen por nombre.
//
// Uso (PowerShell o Git Bash, con la API local en marcha):
//   RECETAS_DEMO_CONTRASENA=... node sembrar.mjs [--log <fichero con la salida de la API>]
//
// La contraseña va por variable de entorno para que no quede en la línea de comandos.
// Con --log, si la cuenta no existe la da de alta: pide el enlace y saca el token de la
// línea «[CORREO SIMULADO]» que la API escribe en desarrollo.
import { existsSync, readFileSync } from 'node:fs';
import { dirname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const AQUI = dirname(fileURLToPath(import.meta.url));
const API = (process.env.RECETAS_DEMO_API ?? 'http://localhost:5199').replace(/\/$/, '');
const CORREO = process.env.RECETAS_DEMO_CORREO ?? 'cocina@recetas.example';
const CONTRASENA = process.env.RECETAS_DEMO_CONTRASENA;
const LOG = process.argv.includes('--log') ? process.argv[process.argv.indexOf('--log') + 1] : null;

if (!/^https?:\/\/(localhost|127\.0\.0\.1)(:\d+)?$/.test(API)) throw new Error(`Solo contra la API local, no ${API}.`);
if (!CONTRASENA) throw new Error('Falta RECETAS_DEMO_CONTRASENA.');

// De abajo arriba: el recetario enseña primero lo último que se ha tocado.
const RECETAS = [
  { nombre: 'Hummus de garbanzos', foto: 'hummus', raciones: 4, tiempo: 10, etiquetas: ['vegano', 'para picar'] },
  { nombre: 'Flan de huevo', foto: 'flan', raciones: 6, tiempo: 60, etiquetas: ['horno'] },
  { nombre: 'Albóndigas en salsa', foto: 'albondigas', raciones: 4, tiempo: 50, etiquetas: ['de la abuela'] },
  { nombre: 'Ensaladilla rusa', foto: 'ensaladilla', raciones: 6, tiempo: 40, etiquetas: ['verano', 'para llevar'] },
  { nombre: 'Arroz con leche', foto: 'arroz-leche', raciones: 6, tiempo: 50, etiquetas: ['de la abuela'], favorita: true },
  { nombre: 'Gazpacho andaluz', foto: 'gazpacho', raciones: 4, tiempo: 15, etiquetas: ['verano', 'vegano'], favorita: true },
  { nombre: 'Arroz con pollo', foto: 'arroz-pollo', raciones: 4, tiempo: 45, etiquetas: ['diario'] },
  { nombre: 'Torrijas', foto: 'torrijas', raciones: 6, tiempo: 30, etiquetas: ['Semana Santa'], favorita: true },
  { nombre: 'Croquetas de jamón', foto: 'croquetas', raciones: 6, tiempo: 60, etiquetas: ['para picar', 'de la abuela'], favorita: true },
  { nombre: 'Tarta de queso al horno', foto: 'tarta-queso', raciones: 8, tiempo: 60, etiquetas: ['horno', 'celebraciones'], favorita: true },
  { nombre: 'Crema de calabaza', foto: 'crema-calabaza', raciones: 4, tiempo: 35, etiquetas: ['otoño', 'vegetariano'], favorita: true },
  { nombre: 'Lentejas estofadas', foto: 'lentejas', raciones: 4, tiempo: 50, etiquetas: ['cuchara', 'diario'], favorita: true },
];

async function pedir(metodo, ruta, { cuerpo, token, binario } = {}) {
  const cabeceras = {};
  if (token) cabeceras.Authorization = `Bearer ${token}`;
  if (cuerpo) cabeceras['Content-Type'] = 'application/json';
  const respuesta = await fetch(API + ruta, { method: metodo, headers: cabeceras, body: binario ?? (cuerpo ? JSON.stringify(cuerpo) : undefined) });
  const texto = await respuesta.text();
  let datos = null;
  try { datos = texto ? JSON.parse(texto) : null; } catch { datos = texto; }
  return { estado: respuesta.status, datos };
}

async function iniciarSesion() {
  const r = await pedir('POST', '/sesiones', { cuerpo: { correo: CORREO, contrasena: CONTRASENA } });
  return r.estado === 200 ? r.datos.token : null;
}

async function darDeAlta() {
  if (!LOG || !existsSync(LOG)) throw new Error('La cuenta no existe: pasa --log con la salida de la API para darla de alta.');
  const r = await pedir('POST', '/registro/solicitudes', { cuerpo: { correo: CORREO } });
  if (r.estado !== 200) throw new Error(`Alta: la solicitud respondió ${r.estado}.`);
  await new Promise((hecho) => setTimeout(hecho, 1500));
  const lineas = readFileSync(LOG, 'utf8').split(/\r?\n/).filter((l) => l.includes('[CORREO SIMULADO]') && l.includes(CORREO));
  const token = lineas.at(-1)?.match(/token=([^\s&]+)/)?.[1];
  if (!token) throw new Error('Alta: no encuentro el enlace «[CORREO SIMULADO]» en el log.');
  const c = await pedir('POST', '/registro/completar', { cuerpo: { token: decodeURIComponent(token), contrasena: CONTRASENA } });
  if (c.estado !== 200) throw new Error(`Alta: completar respondió ${c.estado}.`);
  console.log('cuenta creada');
}

let token = await iniciarSesion();
if (!token) { await darDeAlta(); token = await iniciarSesion(); }
if (!token) throw new Error('No se ha podido iniciar sesión.');

const ejemplos = JSON.parse(readFileSync(resolve(AQUI, '../../../../../datos/recetas-de-ejemplo.json'), 'utf8').replace(/^﻿/, ''));
const existentes = new Map(((await pedir('GET', '/recetas', { token })).datos ?? []).map((r) => [r.nombre, r.id]));

for (const receta of RECETAS) {
  if (existentes.has(receta.nombre)) {
    if (receta.favorita) await pedir('PUT', `/recetas/${existentes.get(receta.nombre)}/favorito`, { token });
    console.log('ya estaba   ', receta.nombre);
    continue;
  }
  const base = ejemplos.find((e) => e.nombre === receta.nombre);
  if (!base) throw new Error(`No está en recetas-de-ejemplo.json: ${receta.nombre}`);
  const creada = await pedir('POST', '/recetas', { token, cuerpo: { ...base, raciones: receta.raciones, tiempoDePreparacion: receta.tiempo, etiquetas: receta.etiquetas } });
  if (creada.estado >= 300) throw new Error(`${receta.nombre}: crear respondió ${creada.estado} ${JSON.stringify(creada.datos)}`);
  const id = creada.datos.id;
  const foto = await pedir('POST', `/recetas/${id}/fotos`, { token, binario: readFileSync(resolve(AQUI, 'fotos', `${receta.foto}.jpg`)) });
  if (foto.estado !== 201) throw new Error(`${receta.nombre}: la foto respondió ${foto.estado}`);
  if (receta.favorita) {
    const marca = await pedir('PUT', `/recetas/${id}/favorito`, { token });
    if (marca.estado >= 300) throw new Error(`${receta.nombre}: favorita respondió ${marca.estado}`);
  }
  console.log('creada      ', receta.nombre);
}
console.log('recetario:', (await pedir('GET', '/recetas', { token })).datos.map((r) => r.nombre).join(' · '));
