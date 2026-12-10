# Leia – Desktop Companion

<img src="Assets/ritratto.png" width="112" alt="Leia in pixel art">

Una compagna da desktop in pixel art per Windows, ispirata alla mia Leia, una gatta europea tigrata. Vive lungo il bordo della barra delle applicazioni, dove cammina, dorme, si pulisce, osserva il puntatore e ogni tanto si concede una corsa o un agguato.

## Avvio portable

Scarica lo ZIP x64 dalla pagina [Release](https://github.com/hellocardux/leia-desktop-companion/releases/latest).

1. Estrai l’intero ZIP in una cartella a tua scelta.
2. Nella cartella `Leia` apri **Leia.exe**. Tieni `Assets` e `Leia.exe.config` accanto all’eseguibile.
3. Usa il muso di Leia nell’area di notifica, eventualmente sotto **Mostra icone nascoste**, per aprire impostazioni, **About Leia** e **Esci**.

L’applicazione è x64 e usa .NET Framework 4.8 o 4.8.1. Windows 11 e Windows 10 22H2 includono un runtime compatibile. Puoi usare Windows 10 da 1903 con .NET Framework 4.8. L’eseguibile è privo di firma Authenticode. L’app funziona offline e usa soltanto dati locali. [Versioni di .NET Framework incluse in Windows](https://learn.microsoft.com/en-us/dotnet/framework/install/on-windows-10)

## Interazioni e impostazioni

| Azione | Reazione |
|---|---|
| Click singolo sulla sagoma | Contatto affettuoso, con fusa se l’audio è attivo. Leia può ignorare il contatto. |
| Doppio click | Gioco con la zampa oppure un salto. |
| Puntatore vicino | Leia può seguirlo con lo sguardo; un movimento veloce può innescare un gioco o un agguato. |
| Click ravvicinati | Leia può mostrare fastidio e allontanarsi. |
| Trascinamento orizzontale | Imposta un nuovo punto di appoggio sulla barra. |
| Click destro | Apri il menu contestuale. |

**Balanced** è il profilo predefinito. **Zen** dà più spazio al riposo. **Playful** aumenta gioco e interazioni. **Chaos** favorisce corse e salti. La dimensione media è di circa 80 pixel logici in altezza. Dai controlli si possono anche cambiare velocità, frequenza di animazione, tema, monitor e audio. Le fusa e i miagolii sono sintetizzati e inizialmente disattivati.

La **pausa temporanea** congela la posa per 5, 15 o 60 minuti. La **sospensione durante il lavoro** toglie Leia dallo schermo finché è attiva. **Nascondi Leia** controlla la visibilità. Le scelte persistenti vivono in `%LOCALAPPDATA%\LeiaDesktopCompanion\settings.json`. **Avvia con Windows** registra il percorso dell’eseguibile corrente per l’utente Windows. Se sposti la versione portable, riattiva l’opzione dal nuovo percorso.

**About Leia** mostra il ritratto, lo stato, l’umore e il tempo cumulativo trascorso sul desktop mentre Leia è visibile e attiva. Ogni tanto Leia indossa un cappellino e fa festa.

## Installazione facoltativa

Nel pacchetto portable puoi eseguire **Installa Leia.cmd** dopo aver estratto l’archivio. L’installazione è per l’utente corrente e copia Leia in `%LOCALAPPDATA%\Programs\LeiaDesktopCompanion`, aggiunge il collegamento al menu Start e registra la rimozione in **App installate**. L’avvio automatico si sceglie separatamente nelle impostazioni di Leia.

Chiudi Leia dalla system tray prima di reinstallarla o rimuoverla. La rimozione lascia le impostazioni personali, così puoi riutilizzarle con la versione portable. Per rimuovere soltanto i file dell’app da PowerShell, dalla cartella installata esegui `powershell -NoProfile -ExecutionPolicy Bypass -File .\setup.ps1 -Uninstall`.

## Compilazione dai sorgenti

Da Windows PowerShell, nella cartella del progetto estratto:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

Il risultato è in `dist\Leia`. Lo script usa il compilatore x64 di .NET Framework presente in Windows. Gli sprite ottimizzati sono già pronti. Lo script Python indicato nella [documentazione tecnica](docs/Tecnica.md) serve quando vuoi ricostruire gli asset.

Il [report dei test](docs/Report-test.md) e la documentazione tecnica sono inclusi nella cartella `docs` di entrambi i pacchetti.

## Licenza

Il codice usa la licenza [MIT](LICENSE). Per sprite, audio e strumenti di sviluppo vedi [Componenti e licenze](LICENSES.md).
