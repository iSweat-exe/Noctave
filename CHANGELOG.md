# Changelog

## [Unreleased]

### Added
- MVP du jeu : calibration du piano, accueil, sélection des morceaux, modes, réglages, éditeur de skins et écran de jeu.
- Framework de rendu MonoGame (DX11) avec formes SDF (`fwidth()`), texte par atlas et pacing de frame.
- Backend audio WASAPI dédié (synthé de piano, métronome, horloge audio) et backend MIDI horodaté.
- Moteur de jeu pur : jugement, score, énergie, modes, import `.mid`, 14 morceaux.
- Tests unitaires (jugement, session, calibration, SMF, timing, audio) et benchmarks.

### Changed
- Le backend SDL3 prévu initialement est remplacé par MonoGame.
