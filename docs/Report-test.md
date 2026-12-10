# Leia – Report dei test

Verifiche del 3 dicembre 2026 su Windows 11 26H2, build 26300.10075, processo x64 e .NET Framework 4.8.1. Il PC di test ha 16 processori logici e un monitor da 3840 × 2160 al 225% (216 DPI), con la barra delle applicazioni inferiore.

## Test funzionali

| Area | Esito |
|---|---|
| Compilazione e pacchetto | Compilazione x64 riuscita con il compilatore di sistema. Verificato l’header PE AMD64. |
| Asset | Tutti i 73 PNG corrispondono pixel per pixel alle celle dell’atlante. Ogni cella ha margini trasparenti. Il motore ha caricato 26 clip e verificato i riferimenti delle transizioni. |
| Animazioni e movimento | Testati completamento, loop, movimento in entrambe le direzioni, limiti della superficie e trascinamento con coordinate simulate negative. |
| Comportamento | Simulati 2 h 45 min con seme fisso, inclusi sonno, risveglio, zoomies e inseguimento della farfalla. Verificate la risposta al doppio click, la reazione ai contatti ripetuti e l’allontanamento. |
| Festa occasionale e scheda | Verificati lo stato di festa nella simulazione e il rendering di About Leia. |
| Overlay reale | Verificati comparsa senza cambio di focus, ancoraggio sul bordo reale della barra, hit test sulla sagoma, passaggio del puntatore agli elementi sottostanti nelle zone trasparenti, spostamento senza ridisegno e scomparsa. |
| Accessibilità visiva | Confermato il contesto Per-Monitor DPI Awareness V2. Controllate le schermate Impostazioni e About con tema scuro al 225%, compreso il pulsante Applica. |
| Schermo intero | Verificato il rilevamento su un popup Win32 a schermo intero e su una finestra di dimensione ordinaria. |
| Risorse grafiche | 500 ricomposizioni con alternanza di scala simulata 100%/225%, flip e cicli di visibilità, con conteggio GDI stabile. |
| Configurazione | Verificate scrittura, rilettura e sostituzione del JSON, con recupero della copia dopo corruzione del file principale. |
| Installer | Installazione, esecuzione dei test dall’installato e rimozione riuscite in una cartella di prova usando `-NoShortcut`. |

La build per GitHub è stata ricompilata e sottoposta ai test funzionali. I dati prestazionali qui sotto provengono dalla prova di base del 3 dicembre.

## Prestazioni

Quattro fasi consecutive da circa 60 secondi, dopo 2 secondi di avvio, con dimensione media e interazioni disattivate per riprodurre le stesse condizioni. La CPU totale è la percentuale del tempo macchina sui 16 processori logici. La colonna «un core» usa lo stesso tempo di processo rapportato a un solo processore logico. Memoria e oggetti GDI sono i picchi osservati, campionati una volta al secondo.

| Fase | Secondi | CPU totale | CPU su un core | RAM residente | Memoria privata | Oggetti GDI | Upload frame |
|---|---:|---:|---:|---:|---:|---:|---:|
| Riposo animato | 60,0 | 0,060% | 0,96% | 62,0 MiB | 48,4 MiB | 15 | 74 |
| Camminata e corsa | 60,0 | 0,119% | 1,90% | 62,5 MiB | 48,9 MiB | 15 | 667 |
| Sonno | 60,1 | 0,019% | 0,31% | 62,5 MiB | 48,9 MiB | 15 | 53 |
| Nascosta | 59,8 | 0,026% | 0,42% | 62,5 MiB | 48,9 MiB | 15 | 0 |

Il riposo ha rispettato l’obiettivo di CPU media inferiore all’1% sul sistema di test. Il picco totale di memoria residente è stato 62,5 MiB. Durante la fase in cui Leia era nascosta, il motore ha effettuato zero aggiornamenti dei fotogrammi. La memoria residente si è stabilizzata nelle ultime tre fasi di questa prova.

## Verifiche ancora aperte

- Esecuzione su Windows 10, cambio di monitor fisico con scale miste, scollegamento di monitor e cambio di risoluzione durante una sessione.
- Taskbar reale in auto-hide e nelle configurazioni in alto o laterali. Il rilevamento della taskbar inferiore è stato provato sul PC di test.
- Sospensione durante playback e giochi reali in modalità esclusiva. La copertura automatica riguarda la geometria di un popup Win32.
- Interazioni fisiche complete tramite mouse, ascolto dei suoni, collegamento Start e avvio dopo logoff o riavvio. I test automatizzati coprono la sagoma, le reazioni del motore e la configurazione senza modificare quelle preferenze del PC.
- Sessione di più ore o di un’intera giornata per verificare la stabilità prolungata delle risorse. Le 2 h 45 min del test FSM sono tempo simulato.

## Riproduzione

Esegui i comandi da PowerShell nella cartella dell’app. L’opzione diagnostica genera anche due screenshot di anteprima nella cartella del report.

```powershell
Start-Process .\Leia.exe -ArgumentList '--self-test', 'funzionali.txt' -Wait
Start-Process .\Leia.exe -ArgumentList '--self-test-headless', 'motore.txt' -Wait
Start-Process .\Leia.exe -ArgumentList '--benchmark', 'prestazioni.txt', '240' -Wait
```
