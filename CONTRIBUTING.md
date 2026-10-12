# Guía de contribución

## 1. Ramas (Gitflow simplificado)

| Rama | Uso | Quién sube |
| --- | --- | --- |
| `main` | Versiones estables / entregables (tags `v0.1.0-alpha`, `-beta`, `v1.0.0`) | Solo por PR desde `develop` o `release/*` |
| `develop` | Integración diaria | Solo por PR |
| `feature/<id>-<nombre-corto>` | Una tarea = una rama | Cada integrante |
| `fix/<id>-<nombre>` | Corrección de bugs | Cada integrante |
| `release/<version>` | Congelar y pulir antes de publicar | Líder |

Ejemplo: `feature/12-movimiento-jugador`.

## 2. Flujo diario

```bash
git checkout develop && git pull
git checkout -b feature/12-movimiento-jugador
# ... trabajas ...
git add <archivos>
git commit -m "feat(player): agrega movimiento horizontal"
git push -u origin feature/12-movimiento-jugador
# Abre Pull Request hacia develop
```

## 3. Mensajes de commit (Conventional Commits)

`tipo(área): descripción corta en presente`

Tipos: `feat`, `fix`, `art`, `audio`, `docs`, `test`, `ci`, `refactor`, `chore`.

## 4. Reglas de oro con Unity (evitan el 90 % de los conflictos)

1. **Una escena = un dueño a la vez.** Avisa en el chat antes de editar una escena. Divide el trabajo en **prefabs** y escenas pequeñas.
2. **Nunca** subas `Library/`, `Temp/`, `Logs/` ni `UserSettings/` (ya están en `.gitignore`).
3. **Siempre** sube los archivos `.meta` junto con su asset (si falta el `.meta`, los demás pierden las referencias).
4. En Unity: *Edit → Project Settings → Editor* → **Version Control: Visible Meta Files** y **Asset Serialization: Force Text**.
5. No muevas ni renombres assets fuera de Unity; hazlo dentro del editor.
6. Todo lo nuestro va en `Assets/_Project/`. Paquetes/assets de terceros van en su propia carpeta y se documentan en `docs/CREDITOS.md` (licencias).
7. Haz commits pequeños y frecuentes; `git pull` antes de empezar cada día.

## 5. Pull Requests

- Mínimo **1 aprobación** de otro integrante.
- El **CI debe estar en verde** (pruebas + build) para hacer merge.
- Usa *Squash and merge* hacia `develop`.
- Vincula el issue: `Closes #12`.

## 6. Convenciones de código C#

- Clases/métodos `PascalCase`; campos privados `_camelCase`; `[SerializeField] private` en lugar de campos públicos.
- Un `MonoBehaviour` por archivo, con el mismo nombre del archivo.
- Evita `Find()`/`GetComponent()` dentro de `Update()`.
- Lógica de juego testeable separada de `MonoBehaviour` cuando sea posible (para pruebas EditMode).

## 7. Nomenclatura de assets

`tipo_nombre_variante`: `spr_player_idle`, `sfx_jump`, `mus_menu`, `prefab_Enemy_Slime`, `scn_Level01`.
