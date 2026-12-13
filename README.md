# AuroraPlan

Versione personale di ProjectLibre riscritta in C# .NET 10 / WPF con interfaccia moderna.

Include una sezione **Project Charter** con 11 capitoli (informazioni generali, business case, obiettivi, scope, deliverable, rischi, milestone, budget, stakeholder, autorità del PM, firme), anteprima dal vivo, stampa con `PrintDialog` ed esportazione PDF diretta senza dipendenze esterne. I dati del charter sono salvati insieme al progetto nel file `.aplan`.

## Compilazione

```powershell
dotnet build AuroraPlan.sln --nologo
```

## Avvio

```powershell
dotnet run --project app/AuroraPlan.csproj
```

Il progetto `app/AuroraPlan.csproj` è incluso nella solution `AuroraPlan.sln`, apribile con Visual Studio 2022 o con `dotnet`.
