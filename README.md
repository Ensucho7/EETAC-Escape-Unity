# EETAC Escape — Client Unity

Client del joc **EETAC Escape** desenvolupat amb Unity per a l'assignatura de Disseny i Simulació d'Aplicacions (DSA - EETAC, UPC). Es connecta mitjançant API REST al backend del projecte (`https://dsa1.upc.edu/dsaApp/`).

## Nivells i minijocs

Cada membre de l'equip desenvolupa el minijoc corresponent a una assignatura del grau:

1. **Nivell 1 — Mecànica de vol (MV)** (`Nivel1_MV.unity`)
2. **Nivell 2 — CESA** (`Nivel2_CESA.unity`)
3. **Nivell 3 — Informàtica (INFO)** (`Nivel3_INFO.unity`)
4. **Nivell 4 — Estructures i Resistència dels Materials (ERM)** (`Nivel4_ERM.unity`)
5. **Nivell 5 — Emissors i Receptors (ER)** (`Nivel5_ER.unity`)
6. **Nivell 6 — Expressió Gràfica (EG)** (`Nivel6_EG.unity`)

## Organització del repositori

* `Assets/Scenes/`: Escenes principals (`LoginScene`, `MainMenuScene`) i una escena independent per a cada nivell.
* `Assets/Scripts/`: Lògica dels minijocs, gestió de partides i comunicació HTTP (`UnityWebRequest`) amb el servidor.

## Flux de treball amb Git

Per evitar conflictes amb els fitxers `.unity`, cada integrant treballa a la seva pròpia branca (`nivel-1-mv`, `nivel-2-cesa`, etc.) i modifica únicament la seva escena abans de fer *merge* a `main`.