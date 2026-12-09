# Décisions d'architecture

| # | Décision | Raison |
| --- | --- | --- |
| 1 | MonoGame (DirectX 11) à la place de SDL3 | Cible Windows 10/11 + DX11 demandée ; pipeline de shaders et de contenu intégré |
| 2 | Shader SDF + `fwidth()` pour toutes les formes de l'UI | Bords nets à toute échelle, coins arrondis, bordures et ombres sans textures |
| 3 | Toute la logique de jeu dans `Noctave.Engine` | Testable sans GPU ni périphérique |
| 4 | Thread audio WASAPI dédié + file de commandes sans verrou | Audio indépendant du framerate, sans allocation |
| 5 | MIDI horodaté à la réception, jugement sur l'horodatage | Précision indépendante de la cadence des frames |
| 6 | HUD de jeu piloté par des skins JSON | Éditeur de skins et rendu cohérents entre jeu et éditeur |
