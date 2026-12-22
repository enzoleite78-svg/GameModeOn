; Instalador do GameModeOn (Inno Setup 6).
; Uso (o ISCC fica em %LOCALAPPDATA%\gmhb\inno):
;   ISCC /DVersao=3.4.14 /DOrigem=<pasta com os .exe> /DIcone=<caminho do icone.ico> /O<pasta de saida> instalador.iss
;
; Instala só para o usuário atual (sem pedir administrador) em %LOCALAPPDATA%\Programs\GameModeOn.
; Isso é de propósito: o botão "Baixar e instalar agora" do app precisa poder trocar o .exe sem pedir permissão.
; Os dados do usuário (modos, configurações) ficam em %APPDATA%\GameModeOn e NÃO são apagados ao desinstalar,
; a não ser que a pessoa responda "Sim" na pergunta do desinstalador.

#ifndef Versao
  #define Versao "0.0.0"
#endif
#ifndef Origem
  #define Origem "."
#endif
#ifndef Icone
  #define Icone "icone.ico"
#endif

; 3.4.46: o app se chamava "GameModeHub" (nome que vai ser de outro projeto). O AppId é o mesmo, então troca a versão antiga;
; UsePreviousAppDir=no faz a instalação ir para a pasta com o nome novo, e a pasta antiga é limpa (só os nossos arquivos).
#define NomeApp "GameModeOn"
#define ExeApp "GameModeOn.exe"
#define ExeAntigo "GameModeHub.exe"
#define IdApp "{{2B8E5C74-1A93-4D6F-8E05-C3A9F7D24B61}"
#define PastaApp "GameModeOn"
#define PastaAntiga "{code:PastaVelha}"
#define SaidaArq "GameModeOn-Setup"

[Setup]
AppId={#IdApp}
AppName={#NomeApp}
AppVersion={#Versao}
AppVerName={#NomeApp} {#Versao}
AppPublisher=e_Almeida25
AppPublisherURL=https://github.com/enzoleite78-svg/GameModeOn
AppSupportURL=https://github.com/enzoleite78-svg/GameModeOn/issues
AppUpdatesURL=https://github.com/enzoleite78-svg/GameModeOn/releases
VersionInfoVersion={#Versao}.0
VersionInfoProductName={#NomeApp}
VersionInfoDescription=Instalador do {#NomeApp}
DefaultDirName={autopf}\{#PastaApp}
UsePreviousAppDir=no
DefaultGroupName={#NomeApp}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputBaseFilename={#SaidaArq}
SetupIconFile={#Icone}
UninstallDisplayIcon={app}\{#ExeApp}
UninstallDisplayName={#NomeApp}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
; fecha o app (se estiver aberto ou na bandeja) antes de trocar os arquivos
#ifndef SemMutex
AppMutex=GameModeOn.Unica,GameModeHub.Unica
#endif
CloseApplications=yes
RestartApplications=no
DisableWelcomePage=no

[Languages]
Name: "brazilianportuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[Tasks]
Name: "desktopicon"; Description: "Criar um atalho na área de trabalho"; GroupDescription: "Atalhos:"; Flags: unchecked
Name: "startup"; Description: "Abrir o {#NomeApp} junto com o Windows (minimizado na bandeja)"; GroupDescription: "Opções:"; Flags: unchecked

[Files]
Source: "{#Origem}\{#ExeApp}"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Origem}\LEIAME.txt"; DestDir: "{app}"; Flags: ignoreversion isreadme

[InstallDelete]
; nome antigo: sai o programa e os atalhos do Menu Iniciar e da área de trabalho
Type: files; Name: "{#PastaAntiga}\{#ExeAntigo}"; Check: TemAntiga
Type: files; Name: "{#PastaAntiga}\LEIAME.txt"; Check: TemAntiga
Type: files; Name: "{#PastaAntiga}\unins000.exe"; Check: TemAntiga
Type: files; Name: "{#PastaAntiga}\unins000.dat"; Check: TemAntiga
Type: files; Name: "{#PastaAntiga}\backup-atualizacao\GameModeHub-*.exe"; Check: TemAntiga
Type: dirifempty; Name: "{#PastaAntiga}\backup-atualizacao"; Check: TemAntiga
Type: dirifempty; Name: "{#PastaAntiga}"; Check: TemAntiga
Type: files; Name: "{autoprograms}\GameModeHub.lnk"; Check: TemAntiga
Type: files; Name: "{autodesktop}\GameModeHub.lnk"; Check: TemAntiga

[Icons]
Name: "{autoprograms}\{#NomeApp}"; Filename: "{app}\{#ExeApp}"
Name: "{autodesktop}\{#NomeApp}"; Filename: "{app}\{#ExeApp}"; Tasks: desktopicon

[Registry]
; o mesmo valor que o próprio app grava em Geral → "Iniciar com o Windows"
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "GameModeOn"; ValueData: """{app}\{#ExeApp}"" --minimizado"; Tasks: startup; Flags: uninsdeletevalue
; já iniciava com o Windows pela instalação antiga: passa para o programa novo e tira o valor antigo
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "GameModeOn"; ValueData: """{app}\{#ExeApp}"" --minimizado"; Check: IniciavaPeloAntigo; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "GameModeHub"; Check: IniciavaPeloAntigo; Flags: deletevalue

[Run]
Filename: "{app}\{#ExeApp}"; Description: "Abrir o {#NomeApp} agora"; Flags: nowait postinstall skipifsilent

[Code]
// Pasta onde ESTE app (mesmo AppId) estava instalado com o nome antigo. Vem do registro do desinstalador, nunca do nome da pasta:
// assim outro programa chamado GameModeHub jamais é tocado.
var
  VelhaVista: Boolean;
  Velha: String;
procedure AcharVelha;
var
  P: String;
begin
  if VelhaVista then Exit;
  VelhaVista := True;
  if RegQueryStringValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\' + ExpandConstant('{#IdApp}') + '_is1', 'Inno Setup: App Path', P) then
    if (CompareText(RemoveBackslash(P), RemoveBackslash(ExpandConstant('{app}'))) <> 0) and FileExists(AddBackslash(P) + '{#ExeAntigo}') then
      Velha := RemoveBackslash(P);
end;
function TemAntiga: Boolean;
begin
  AcharVelha;
  Result := Velha <> '';
end;
function PastaVelha(Param: String): String;
begin
  AcharVelha;
  if Velha <> '' then Result := Velha else Result := ExpandConstant('{tmp}\nada');
end;

// O "Iniciar com o Windows" apontava para o GameModeHub.exe da instalação antiga?
function IniciavaPeloAntigo: Boolean;
var
  Valor: String;
begin
  Result := TemAntiga and RegQueryStringValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'GameModeHub', Valor) and
    (Pos(Lowercase(Velha + '\{#ExeAntigo}'), Lowercase(Valor)) > 0);
end;

// Ao desinstalar, pergunta se também apaga os modos e configurações (padrão: NÃO apagar).
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Dados: String;
begin
  if CurUninstallStep = usPostUninstall then
  begin
    Dados := ExpandConstant('{userappdata}\GameModeOn');
    if DirExists(Dados) then
      if SuppressibleMsgBox('Apagar também os seus modos e configurações do GameModeOn?'#13#10#13#10 +
         'Escolha "Não" se pretende instalar de novo depois: tudo volta como estava.',
         mbConfirmation, MB_YESNO or MB_DEFBUTTON2, IDNO) = IDYES then
        DelTree(Dados, True, True, True);
  end;
end;
