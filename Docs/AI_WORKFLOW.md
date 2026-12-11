# Flujo de trabajo con IAs — SOMETHING WAITS

## 1. Responsabilidades
| Agente | Papel | Puede escribir en |
|---|---|---|
| **Claude Code** | Desarrollador principal e integrador. Arquitectura, sistemas C#, integración, compilación. | Todo el repositorio; **único que integra en `main`** |
| **OpenAI Codex** | Auditoría de código, revisión de red y arquitectura, módulos acotados. | Ramas `codex/<tarea>`, solo los archivos asignados |
| **Gemini** | Investigación, segundas opiniones, prototipos aislados. | Ramas `gemini/<tarea>` o `proto/<tarea>` |
| **ChatGPT** | Dirección y diseño: GDD, sistemas, casos de prueba, prompts. | Propuestas de texto; Claude Code las integra en `Docs/` |
| **Responsable del proyecto** | Aprueba decisiones, prueba en el editor, produce o supervisa arte. | — |

## 2. Fuente única de verdad
- Las decisiones solo son oficiales en [`DECISIONS.md`](DECISIONS.md).
- Diseño en `Docs/GDD.md` y `Docs/design/`; técnica en `Docs/TECHNICAL_DESIGN.md` y ADRs.
- Si un agente propone algo contrario al registro, se trata como propuesta, nunca como cambio.

## 3. Documentos de traspaso (`Docs/handoff/`)
- Nombre: `<TIPO>_<AGENTE>_<NNN>.md` (p. ej. `PROMPT_CHATGPT_002.md`, `REVIEW_CODEX_001.md`).
- Cada documento indica **destinatario**, **tarea concreta** y **estado** (abierto/cerrado).
- Los encargos de un documento son solo para su destinatario; los demás lo leen como contexto.

## 4. Ramas y propiedad de archivos
- `main`: protegida; solo integra Claude Code tras compilar y pasar tests.
- Un agente no edita archivos asignados a otro sin coordinación.
- **Escenas `.unity` y prefabs clave: un único responsable** por archivo.
- Configurar UnityYAMLMerge localmente:
  ```
  git config merge.unityyamlmerge.name "Unity SmartMerge"
  git config merge.unityyamlmerge.driver "'C:/Program Files/Unity/Hub/Editor/6000.6.2f1/Editor/Data/Tools/UnityYAMLMerge.exe' merge -p %O %B %A %A"
  ```

## 5. Plantilla de tarea / entrega
Toda tarea o PR incluye: **objetivo**, **archivos permitidos o afectados**, **interfaz o contrato**, **comportamiento esperado**, **criterios de aceptación**, **cómo se verificó**. Ver `.github/pull_request_template.md`.

## 6. Revisiones
- Hallazgos con severidad, archivo y ubicación, impacto y arreglo sugerido.
- Prioridades de auditoría: autoridad de red, fugas de información hacia las criaturas, dependencias entre módulos.
