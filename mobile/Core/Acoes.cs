// ======================================================================================================
//  ARQUIVO: (app Android) Core/Acoes.cs
//  Acoes do app que nao dependem de uma aba: LigarPc (Wake-on-LAN e espera o PC responder) e a versao sem tela (LigarPcSemTela) para widget, bloco rapido e notificacao.
//  Visao geral do app: este celular controla o PC pela rede local (servidor Server/ControlServer.cs do GameModeOn-Desktop).
// ======================================================================================================
using System.Text.Json;
using Android.Content;
using Android.Widget;

namespace GameModeOnMobile.Core;

/// <summary>Ações usadas por vários lugares (app, bloco rápido, widget, notificação).</summary>
public static class Acoes
{
    /// <summary>Wake-on-LAN e confirma quando o PC responder ("PC ligou ✅").</summary>
    public static async void LigarPc(MainActivity a)
    {
        var pc = Prefs.PcAtual;
        if (pc == null) { a.Avisar("Adicione um PC primeiro"); return; }
        if (string.IsNullOrWhiteSpace(pc.Mac)) { a.Avisar("Falta o endereço MAC do PC. Pareie pelo QR ou preencha em Ajustes → PCs."); return; }
        if (!await Wol.Enviar(pc.Mac, pc.Ip)) { a.Avisar("Não consegui enviar o sinal (Wi-Fi ligado?)"); return; }
        a.Avisar("Sinal enviado. Esperando o PC ligar…", 8000);
        bool ok = await Wol.EsperarLigar(pc, CancellationToken.None);
        a.UI(() => a.Avisar(ok ? "PC ligou ✅" : "O PC não respondeu. Veja se o Wake-on-LAN está ativado na BIOS/placa de rede.", 6000));
        if (ok) a.ConectarPcAtual();
    }

    private static int _jogando;

    /// <summary>
    /// 5.4: "Ligar e jogar". Acorda o PC, espera ele responder e ativa o modo favorito (sem favorito: o modo padrão do PC).
    /// Se o PC já estiver ligado, vai direto para o modo.
    /// </summary>
    public static async void LigarEJogar(MainActivity a)
    {
        var pc = Prefs.PcAtual;
        if (pc == null) { a.Avisar("Adicione um PC primeiro"); return; }
        if (Interlocked.Exchange(ref _jogando, 1) == 1) { a.Avisar("Já estou preparando o PC…"); return; }
        try
        {
            if (!await PcClient.Ping(pc.Ip, pc.Porta, 1800))
            {
                if (string.IsNullOrWhiteSpace(pc.Mac)) { a.Avisar("Falta o endereço MAC do PC. Pareie pelo QR ou preencha em Ajustes → PCs.", 6000); return; }
                if (!await Wol.Enviar(pc.Mac, pc.Ip)) { a.Avisar("Não consegui enviar o sinal (Wi-Fi ligado?)"); return; }
                a.Avisar("Ligando o PC… Se ele pedir o PIN do Windows, digite lá. Deixe o app aberto.", 9000);
                if (!await Wol.EsperarLigar(pc, CancellationToken.None, 180)) { a.Avisar("O PC não respondeu. Veja se o Wake-on-LAN está ativado e se o Windows não está pedindo o PIN.", 8000); return; }
                a.ConectarPcAtual();
                a.Avisar("PC ligou ✅ Entrando no modo…", 6000);
                await Task.Delay(6000);   // telas e som ainda estão acordando
            }
            using var cli = new PcClient(pc);
            var st = await cli.Get("/status");
            // com o Windows bloqueado o modo entraria escondido atrás da tela do PIN
            for (int i = 0; st.Ok && st.Texto("bloqueado") == "true" && i < 90; i++)
            {
                if (i % 8 == 0) a.Avisar("O PC está bloqueado. Digite o PIN nele que eu entro no modo sozinho.", 8000);
                await Task.Delay(2000);
                var s = await cli.Get("/status");
                if (s.Ok) st = s;
            }
            if (st.Ok && st.Texto("bloqueado") == "true") { a.Avisar("O PC continua bloqueado. Desbloqueie e toque de novo.", 6000); return; }
            if (!st.Ok) { a.Avisar("⚠ " + (st.Erro.Length > 0 ? st.Erro : "O PC não respondeu"), 6000); return; }
            var modos = st.Json.TryGetProperty("modos", out var ms) ? ms.EnumerateArray().ToList() : new List<JsonElement>();
            string Id(JsonElement m) => m.GetProperty("id").GetString() ?? "";
            var modo = modos.FirstOrDefault(m => Id(m) == Prefs.C.ModoFavorito);
            if (modo.ValueKind != JsonValueKind.Object) modo = modos.FirstOrDefault(m => Id(m) == st.Texto("modoPadrao"));
            if (modo.ValueKind != JsonValueKind.Object) { a.Avisar("Escolha o modo favorito em Ajustes", 5000); return; }
            var id = Id(modo); var nome = modo.GetProperty("nome").GetString();
            if (modo.GetProperty("ativo").GetBoolean()) { a.Avisar(nome + " já está ativo ✅"); return; }

            var r = await cli.Post("/modo/" + Uri.EscapeDataString(id));
            // trocar telas demora mais que o tempo limite do pedido: em vez de dizer que falhou, pergunta ao PC se o modo entrou
            for (int i = 0; !r.Ok && r.Status == 0 && i < 12; i++)
            {
                await Task.Delay(2000);
                var s = await cli.Get("/status");
                if (s.Ok && s.Json.TryGetProperty("modos", out var agora) && agora.EnumerateArray().Any(m => Id(m) == id && m.GetProperty("ativo").GetBoolean())) r.Ok = true;
            }
            a.Avisar(r.Ok ? nome + " ativado ✅ Bom jogo!" : "⚠ " + (r.Erro.Length > 0 ? r.Erro : "O modo não entrou"), 5000);
        }
        catch (Exception ex) { Crash.Salvar(ex, "ligar e jogar", false); a.Avisar("Não deu certo. Tente de novo."); }
        finally { Interlocked.Exchange(ref _jogando, 0); }
    }

    /// <summary>Versão para bloco rápido/widget/notificação (sem tela aberta).</summary>
    public static async Task LigarPcSemTela(Context c)
    {
        var pc = Prefs.PcAtual;
        if (pc == null || string.IsNullOrWhiteSpace(pc.Mac)) { Mostrar(c, "Abra o app e pareie o PC primeiro"); return; }
        var ok = await Wol.Enviar(pc.Mac, pc.Ip);
        Mostrar(c, ok ? "Ligando " + pc.Nome + "…" : "Não consegui enviar o sinal");
        if (ok && await Wol.EsperarLigar(pc, CancellationToken.None)) Mostrar(c, pc.Nome + " ligou ✅");
    }

    /// <summary>Comando rápido sem tela aberta (usa só HTTP).</summary>
    public static async Task<Resposta> Rapido(Context c, string rota, bool post = false, bool avisar = true)
    {
        var info = Prefs.PcAtual;
        if (info == null) { Mostrar(c, "Abra o app e pareie o PC primeiro"); return new Resposta(); }
        using var pc = new PcClient(info);
        var r = post ? await pc.Post(rota) : await pc.Get(rota);
        if (avisar && !r.Ok) Mostrar(c, "⚠ " + r.Erro);
        return r;
    }

    public static void Mostrar(Context c, string t) =>
        new Android.OS.Handler(Android.OS.Looper.MainLooper).Post(() => Toast.MakeText(c, t, ToastLength.Short)?.Show());
}
