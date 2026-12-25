# GameModeOn

Controle de **modos de jogo para o PC Windows**: com um clique (ou pelo celular, ou pelo controle do Xbox) ele acende só a tela que você quer, troca o áudio, fecha os programas que atrapalham, limpa a RAM, liga o HDR do jogo e abre o Steam Big Picture. Ao restaurar, tudo volta como estava.

Pensado para quem joga no PC pela TV: sem mouse e sem teclado, tudo pelo celular (trackpad, teclado virtual, volume, mídia) ou pelo controle.

> 🤖 **Feito com ajuda de IA.** Este projeto foi criado por **e_Almeida25** com ajuda de inteligência artificial: começou com o Google Gemini e hoje é desenvolvido com o **Claude Code** (Anthropic). A direção, os testes e as decisões são do criador; boa parte do código foi escrito pela IA. Leia o código e use por sua conta e risco.

## Baixar

Baixe o **[GameModeHub.exe](https://github.com/enzoleite78-svg/GameModeHub/releases/latest/download/GameModeHub.exe)** e abra. Ele não precisa de instalação: baixa o GameModeOn, confere o arquivo e deixa você escolher:

- **Instalar no PC** (recomendado): só para o seu usuário, sem pedir administrador, com atalho no Menu Iniciar.
- **Portátil**: uma pasta só, com o app e as configurações dentro. Dá para levar no pendrive.

Você também escolhe ali o que quer ligado (HDR, addons, celular, duas telas e mais).

**Celular (Android):** baixe o [GameModeOn.apk](https://github.com/enzoleite78-svg/GameModeOn/releases/latest/download/GameModeOn.apk).

Ao desinstalar, ele pergunta se você quer apagar também seus modos e configurações (o padrão é **não** apagar). O Windows pode mostrar o aviso do *SmartScreen*, porque os programas ainda não são assinados digitalmente.

**Já usava este app quando ele se chamava GameModeHub (até a 3.4.45)?** Use o botão Atualizar de sempre ou instale pelo Hub, que hoje é outro programa: modos, perfis e celulares pareados são trazidos sozinhos para `%APPDATA%\GameModeOn`, e a pasta antiga não é apagada. No celular é um app novo: instale o `GameModeOn.apk`, pareie de novo e apague o antigo.

## Atualizar

Em **Geral → Atualizações → Verificar agora**. Se houver versão nova, o botão **Baixar e instalar agora** baixa o arquivo, confere o SHA-256, guarda uma cópia da versão atual na pasta `backup-atualizacao` (ao lado do programa), troca e abre de novo.

Versões antigas (4.x) só abrem a página da release para você baixar à mão.

### Como as versões são numeradas
1.0 foi em `.bat`, 2.0 em Python e este app é a série **3.x** (a atual: 3.4.N). A *tag* da release é `v4.N.0` (ex.: 3.4.14 → `v4.14.0`) de propósito, para que as versões que ainda usavam a numeração 4.x consigam enxergar a atualização.

## O que tem

- **Modos**: telas, áudio, energia, HDR, programas a fechar/abrir, volume, launcher (Steam Big Picture, GameModeLauncher, Playnite tela cheia, Xbox, Epic, GOG, EA, Ubisoft, Battle.net, Big Box, ES-DE, RetroArch, Heroic, Moonlight, Kodi ou qualquer programa), atalho de teclado, atalho na área de trabalho.
- **Controle do Xbox**: modo mouse fora dos jogos, teclado na tela (Select + X) e atalhos totalmente configuráveis.
- **Otimizador** por modo: Silencioso / Desempenho / Turbo.
- **Programas**: varredura que só oferece o que é seguro fechar (sem Windows, drivers, antivírus e anti-cheat).
- **HDR nos jogos**: liga o HDR quando um jogo abre e desliga quando fecha.
- **Celular**: controle remoto completo pela rede local, com pareamento por QR code. "Ligar e jogar" acorda o PC e entra no modo; "Recado na tela" mostra uma mensagem grande na TV.
- **Jeito de console**: convite ao ligar o controle, abertura animada ao entrar no modo, aviso de bateria fraca e **soneca** (congela o jogo no Cemu e no Azahar).
- **Addons**: loja de addons e de temas, Limpeza (BleachBit), temas e outros dentro do app. Os addons **não vêm no programa**: são baixados do GitHub e conferidos por hash e **assinatura digital** do criador.
- **Temas**: Escuro, OLED, Azul, Claro e pacotes de vidro transparente.
- **Segunda Tela**: jogos de **Wii U** (Cemu) e **3DS** (Azahar) com duas telas: uma na TV e a outra no Switch, pelo Moonlight, ou em outro monitor. Quando um jogo abre, o app pausa, pergunta como você quer jogar e arruma controle e telas sozinho.
- **Bateria e botões extras**: o menu HOME da Segunda Tela mostra a bateria do controle e programa os botões de trás e os dois pequenos de cima do **GameSir G7 Pro 8K** e do **8BitDo Ultimate 2**. Vale só enquanto um emulador está aberto (em todos, ou só naquele jogo); ao fechar, o controle volta ao que estava no programa do fabricante.
- **Opções de instalação**: em Geral, ligue só o que você usa (HDR, addons, celular, Modo TV, teclado, controle como mouse, atalhos, menu HOME e Segunda Tela).
- **Saves e nuvem**: ficam no app separado [GameModeSync](https://github.com/enzoleite78-svg/GameModeSync) (Google Drive, 3DS, Switch, RetroArch, cartão R4, Steam Deck). O GameModeOn não mexe em saves desde a 3.4.45.

## Pastas

- `desktop/` — app do PC (WPF, .NET 10). Notas de cada versão em `desktop/MUDANCAS-*.md`.
- `mobile/` — app do celular (Android, .NET 10).
- `installer/` — script do instalador (Inno Setup 6).
- `ARQUITETURA.md` — **guia para quem for mexer no código**: o que cada parte faz, como se falam, como compilar e publicar.
- `tools/AssinarAddon/` — ferramenta do criador para empacotar e **assinar** addons oficiais (a chave privada nunca vai para o GitHub).
- Loja de addons e temas: repositório [GameModeOn-Addons](https://github.com/enzoleite78-svg/GameModeOn-Addons).

## Compilar

```powershell
# PC
dotnet publish desktop/GameModeOn.csproj -c Release -o publish
```

O app do celular é assinado com uma chave privada que **não** está neste repositório. Para compilar o seu: crie o seu `gmh.keystore`, aponte `GMH_KEYSTORE_PASS` com a senha e rode `dotnet build mobile/GameModeOnMobile.csproj -c Release`. (Se a chave for outra, o seu APK não instala por cima do oficial.)

## Segurança

- O servidor do celular só aceita aparelhos pareados (token) e só na rede local (ou VPN, se você ligar).
- Addons são declarativos (sem código executável); programas integrados só vêm de addons com selo **Oficial**, com SHA-256 fixo.
- Atualizações e downloads sempre conferem SHA-256.
- Achou um problema de segurança? Abra uma *issue* sem detalhes sensíveis ou fale com o criador.

## Créditos

- **e_Almeida25** — criador e direção do projeto.
- Desenvolvido com o **Claude Code** (Anthropic) e, no começo, com o Google Gemini.
- Integrações de terceiros (cada uma com a licença do seu autor): [BleachBit](https://github.com/bleachbit/bleachbit) (GPL-3.0), [term.ooo](https://term.ooo).
- Comunicação com o 8BitDo Ultimate 2: baseada na documentação de [MiguelSanzBr/8bitdo-ultimate2-linux](https://github.com/MiguelSanzBr/8bitdo-ultimate2-linux) (licença MIT). GameSir e 8BitDo são marcas dos seus donos; este projeto não tem ligação com elas.

## Licença

Ainda não definida pelo criador. Enquanto isso, valem os direitos autorais padrão (código visível, mas sem permissão de redistribuição).
