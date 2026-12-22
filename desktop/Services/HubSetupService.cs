// ======================================================================================================
//  ARQUIVO: Services/HubSetupService.cs
//  3.4.47: escolhas feitas no GameModeHub (a central de downloads) antes de instalar. O Hub grava hub-setup.json na pasta de dados e o app le UMA vez, ao abrir;
//  depois o arquivo vira hub-setup.applied.json (ou hub-setup.ignored.json, se estiver estragado). Mesmo formato de ideia do GameModeLauncher.
//  So aceita as chaves daqui de baixo, uma a uma, e so verdadeiro/falso: um campo errado e ignorado sem estragar os outros. Nunca traz senha, caminho nem programa para abrir.
//  Formato: { "version":1, "app":"GameModeOn", "launcher":bool,
//             "features":{ "hdr","addons","phone","tvMode","keyboard","controllerMouse","controllerShortcuts" },
//             "secondScreen":{ "wiiu","n3ds","homeMenu" }, "general":{ "startup","updates","notices" } }
//  Campo que falta = fica como estava. Quem ja usava o app nao perde modos, perfis nem escolhas.
// ======================================================================================================
using System;
using System.IO;
using System.Text.Json;
using GameModeOn.Core;

namespace GameModeOn.Services
{
    public static class HubSetupService
    {
        const string Nome = "hub-setup.json";
        const long Limite = 64 * 1024;

        /// <summary>Chamado logo depois de ConfigService.Carregar. true = aplicou agora.</summary>
        public static bool Aplicar()
        {
            var arquivo = Path.Combine(Paths.DataDir, Nome);
            bool ok = false;
            try
            {
                var fi = new FileInfo(arquivo);
                if (!fi.Exists) return false;
                if (fi.Length <= Limite && (fi.Attributes & FileAttributes.ReparsePoint) == 0)
                {
                    using var d = JsonDocument.Parse(File.ReadAllText(arquivo));
                    ok = Ler(d.RootElement);
                }
            }
            catch (Exception ex) { Log.Warn("Escolhas do GameModeHub: " + ex.Message); }
            if (ok) { ConfigService.SalvarAgora(); Log.Info("Escolhas do GameModeHub aplicadas"); }
            try { File.Move(arquivo, Path.Combine(Paths.DataDir, ok ? "hub-setup.applied.json" : "hub-setup.ignored.json"), true); }
            catch (Exception ex) { Log.Warn("Guardar as escolhas do GameModeHub: " + ex.Message); }
            return ok;
        }

        static bool Ler(JsonElement raiz)
        {
            if (raiz.ValueKind != JsonValueKind.Object) return false;
            if (!raiz.TryGetProperty("version", out var v) || v.ValueKind != JsonValueKind.Number || !v.TryGetInt32(out int n) || n != 1) return false;
            if (!raiz.TryGetProperty("app", out var app) || app.ValueKind != JsonValueKind.String || app.GetString() != AppInfo.Nome) return false;

            static void Se(JsonElement pai, string nome, Action<bool> usar)
            {
                if (pai.ValueKind == JsonValueKind.Object && pai.TryGetProperty(nome, out var e) && e.ValueKind is JsonValueKind.True or JsonValueKind.False) usar(e.GetBoolean());
            }
            static JsonElement Parte(JsonElement pai, string nome) => pai.TryGetProperty(nome, out var e) ? e : default;

            var c = ConfigService.Atual; var r = c.Recursos; var s = c.SegundaTela;
            Se(raiz, "launcher", x => r.ComLauncher = x);
            var f = Parte(raiz, "features");
            Se(f, "hdr", x => { r.Hdr = x; c.HdrJogos.Ativo = x; });
            Se(f, "addons", x => r.Addons = x);
            Se(f, "phone", x => r.Celular = x);
            Se(f, "tvMode", x => r.ModoTv = x);
            Se(f, "keyboard", x => r.Teclado = x);
            Se(f, "controllerMouse", x => c.ModoMouse = x);
            Se(f, "controllerShortcuts", x => c.CombosControle = x);

            var t = Parte(raiz, "secondScreen");
            bool mexeu = false;
            Se(t, "wiiu", x => { s.Ativo = x; mexeu = true; });
            Se(t, "n3ds", x => { s.Ativo3ds = x; mexeu = true; });
            if (mexeu) c.SegundaTelaLigada = s.Ativo || s.Ativo3ds;
            // quem já tinha escolhido outro jeito de apertar o HOME continua com ele
            Se(t, "homeMenu", x => { if (!x) s.Home = ""; else if (!HomeControle.Ligado) s.Home = HomeControle.Menos; });

            var g = Parte(raiz, "general");
            Se(g, "startup", x => c.IniciarComWindows = x);
            Se(g, "updates", x => c.VerificarAtualizacoes = x);
            Se(g, "notices", x => c.MostrarAvisos = x);
            return true;
        }
    }
}
