# Selección múltiple y copiar/pegar Implementation Plan

> **For agentic workers:** Use superpowers:executing-plans task-by-task.

**Goal:** Editar y duplicar grupos con operaciones atómicas y memoria acotada.
**Architecture:** Fragmentos/cambios en Application; selección/comandos en Desktop; dibujo único WPF.
**Tech Stack:** C# .NET 10, WPF, xUnit; sin paquetes nuevos.
**Spec:** ../specs/2026-11-27-copy-selection-design.md

## Restricciones y revisión

No tocar Engine/Model ni JSON. Compartir definiciones inmutables no afectadas; no repetir
reconstrucciones por cada miembro de un grupo. Revisar colisiones de IDs, límites del plano,
selección tras undo/abrir, rechazo de campos inválidos y gestos cancelados.

## 1. Fragmento y operaciones

- [x] Añadir pruebas Application que fallen por APIs ausentes.
- [x] Implementar EditorFragment y cambios de nodos/posiciones en grupos; integrar Paste,
  CopyNodes, MoveNodes y RemoveNodes en EditorDocument y preservar operaciones individuales.
- [x] Verificar rutas, reglas/pesos, orden, validación previa, ramas e historial de un paso.

## 2. Comandos y selección

- [x] Añadir pruebas Desktop de selección, copiar/pegar, arrastre/eliminación grupal, formularios
  inválidos, restauración y bloqueo durante corrida.
- [x] Separar coordinación de edición en MainViewModel.Editing.cs e implementar selección
  inmutable, portapapeles interno y comandos sin acoplarlos al motor.
- [x] Añadir selección de área/Ctrl+clic y vista previa grupal al plano; botones y atajos nativos.

## 3. Cierre

- [x] Ejecutar Verify.ps1 y revisión independiente de cambios; corregir hallazgos reproducibles.
- [x] Publicar en carpeta nueva si hay una sesión abierta, sin interrumpirla; inspeccionar captura.
- [x] Actualizar guía/registro y hoja de ruta, git diff --check y commit local.
