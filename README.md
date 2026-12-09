<p align="center">
  <img src="assets/app/app-icon-280.png" alt="" width="196" height="196" />
</p>

<h1 align="center">Noctave v0.1.0</h1>

<p align="center">
  <a href="https://github.com/iSweat-exe/Noctave/actions/workflows/ci.yml">
    <img alt="CI" src="https://github.com/iSweat-exe/Noctave/actions/workflows/ci.yml/badge.svg">
  </a>
  <a href="LICENSE">
    <img alt="License: MIT" src="https://img.shields.io/badge/License-MIT-blue.svg">
  </a>
  <a href="https://learn.microsoft.com/dotnet/csharp/">
    <img alt="Language: C#" src="https://img.shields.io/badge/Language-C%23-512BD4">
  </a>
  <a href="https://dotnet.microsoft.com/">
    <img alt=".NET 11" src="https://img.shields.io/badge/.NET-11-512BD4">
  </a>
  <img alt="Platform" src="https://img.shields.io/badge/Platform-Windows%2010%20%7C%2011-0078D6?logo=windows&logoColor=white">
  <img alt="Development Status" src="https://img.shields.io/badge/Status-In%20Development-orange">
</p>

<p align="center"><b>Noctave</b> est un jeu de piano à notes qui tombent, pensé pour les claviers MIDI : interface 100 % custom (MonoGame + shaders SDF), moteur audio et backend MIDI dédiés, timing mesuré au timestamp près.</p>

## Fonctionnalités (MVP)

- **Calibration du piano** en deux touches (taille du clavier détectée, 25 → 88 touches) et adaptation automatique des morceaux (transposition d'octaves, main gauche écartée si nécessaire).
- **Accueil**, **Musiques** (recherche, difficulté, niveau, collection, favoris, détails et progression), **Choix des modes** (23 modes, conflits, multiplicateur de score, classé / non classé), **Réglages** (Ctrl + O : général, piano MIDI, audio, jeu, affichage, en ligne, raccourcis) et **éditeur de skins**.
- **Jeu** : notes qui tombent, clavier dessiné par le moteur, jugement en temps réel (Parfait ±45 ms / Bien ±150 ms), score sur 1 000 000, énergie, combo, mode attente, boucle, démonstration, pause, résultats avec note S → D.
- Jeu au **clavier MIDI** (horodatage matériel), au **clavier d'ordinateur** (`A W S E D F T G Y H U J K O L P ;`) ou à la **souris**.
- 14 morceaux (comptines et classiques) ; les fichiers `.mid` déposés dans `%APPDATA%\Noctave\songs` sont importés automatiquement.

## Lancer le jeu

Prérequis : Windows 10/11, SDK .NET 11, un GPU compatible DirectX 11.

```powershell
dotnet tool restore
dotnet run --project src/Noctave.App -c Release
```

Le premier lancement lance la calibration du piano. Sans piano MIDI, clique sur le clavier affiché.

| Touche | Action |
| --- | --- |
| `Ctrl + O` | Réglages |
| `Échap` / `Espace` | Retour / pause |
| `↑` `↓` `Entrée` | Choisir / lancer un morceau |
| `F11`, `Alt + Entrée` | Plein écran |

Les réglages, le piano calibré et les skins sont enregistrés en JSON dans `%APPDATA%\Noctave`.

## Architecture

| Projet | Rôle |
| --- | --- |
| `Noctave.App` | Composition root : fenêtre MonoGame, audio, MIDI, pile d'écrans, contenu (shader) |
| `Noctave.Framework` | Rendu 2D : `ShapeBatch` SDF (`fwidth()` AA), polices (atlas), entrées, pacing de frame |
| `Noctave.UI` | Composants (boutons, sliders, listes déroulantes…), animations, écrans de menus, éditeur de skins |
| `Noctave.Game` | Écran de jeu : notes qui tombent, effets, pause, résultats |
| `Noctave.Engine` | Logique pure testable : horloge, jugement, score, modes, morceaux, SMF, réglages, skins |
| `Noctave.Audio` | Backend audio WASAPI dédié (thread temps réel, synthé, horloge audio) |
| `Noctave.Platform` | Backend MIDI WinMM horodaté, réglages Windows (timer 1 ms, DPI, priorité) |

Détails : [docs/architecture/overview.md](docs/architecture/overview.md), performances : [docs/performance/benchmarks.md](docs/performance/benchmarks.md).

## Tests

```powershell
dotnet test tests/Noctave.Tests
dotnet run -c Release --project benchmarks/Noctave.Benchmarks
```
