// Runs before the first paint and decides whether the 3D version plays, so the page has its final layout from the start.
// Reduced motion, a touch screen (a canvas redrawn by script lags behind a finger's scroll) or no WebGL2 keeps the CSS tiles.
if (!matchMedia('(prefers-reduced-motion: reduce), (pointer: coarse)').matches && 'WebGL2RenderingContext' in window) document.documentElement.classList.add('gl');
