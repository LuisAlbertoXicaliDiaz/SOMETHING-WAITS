#!/bin/bash
# Saca las mallas y texturas que usa el juego. Uso: hornear_todo.sh Escopeta Herramientas Utiles
cd "$(dirname "$0")"; W="$(pwd -W)"; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
for n in "$@"; do "$B" -b --factory-startup --python "${n,,}.py" -- "$n" crear "$W" 2>&1 | grep -E "^\[|Error|line [0-9]" > "../../../BuildLogs/Mano/hornear_${n,,}.log" & done; wait
