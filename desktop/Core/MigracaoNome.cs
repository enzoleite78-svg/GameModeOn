// ======================================================================================================
//  ARQUIVO: Core/MigracaoNome.cs
//  3.4.46: o app se chamava GameModeHub. Este é o ÚNICO lugar que ainda conhece o nome antigo (junto com LEIAME do instalador e UpdateService.NomeNovo):
//    1) copia %APPDATA%\GameModeHub para %APPDATA%\GameModeOn uma vez e acerta os caminhos dentro dos .json;
//    2) tira o "Iniciar com o Windows" antigo; 3) acerta atalhos que apontavam para o .exe antigo; 4) não deixa abrir junto com a versão antiga.
//  A pasta antiga NUNCA é apagada. O nome GameModeHub vai ser usado por outro projeto: ele não pode usar o mutex "GameModeHub.Unica"
//  nem um config.json com "Perfis" em %APPDATA%\GameModeHub.
//  Teste: GMH_APPDATA_TESTE=<pasta que faz o papel de %APPDATA%>; GMH_INSTANCIA_TESTE também entra no nome da chave Run e do mutex.
// ======================================================================================================
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;

namespace GameModeOn.Core
{
    public static class MigracaoNome
    {
        public const string NomeAntigo = "GameModeHub";
        public static string Sufixo => Environment.GetEnvironmentVariable("GMH_INSTANCIA_TESTE") ?? "";
        public static string PastaAntiga => Path.Combine(Paths.AppData, NomeAntigo);

        /// <summary>A versão antiga (até 3.4.45) está aberta? Espera um pouco, porque ela pode estar fechando.</summary>
        public static bool AntigaAberta(int esperaMs)
        {
            if (!Mutex.TryOpenExisting(NomeAntigo + ".Unica" + Sufixo, out var m)) return false;
            using (m)
            {
                bool livre;
                try { livre = m.WaitOne(esperaMs); } catch (AbandonedMutexException) { livre = true; }
                if (livre) m.ReleaseMutex();
                return !livre;
            }
        }

        /// <summary>Traz os dados do nome antigo. O config.json vai por último: só com ele no lugar a mudança conta como feita.</summary>
        /// <returns>true se trouxe os dados agora</returns>
        public static bool TrazerDados()
        {
            if (Paths.Portable) return false;
            var de = PastaAntiga; var para = Paths.DataDir;
            var cfg = Path.Combine(de, "config.json");
            if (File.Exists(Paths.ConfigFile) || !File.Exists(cfg)) return false;
            try
            {
                if (!EhConfigDoApp(cfg)) return false;
                Directory.CreateDirectory(para);
                int falhas = 0;
                foreach (var a in Directory.EnumerateFiles(de, "*", SearchOption.AllDirectories))
                {
                    var rel = Path.GetRelativePath(de, a);
                    if (rel.Equals("config.json", StringComparison.OrdinalIgnoreCase)) continue;
                    if (rel.StartsWith("gamemodehub.log", StringComparison.OrdinalIgnoreCase)) rel = "gamemodeon.log" + rel.Substring("gamemodehub.log".Length);
                    var destino = Path.Combine(para, rel);
                    try { Directory.CreateDirectory(Path.GetDirectoryName(destino)); Copiar(a, destino, de, para); }
                    catch (Exception ex) { falhas++; Log.Warn("Trazer dados: " + rel + ": " + ex.Message); }
                }
                var tmp = Paths.ConfigFile + ".tmp";
                Copiar(cfg, tmp, de, para, true);
                File.Move(tmp, Paths.ConfigFile, true);
                Log.Info($"Dados trazidos de {de} (falhas: {falhas}). A pasta antiga ficou como estava.");
                return true;
            }
            catch (Exception ex) { Log.Error("Trazer dados do nome antigo", ex); return false; }
        }

        private static void Copiar(string a, string destino, string de, string para, bool json = false)
        {
            if (!json && !a.EndsWith(".json", StringComparison.OrdinalIgnoreCase) && !a.EndsWith(".json.bak", StringComparison.OrdinalIgnoreCase)) { File.Copy(a, destino, true); return; }
            var t = File.ReadAllText(a);
            var novo = TrocarPasta(t, de, para);
            if (novo == t) File.Copy(a, destino, true); else File.WriteAllText(destino, novo);
        }

        /// <summary>Troca a pasta antiga pela nova dentro de um JSON (com e sem acento escapado).</summary>
        internal static string TrocarPasta(string texto, string de, string para)
        {
            string Json(string s) => JsonSerializer.Serialize(s + "\\").Trim('"');
            string Simples(string s) => (s + "\\").Replace("\\", "\\\\");
            return texto.Replace(Json(de), Json(para), StringComparison.OrdinalIgnoreCase).Replace(Simples(de), Simples(para), StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Só aceita o config DESTE app (o projeto novo pode ter um config.json na pasta com o mesmo nome).</summary>
        internal static bool EhConfigDoApp(string arquivo)
        {
            try
            {
                using var d = JsonDocument.Parse(File.ReadAllText(arquivo), new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
                return d.RootElement.ValueKind == JsonValueKind.Object && d.RootElement.EnumerateObject().Any(p => p.Name.Equals("perfis", StringComparison.OrdinalIgnoreCase));
            }
            catch { return File.Exists(arquivo + ".bak"); }   // config estragado: traz assim mesmo, o ConfigService usa o .bak
        }
    }
}
