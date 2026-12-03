// Muestra las fechas en la hora local del navegador. El servidor las envía en UTC
// dentro de <time datetime="..." data-fecha-local>.
document.querySelectorAll("time[data-fecha-local]").forEach((elemento) => {
    const fecha = new Date(elemento.getAttribute("datetime"));
    if (!Number.isNaN(fecha.getTime())) {
        elemento.textContent = fecha.toLocaleString("es", { dateStyle: "short", timeStyle: "short" });
        elemento.title = fecha.toISOString();
    }
});
