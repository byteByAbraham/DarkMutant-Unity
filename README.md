# Estudio 04 — Dark Mutant

Proyecto Integrador GameDevOps · Universidad Tecnológica de Cancún · 10.º cuatrimestre.
Motor: **Unity 6 (C#)** · Control de versiones: **Git + Git LFS**.

---

## 🕹️ Sobre el Juego
**Dark Mutant** es un videojuego de terror, suspenso, supervivencia y acertijos en 3D desde una perspectiva en primera persona. El jugador debe explorar instalaciones y cabañas oscuras, resolver puzles de entorno, gestionar recursos limitados como la linterna y sobrevivir esquivando a una criatura mutante.

---

## ⚙️ Requisitos para Empezar

- **Unity Hub** + **Unity Editor versión 6000.6.4f1** (o la versión exacta especificada en `ProjectSettings/ProjectVersion.txt`).
- **Git** y **Git LFS** (ejecuta `git lfs install` una sola vez por computadora).
- Un IDE de C#: Visual Studio 2022 / Visual Studio Code / Rider.

---

## 📥 Cómo Clonar y Abrir el Proyecto

```bash
git lfs install
git clone [https://github.com/byteByAbraham/DarkMutant-Unity.git](https://github.com/byteByAbraham/DarkMutant-Unity.git)
cd DarkMutant-Unity
git checkout develop

```

Abre la carpeta desde Unity Hub (**Add → Add project from disk**). La primera vez Unity tardará en importar; es normal.

---

## 📂 Estructura

```text
Assets/
├── Art/         Modelos, texturas y materiales 3D
├── Audio/       Efectos de sonido (SFX) y música ambiental
├── Prefabs/     Objetos reutilizables del juego
├── Scenes/      Niveles y escenas de Unity
├── Scripts/     Lógica de programación en C#
└── UI/          Elementos de la interfaz de usuario
docs/            GDD, arquitectura, guías y documentación del proyecto
.github/         Workflows de CI/CD, plantillas oficiales de issues y Pull Requests

```

---

## 🔀 Flujo de trabajo (resumen)

`main` (releases) ← `develop` (integración) ← `feature/*`. **Nadie sube directo a `main` ni a `develop`.**
Detalle completo en [CONTRIBUTING.md](https://www.google.com/search?q=CONTRIBUTING.md).
