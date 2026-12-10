# EETAC Escape · Unity

Projecte compartit pels sis membres del grup. La base comuna i les integracions provades es mantenen a `main`; cada minijoc es desenvolupa en la seva branca.

## Estructura

Les carpetes `Assets/`, `Packages/` i `ProjectSettings/` han de ser a l'arrel, al costat de `.gitignore` i aquest README. No creeu una altra carpeta EETAC-Escape-Unity a dins.

Editor de la base: **Unity 6000.6.4f1**, plantilla **Universal 3D (URP)**. La versió exacta queda fixada a `ProjectSettings/ProjectVersion.txt`; tothom ha d'utilitzar la mateixa.

## Repartiment de branques i escenes

| Branca | Escena pròpia dins Assets/Scenes/ |
| --- | --- |
| nivel-1-mv | Nivel1_MV.unity |
| nivel-2-cesa | Nivel2_CESA.unity |
| nivel-3-info | Nivel3_INFO.unity |
| nivel-4-erm | Nivel4_ERM.unity |
| nivel-5-er | Nivel5_ER.unity |
| nivel-6-eg | Nivel6_EG.unity |

`LoginScene.unity` i `MainMenuScene.unity` són escenes comunes: coordineu una única persona per modificar-les en cada integració. Les escenes inicials són esquelets, sense autenticació, minijocs ni connexió REST implementats.

Cada membre utilitza també carpetes pròpies per als seus scripts, prefabs i art (per exemple `Assets/Scripts/Nivel1_MV/`). No modifiqueu l'escena ni els recursos d'un altre nivell sense acord previ.

## Obrir el projecte

Cloneu aquest repositori i, a Unity Hub, feu **Afegir projecte des del disc** seleccionant la carpeta arrel clonada. No creeu un projecte nou ni una subcarpeta a dins del clon. Unity regenerarà Library automàticament.

Per compilar per a Android més endavant caldrà instal·lar **Android Build Support**, amb SDK/NDK i OpenJDK, per a aquesta mateixa versió de l'editor.

## Flux de treball

Després de clonar la base inicial, creeu la vostra branca des de main:

```sh
git switch main
git pull --ff-only origin main
git switch -c nivel-1-mv
git push -u origin nivel-1-mv
```

Canvieu nivel-1-mv pel nivell assignat. Si la branca ja existeix al remot, feu `git switch --track origin/nivel-1-mv` en lloc de crear-la de nou.

Abans de tocar fitxers: `git branch --show-current` i `git status`. Deseu les escenes a Unity abans de fer commit. Feu pull amb el directori net; mai force push. Integreu amb una pull request després de provar la vostra escena i la compilació amb la versió comuna de Unity.

## Fitxers i conflictes

- Commit de tots els `.meta` juntament amb el seu asset o carpeta. Moveu o reanomeneu assets des de Unity per conservar els GUID.
- Configuració compartida: Asset Serialization = Force Text; Version Control = Visible Meta Files.
- No pugeu Library, Temp, Logs, UserSettings ni builds; ja estan exclosos pel .gitignore oficial.
- Coordineu canvis a Packages, ProjectSettings i la llista d'escenes de compilació; aquests fitxers són compartits.
- Una escena pot tenir suport de Smart Merge en YAML, però no garanteix una fusió correcta. Eviteu editar la mateixa escena alhora; resoleu qualsevol conflicte amb els dos autors i proveu el resultat a Unity.
- Mai regenereu ni elimineu fitxers .meta per resoldre un conflicte.

## Iteració 2 congelada

Als repositoris Backend i Android, `main` i el tag `v2.0-iteracio2` estan congelats fins després de l'examen. Els nous canvis s'han de fer a `iteracio-3` o a una branca específica. Aquesta inicialització de Unity no modifica aquells repositoris.
