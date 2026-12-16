# Progetti di esempio

Questi file sono normali progetti AuroraPlan (JSON `.aplan`), creati con il programma e salvati qui. Non fanno parte del codice: puoi aprirli, modificarli e salvarli come qualsiasi altro progetto.

- `Lancio Aurora.aplan` — esempio di progetto software (Gantt, risorse, budget).
- `Casa unifamiliare.aplan` — esempio produttivo con fornitori, ordini di materiale e consegne collegate alle attività.

## Come aprirli

Nell'interfaccia: **Apri progetto** (icona cartella nella barra in alto) e seleziona il file.

Da riga di comando:

```powershell
& ".\publish-v17\AuroraPlan.exe" --open "samples\Casa unifamiliare.aplan"
```

All'avvio senza argomenti il programma crea un progetto vuoto.
