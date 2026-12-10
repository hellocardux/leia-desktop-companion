# Componenti e licenze

Il codice di questo repository è distribuito con la [licenza MIT](LICENSE). La licenza riguarda il codice. Lo sprite originale e le immagini derivate sono inclusi per l’uso in Leia e conservano i diritti dei rispettivi titolari.

L’eseguibile portable richiama .NET Framework, WinForms, GDI+ e le API Win32 già presenti in Windows. Il pacchetto non ridistribuisce i componenti Microsoft e non include librerie di terze parti a runtime.

La rigenerazione facoltativa degli asset usa Pillow 10.3.0 e la libreria standard di Python. Il sorgente include il testo della licenza Pillow in `docs/Pillow-LICENSE.txt`. Python e Pillow non sono inclusi negli archivi binari di Leia.

Lo sprite sheet originale è il materiale fornito dall’utente. Atlante, singoli fotogrammi, ritratto e icona derivano da quel materiale. I due WAV vengono sintetizzati dallo script e non usano registrazioni esterne.
