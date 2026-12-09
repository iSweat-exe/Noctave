# Performance

Objectifs : 120 FPS minimum, 240 FPS visés, temps de frame stable, latence d'entrée minimale, audio indépendant, aucune allocation en jeu.

## Mesures automatiques

* `GameplayAllocationTests` : 2 000 frames de `GameplaySession.Update` + jugement de frappes n'allouent (quasi) rien (< 2 Kio au total).
* `benchmarks/Noctave.Benchmarks` (BenchmarkDotNet) : coût d'une frame de jeu (`UpdateFrame`), d'un jugement (`JudgeNoteOn`) et d'un buffer audio de 128 frames (`Render128Frames`).

```powershell
dotnet run -c Release --project benchmarks/Noctave.Benchmarks -- --filter *
```

## À mesurer sur Windows

Les mesures de bout en bout (FPS réels, 1 % low, latence audio WASAPI, gigue MIDI) dépendent du matériel et n'ont pas pu être faites dans l'environnement de développement initial (Linux sans GPU). Activer *Réglages → Affichage → Afficher les FPS* pour voir FPS moyen, 1 % low et pire frame.
