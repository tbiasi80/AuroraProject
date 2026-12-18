# AuroraPlan

Versione personale di ProjectLibre riscritta in C# .NET 10 / WPF con interfaccia moderna.

Percorso del progetto: `C:\AuroraProject`. Eseguibile Release: `C:\AuroraProject\publish-v18\AuroraPlan.exe`. Esempi in `C:\AuroraProject\samples`.

Include una sezione **Project Charter** con 11 capitoli (informazioni generali, business case, obiettivi, scope, deliverable, rischi, milestone, budget, stakeholder, autorità del PM, firme), anteprima dal vivo, stampa con `PrintDialog` ed esportazione PDF/DOCX dirette senza dipendenze esterne. I dati del charter sono salvati insieme al progetto nel file `.aplan`.

Il grafico a barre mostra un rettangolo per giorno (asse X), con l'asse Y in ore: la barra grigia è la capacità disponibile (70% delle ore/giorno × unità, con eventuali periodi part-time), la parte azzurra il carico effettivo e la parte rossa l'eventuale eccesso. Ogni giornata in eccesso riporta le attività che l'hanno generata; le stesse attività hanno un triangolo di allerta nel Gantt, una colonna con le risorse assegnate e, se selezionate, il dettaglio dei giorni/risorse in eccesso. La pagina **Kanban risorse** mostra, per la persona selezionata, le attività divise in Da fare / In corso / Fatte, con WBS, tipo, date e avanzamento; le attività con avanzamento 0 ma già nel loro periodo compaiono tra “In corso”. Le attività non completate con scadenza entro 7 giorni (o già scadute) mostrano un badge dedicato sulla carta e un triangolo giallo nel Gantt. Doppio clic su una carta apre l'attività nel Gantt. La dashboard include, nel riquadro **Budget e impegno**, un gauge multilayer per ogni risorsa: anello esterno = budget totale, anello medio = costo impegnato, anello interno = costo maturato (quota delle attività per avanzamento), con percentuale al centro e viraggio al giallo/rosso alle soglie dell'80%/100%. Il pulsante **Ribilancia carico** allunga le attività sovraccariche distribuendo lo stesso sforzo su più giorni (costo invariato) e ricalcola le dipendenze; la pagina Risorse mostra il picco giornaliero, non la media sul progetto. Le sezioni **Fornitori** e **Ordini** censiscono l'anagrafica dei fornitori e gli ordini di materiale (data, lead time, quantità, costo, stato e attività collegate). Lo Scheduler calcola la consegna prevista in giorni lavorativi; se arriva dopo l'inizio dell'attività, il rischio appare nella pagina Ordini e una linea colorata sul Gantt (verde = materiale pronto, rosa = consegna dopo l'inizio). I progetti di esempio non sono nel codice: sono file `.aplan` nella cartella `samples/`, apribili con “Apri progetto” (oppure `--open "samples\Casa unifamiliare.aplan"`). All'avvio il programma parte sempre con un progetto vuoto.

## Compilazione

```powershell
dotnet build AuroraPlan.sln --nologo
```

## Avvio

```powershell
dotnet run --project app/AuroraPlan.csproj
```

Il progetto `app/AuroraPlan.csproj` è incluso nella solution `AuroraPlan.sln`, apribile con Visual Studio 2022 o con `dotnet`.
Il menu laterale segue l ordine cronologico dei moduli: Project Charter, Panoramica, Attività/WBS, PBS (Product Breakdown Structure), CBS (Cost Breakdown Structure), Gantt, Diagramma PERT, Calendario, Report, Risorse, Carico, Kanban, Fornitori, Ordini. PBS e CBS sono viste derivate dal piano aperto. Le viste Attività/WBS, PBS e CBS usano una struttura ad albero collassabile ed espandibile in stile Esplora risorse.
Il form attività permette di impostare inizio e fine pianificati manualmente: quando presenti, hanno precedenza su durata, dipendenze e vincoli. Nel Gantt sono mostrati tutti i giorni con maggiore contrasto e, passando il mouse su un'attività, appare un tooltip con nome e date di inizio/fine. Quattro temi grafici in tonalità grigio/blu/azzurro (Aurora, Ocean, Steel, Sky) si cambiano con il pulsante tavolozza nella barra superiore: cambiano i colori di tutti i controlli, non solo lo sfondo, e la scelta viene ricordata tra le sessioni.
I temi sono file XAML esterni nella cartella Themes/, accanto all'eseguibile: Aurora.xaml, Ocean.xaml, Steel.xaml, Sky.xaml. Puoi modificarli con un editor di testo o aggiungerne altri: vengono caricati all'avvio senza ricompilare e selezionati con il pulsante tavolozza.
I gauge del budget riprendono lo stile neumorfico dei tutorial CSS visti nei video: anelli concentrici, disco interno incassato con effetti luce/ombra, valore centrale e didascalia "SPESO / TOTALE", il tutto con i colori del tema attivo.
E disponibile un solo tema, Aurora. I file di tema risiedono in Themes/ e restano modificabili; gli effetti vetro/css non sono stati adottati per evitare regressioni di leggibilita.
Nuovo tema Kestrel (file Themes/Kestrel.xaml): cambia la configurazione dell'intera finestra, non solo i colori. La sidebar principale si allarga e si raggruppa in MONITOR / ANALISI / ACCOUNT, la barra del titolo mostra l'orologio e la dashboard "Panoramica" diventa industriale blu/ciano con tile KPI basati su dati reali, pannello stato progetto e gauge radiale "Overall project health". Non ci sono pagine o voci di menu aggiuntive. Aurora resta invariato.

### Indice sintetico di salute (tema Kestrel)
Non è un parametro PM ufficiale (non è un indice EVM): è una media di tre percentuali calcolate dal progetto aperto:
- disponibilità = 100 × (1 − attività in ritardo / attività totali);
- avanzamento = progresso medio delle attività (`Summary.Progress`);
- qualità = 100 × attività completate / attività totali.

Se il progetto non ha attività l'indice è 0 e il gauge mostra "NESSUNA ATTIVITÀ". La formula è riportata nel tooltip del gauge. I colori `Cxxxxxx` del tema Kestrel sono stati corretti: non più sfondi verdastri sulle pagine diverse dalla dashboard.
