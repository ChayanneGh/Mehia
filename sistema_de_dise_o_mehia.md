# Sistema de Diseño — Mehia

**Mehia** es un taller de ebanistería y mueblería especializada en **Habitaciones, Cocinas, Puertas, Closets y Baños**. Este sistema de diseño refleja el **lujo artesanal, la calidez de la madera de caoba y la geometría orgánica** de los ensambles hechos a mano.

---

## 1. Identidad Visual y Monograma (TM)

El monograma combina la **T** (Taller) y la **M** (Mehia) en una estructura simétrica con cantos suavizados:
* **La "T" (Clavo estilizado):** Representada en tono cálido tipo latón/miel (`#C88A5B`), evocando la fijación y precisión del oficio.
* **La "M" (Base estructural):** En Caoba Puro (`#4A2511`) y Cedro Tostado (`#A05D38`), representando la solidez de la madera.
* **Directrices:** Geometría limpia, bordes suavizados (*chamfers*) y alto contraste sin sombras recargadas.

---

## 2. Paleta de Colores (Cálidos y Tonalidades de Caoba)

La paleta equilibra tonos oscuros y profundos que evocan la madera de caoba curada, con fondos cremosos tipo lino que permiten que las fotografías de los muebles respiren.

| Nombre del Token | Código Hex | Uso Principal | Sensación |
| :--- | :--- | :--- | :--- |
| `--color-caoba-puro` | `#4A2511` | Títulos principales, barra de navegación oscura, acentos fuertes | Solidez, tradición, alta gama |
| `--color-caoba-calido` | `#723A1E` | Botones primarios, estados *hover*, íconos destacados | Artesanía, calor humano |
| `--color-cedro-tostado` | `#A05D38` | Bordes de énfasis, etiquetas (*badges*), detalles interactivos | Madera recién cepillada |
| `--color-miel-dorada` | `#C88A5B` | Líneas divisorias sutiles, detalles metálicos/latón, clavo del logo | Elegancia, luz cálida |
| `--color-lino-fondo` | `#F7F3EE` | Fondo general del sitio (evita el blanco puro frío) | Limpieza natural, calma |
| `--color-arena-superficie` | `#EFE8DF` | Fondo de tarjetas (*cards*), secciones alternas | Textura, contraste suave |
| `--color-ebano-texto` | `#241712` | Texto de cuerpo (mejor legibilidad que el negro puro `#000`) | Contraste alto y cálido |
| `--color-musgo-exito` | `#4E6347` | Estados de éxito, confirmaciones, "Disponible" | Naturaleza, armonía |

---

## 3. Tipografía

Para transmitir **precisión técnica y calidez editorial**, combinamos una fuente con serifa clásica y elegante para títulos con una *sans-serif* limpia y geométrica para cuerpos de texto y datos técnicos.

* **Títulos y Encabezados (Display):** `Cormorant Garamond` o `Playfair Display` (Pesos: 500, 600, 700). Aporta el aire de revista de arquitectura y diseño interior.
* **Cuerpo, Navegación y UI:** `Plus Jakarta Sans` o `Inter` (Pesos: 400, 500, 600). Garantiza máxima legibilidad en descripciones de medidas, materiales y presupuestos.

```css
/* Escala Tipográfica */
:root {
  --font-display: 'Playfair Display', Georgia, serif;
  --font-body: 'Plus Jakarta Sans', system-ui, sans-serif;

  --text-h1: clamp(2.5rem, 5vw, 4rem);      /* Portada y Hero */
  --text-h2: clamp(1.85rem, 3.5vw, 2.75rem); /* Secciones (Cocinas, Closets...) */
  --text-h3: 1.35rem;                        /* Títulos de Tarjetas */
  --text-body: 1rem;                         /* Párrafos y lectura general */
  --text-small: 0.875rem;                    /* Etiquetas, precios y medidas */
}
```

---

## 4. Espaciado y Geometría (Bordes Orgánicos)

La madera trabajada a mano suele tener cantos suavizados (*chamfers* o bordes redondeados). Evitamos esquinas completamente afiladas de `0px` para lograr una apariencia más **orgánica y táctil**.

* **Escala de Espaciado Base (8px):** `8px`, `16px`, `24px`, `32px`, `48px`, `64px`.
* **Radios de Borde (Border Radius):**
  * **Botones:** `9999px` (forma de píldora orgánica) o `16px 6px 16px 6px` (forma asimétrica tipo hoja/esculpido).
  * **Tarjetas (*Cards*):** `16px`
  * **Inputs y formularios:** `10px`
  * **Imágenes destacadas:** `24px`

---

## 5. Componentes UI Clave (CSS Listo para Usar)

Código base de los **botones orgánicos**, las **tarjetas uniformes** para las categorías (Habitaciones, Cocinas, Puertas, Closets, Baños) y las **sombras táctiles**.

