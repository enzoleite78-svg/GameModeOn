# GameModeOn Mobile 5.3

Controle remoto do PC pelo celular Android. Funciona com o GameModeOn no PC.

## Instalar no celular

1. Baixe o `GameModeOn.apk` em **Releases** e passe para o celular (cabo, Google Drive, WhatsApp para você mesmo…).
2. Toque no arquivo. Se o Android pedir, permita "instalar apps desta fonte".
3. Se tinha uma versão antiga instalada e aparecer "conflito", desinstale a antiga primeiro (só desta vez).

## Primeiro uso

1. No PC: GameModeOn → **Celular** → **Liberar no firewall** (uma vez).
2. No celular: abra o app → **Ler o QR do PC** (ou escolha o PC na lista, ou digite IP + código).
3. O ponto verde no topo mostra que está conectado (⚡ = tempo real ligado). Em **Ajustes → Testar conexão** aparece a versão do PC.

## Compilar (para quem quer gerar o próprio APK)

O APK oficial é assinado com uma chave privada (`gmh.keystore`) que **não fica neste repositório**. A senha vem da variável de ambiente `GMH_KEYSTORE_PASS`:

```powershell
$env:GMH_KEYSTORE_PASS = "sua-senha"
dotnet build GameModeOnMobile.csproj -c Release
```

Crie o seu próprio `gmh.keystore` (alias `gmh`) com o `keytool` do Java. Atenção: com outra chave, o seu APK não instala por cima do oficial (desinstale antes).

## Links rápidos (NFC, Rotinas, Tasker)

`gamemodeon://ligar` · `gamemodeon://favorito` · `gamemodeon://restaurar` · `gamemodeon://tv` · `gamemodeon://trackpad` · `gamemodeon://teclado` · `gamemodeon://jogos` · `gamemodeon://modo/<id>` · `gamemodeon://cena/<nome>`

Para uma tag NFC: grave o link com um app como "NFC Tools" (registro do tipo URL). Para "ligar o PC quando chegar em casa": crie uma rotina no celular (Rotinas do Google/Samsung, Tasker) que abra `gamemodeon://ligar`.
