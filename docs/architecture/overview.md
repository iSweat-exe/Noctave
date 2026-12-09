# Architecture

```
Noctave.App ──► Noctave.Game ──► Noctave.UI ──► Noctave.Framework (MonoGame DX11)
     │                                  └────────► Noctave.Engine (logique pure)
     ├────────► Noctave.Audio ───────────────────► Noctave.Engine
     └────────► Noctave.Platform ────────────────► Noctave.Engine
```

`Noctave.Engine` ne dépend d'aucune API graphique, audio ou Windows : toute la logique de jeu (jugement, score, horloge, modes, morceaux) est testable sans GPU ni périphérique.

## Rendu

* Canvas virtuel **1920 × 1080**, letterbox, mis à l'échelle sur la fenêtre (`Renderer2D`).
* `ShapeBatch` : un quad par forme avec un vertex custom (couleurs de remplissage, de bordure et de « bande » de profondeur, taille locale, paramètres). Le pixel shader `SdfShape.fx` évalue la distance signée d'un rectangle arrondi et lisse les bords avec `fwidth()`. Il gère rayon, bordure, bande inférieure (effet « 3D » de l'interface), biais (tuiles inclinées), glow et polygones plats.
* Le texte passe par un atlas de glyphes (StbTrueTypeSharp, Nunito 600 → 900) dessiné avec `SpriteBatch`.
* Pile de clips (scissor), d'opacité et de transformations 2D.
* `FramePacer` : vsync désactivé, attente hybride sleep + spin pour viser 240 FPS avec un temps de frame stable.

## UI

Arbre d'éléments en mode retenu : `UIElement` (rectangle local → absolu), `UIContainer` (placement absolu, Row/Column, clip, scroll), `UIContext` (survol, actif, focus) et `UIRoot` (couche contenu + couche overlay pour les popups). Composants : `Label`, `Panel`, `Button` (presets tuile, pilule, action, incliné), `Toggle`, `Slider`, `Dropdown`, `TextField`, `ScrollView`, `ProgressBar`, `PianoKeyboard`, `NavigationBar`. Les animations passent par `UIAnimation` + `Easing`.

Les éléments du HUD de jeu sont décrits par un **skin** (position, taille, échelle, rotation, opacité, couleurs) ; `SkinHud` les dessine, aussi bien dans la partie que dans l'éditeur.

## Synchronisation audio / jeu

1. Le moteur audio rend dans un thread WASAPI événementiel (MMCSS « Pro Audio »). `AudioClockSource` publie le nombre de frames rendues, interpolé par un chronomètre entre deux callbacks.
2. `SongClock` convertit cette horloge en position dans le morceau (vitesse variable, pause, attente).
3. Chaque message MIDI est horodaté **à la réception** (`Stopwatch`) ; `SongClock.PositionAt(ticks)` donne l'instant exact de la frappe, indépendamment du moment où la frame la traite.
4. `GameplaySession.NoteOn` juge la frappe avec cet instant : la gigue de frame n'affecte pas le jugement.

Les commandes audio passent par une file SPSC sans verrou ; le synthé additif (32 voix) et le limiteur ne font aucune allocation dans le callback.
