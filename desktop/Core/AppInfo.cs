// ======================================================================================================
//  ARQUIVO: Core/AppInfo.cs
//  Versao e dados do app num lugar so.
//  Versao (Versao = "3.4.N"; precisa bater com <Version> do GameModeOn.csproj), Nome, repositorios do GitHub (app e loja de addons).
//  Usado por: UpdateService (comparar versao), telas (rodape), servidor (/ping envia edicao e versao).
// ======================================================================================================
namespace GameModeOn.Core
{
    /// <summary>VersÃ£o e dados do app num lugar sÃ³ (antes estava espalhado como "4.0.0" em vÃ¡rios arquivos).</summary>
    // 3.4.46: o app se chamava "GameModeHub". Esse nome vai ser de outro projeto: não usar aqui. A passagem dos dados está em Core/MigracaoNome.cs.
    public static class AppInfo
    {
        public const string Versao = "3.4.46";
        public const string Edicao = "Modo Jogo";
        public const string Nome = "GameModeOn";
        /// <summary>RepositÃ³rio onde saem as releases (usado em "Verificar atualizaÃ§Ãµes").</summary>
        public const string RepoGitHub = "enzoleite78-svg/GameModeOn";
        /// <summary>NOVO 4.3: repositÃ³rio da loja de addons (catalogo.json + arquivos .gmhaddon).</summary>
        public const string RepoAddons = "enzoleite78-svg/GameModeOn-Addons";
        public const string Criador = "e_Almeida25";
    }
}