```css
:root {
  /* Colores */
  --caoba-puro: #4A2511;
  --caoba-calido: #723A1E;
  --cedro-tostado: #A05D38;
  --miel-dorada: #C88A5B;
  --lino-fondo: #F7F3EE;
  --arena-superficie: #EFE8DF;
  --ebano-texto: #241712;

  /* Sombras cálidas (nunca negro puro) */
  --sombra-suave: 0 10px 30px -10px rgba(74, 37, 17, 0.12);
  --sombra-hover: 0 18px 36px -12px rgba(74, 37, 17, 0.22);
}

/* --- BOTONES ORGÁNICOS --- */
.btn-mehia {
  font-family: var(--font-body);
  font-weight: 500;
  font-size: 0.95rem;
  padding: 0.85rem 1.8rem;
  border-radius: 9999px; /* Píldora orgánica */
  border: none;
  cursor: pointer;
  transition: all 0.3s cubic-bezier(0.25, 0.8, 0.25, 1);
  display: inline-flex;
  align-items: center;
  gap: 0.5rem;
}

.btn-primario {
  background-color: var(--caoba-puro);
  color: var(--lino-fondo);
  box-shadow: 0 4px 14px rgba(74, 37, 17, 0.25);
}

.btn-primario:hover {
  background-color: var(--caoba-calido);
  transform: translateY(-2px);
  box-shadow: 0 8px 20px rgba(74, 37, 17, 0.35);
}

.btn-secundario {
  background-color: transparent;
  color: var(--caoba-puro);
  border: 1.5px solid var(--cedro-tostado);
}

.btn-secundario:hover {
  background-color: var(--arena-superficie);
  border-color: var(--caoba-puro);
}

/* --- TARJETAS UNIFORMES (Muebles y Categorías) --- */
.mehia-card {
  background-color: #FFFFFF;
  border-radius: 16px;
  overflow: hidden;
  border: 1px solid rgba(200, 138, 91, 0.25);
  box-shadow: var(--sombra-suave);
  transition: transform 0.35s ease, box-shadow 0.35s ease;
  display: flex;
  flex-direction: column;
  height: 100%; /* Garantiza uniformidad en grillas */
}

.mehia-card:hover {
  transform: translateY(-6px);
  box-shadow: var(--sombra-hover);
}

.mehia-card__img-wrapper {
  width: 100%;
  aspect-ratio: 4 / 3; /* Todas las fotos mantienen la misma proporción */
  overflow: hidden;
  background-color: var(--arena-superficie);
}

.mehia-card__img-wrapper img {
  width: 100%;
  height: 100%;
  object-fit: cover;
  transition: transform 0.5s ease;
}

.mehia-card:hover .mehia-card__img-wrapper img {
  transform: scale(1.05);
}

.mehia-card__body {
  padding: 1.5rem;
  display: flex;
  flex-direction: column;
  flex-grow: 1;
}

.mehia-card__badge {
  font-size: 0.75rem;
  text-transform: uppercase;
  letter-spacing: 0.08em;
  color: var(--cedro-tostado);
  font-weight: 600;
  margin-bottom: 0.5rem;
}

.mehia-card__title {
  font-family: var(--font-display);
  color: var(--caoba-puro);
  font-size: 1.35rem;
  margin: 0 0 0.5rem 0;
}

.mehia-card__text {
  font-family: var(--font-body);
  color: var(--ebano-texto);
  opacity: 0.85;
  font-size: 0.925rem;
  line-height: 1.5;
  flex-grow: 1; /* Empuja el botón siempre al fondo */
  margin-bottom: 1.25rem;
}
```

---

## 6. Aplicación por Especialidad (Guía Visual)

Para mantener coherencia en el catálogo de **Mehia**, cada área utiliza la misma estructura de tarjeta uniforme (`4:3`) diferenciándose por el tipo de iluminación fotográfica y la etiqueta superior:

* **Habitaciones:** Etiqueta `Dormitorios` — Enfoque en texturas de madera maciza, iluminación cálida lateral y lino claro.
* **Cocinas:** Etiqueta `Cocinas Modulares` — Combinación de gabinetes en caoba con topes de cuarzo claro o granito beige.
* **Puertas:** Etiqueta `Carpintería Arquitectónica` — Fotos verticales/encuadre cerrado resaltando el tallado, vetas y herrajes en latón o negro mate.
* **Closets:** Etiqueta `Vestidores` — Tomas simétricas que muestren organización, gaveteros y luz LED cálida integrada (`2700K - 3000K`).
* **Baños:** Etiqueta `Vanities & Baños` — Contraste de la caoba protegida contra humedad con lavamanos cerámicos blancos y espejos redondos.