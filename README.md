# AuroraPlan

Versione personale di ProjectLibre riscritta in C# .NET 10 / WPF con interfaccia moderna.

Include una sezione **Project Charter** con 11 capitoli (informazioni generali, business case, obiettivi, scope, deliverable, rischi, milestone, budget, stakeholder, autorità del PM, firme), anteprima dal vivo, stampa con `PrintDialog` ed esportazione PDF/DOCX dirette senza dipendenze esterne. I dati del charter sono salvati insieme al progetto nel file `.aplan`.

La sezione **Carico risorse** calcola giorno per giorno le ore allocate e la capacità disponibile (70% delle ore/giorno × unità, con eventuali periodi part-time), evidenziando le sovrallocazioni. La mappa uso orario mostra ogni giorno in colonna (con data sull'asse X), le fasce 08:00–18:00 in riga (asse Y), la pausa pranzo 13:00–14:00 esclusa, e confronta con barre piene le ore allocate con barre opache delle ore disponibili.

## Compilazione

```powershell
dotnet build AuroraPlan.sln --nologo
```

## Avvio

```powershell
dotnet run --project app/AuroraPlan.csproj
```

Il progetto `app/AuroraPlan.csproj` è incluso nella solution `AuroraPlan.sln`, apribile con Visual Studio 2022 o con `dotnet`.
