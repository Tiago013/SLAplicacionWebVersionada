"""Resume un informe Cobertura por carpeta y falla si Services/ baja del mínimo.

Uso: python3 resumen_cobertura.py cobertura.xml [--minimo-servicios 90]
Escribe una tabla en Markdown (para el resumen del job de GitHub Actions).
"""

import argparse
import collections
import sys
import xml.etree.ElementTree as ET

PROYECTO = "AplicacionWebVersionada"


def carpeta(ruta: str) -> str | None:
    """Carpeta de primer nivel del proyecto a la que pertenece el archivo, o None si se excluye.

    Se comparan segmentos completos de la ruta: en GitHub Actions el repositorio se clona en
    /home/runner/work/SLAplicacionWebVersionada/..., que contiene "AplicacionWebVersionada" como texto.
    """
    partes = ruta.replace("\\", "/").split("/")
    if PROYECTO not in partes or "Migrations" in partes or "obj" in partes:
        return None
    ultimo = len(partes) - 1 - partes[::-1].index(PROYECTO)  # última aparición de la carpeta del proyecto
    relativa = partes[ultimo + 1:]
    return relativa[0] if len(relativa) > 1 else "(raíz)"


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("informe")
    parser.add_argument("--minimo-servicios", type=float, default=0)
    args = parser.parse_args()

    lineas: dict[str, dict[tuple[str, str], bool]] = collections.defaultdict(dict)
    for clase in ET.parse(args.informe).getroot().iter("class"):
        nombre = carpeta(clase.get("filename", ""))
        if nombre is None:
            continue
        for linea in clase.iter("line"):
            clave = (clase.get("filename", ""), linea.get("number", ""))
            cubierta = int(linea.get("hits", "0")) > 0
            lineas[nombre][clave] = lineas[nombre].get(clave, False) or cubierta

    def porcentaje(valores) -> float:
        valores = list(valores)
        return 100 * sum(valores) / len(valores) if valores else 0.0

    print("## Cobertura de líneas\n")
    print("| Carpeta | Líneas cubiertas | % |")
    print("|---|---:|---:|")
    for nombre in sorted(lineas):
        valores = lineas[nombre].values()
        print(f"| `{nombre}` | {sum(valores)}/{len(valores)} | {porcentaje(valores):.1f} % |")
    todas = [v for grupo in lineas.values() for v in grupo.values()]
    print(f"| **Total** (sin migraciones) | {sum(todas)}/{len(todas)} | **{porcentaje(todas):.1f} %** |")

    servicios = porcentaje(lineas.get("Services", {}).values())
    if servicios < args.minimo_servicios:
        print(f"\n:x: La cobertura de `Services/` ({servicios:.1f} %) está por debajo del mínimo ({args.minimo_servicios:.0f} %).")
        print(f"Cobertura de Services/ {servicios:.1f} % < {args.minimo_servicios:.0f} %", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
